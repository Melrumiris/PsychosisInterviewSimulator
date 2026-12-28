using System;

// Oglindeste exact JSON-ul intors de nodul "Package" din workflow-urile v2 ale pacientilor.
[Serializable]
public class NonverbalBehavior
{
    public float eye_contact_ratio;
    public string facial_affect;
    public string body_behavior;
    public int response_latency_ms;
}

[Serializable]
public class ClinicalState
{
    public string current_trust_level;
    public int applied_disorganization_level;
    public string[] disclosed_topics;
}

/// NOU (v2): informatii de diagnostic. Nu sunt necesare pentru joc, dar ajuta la testare si la evaluare.
[Serializable]
public class PatientDebug
{
    public string variant;              // "psychosis" | "control"
    public int turn;                    // numarul turei in sesiune
    public string trust_before;         // trust-ul de la inceputul turei
    public int trust_delta;             // -1, 0, +1 propus de LLM pentru tura asta
    public string trust_reason;         // motivul, scurt
    public int trust_progress;          // puncte acumulate spre nivelul urmator
    public float repetition_similarity; // 0..1 fata de ultimele replici
    public bool repetition_flag;        // true daca replica seamana prea mult cu una recenta
    public string[] new_topics;         // topicurile dezvaluite NOU in tura asta
}

[Serializable]
public class PatientReply
{
    public string spoken_response;
    public NonverbalBehavior nonverbal_behavior;
    public ClinicalState clinical_state;
    public PatientDebug debug;          // NOU (v2)
    public string audio_base64;
    public string audio_mime_type;
    public string transcript;   // optional: apare doar daca adaugi campul in nodul Package
}

/// Nivelurile de incredere ale pacientului (1..5), aliniate cu workflow-urile n8n v2.
public static class PatientTrustLevels
{
    public static readonly string[] Names = { "very_low", "low", "moderate", "high", "very_high" };

    public static int Clamp(int trustIdx) => Math.Max(1, Math.Min(Names.Length, trustIdx));

    public static string ToName(int trustIdx) => Names[Clamp(trustIdx) - 1];

    public static int FromName(string trustName, int fallback = 1)
    {
        if (string.IsNullOrWhiteSpace(trustName)) return Clamp(fallback);
        string normalized = trustName.Trim().ToLowerInvariant();
        for (int i = 0; i < Names.Length; i++)
            if (Names[i] == normalized) return i + 1;
        return Clamp(fallback);
    }
}

/// Stare locala in memorie (pe durata sesiunii de joc) pentru un pacient + profil.
[Serializable]
public class PatientLocalState
{
    public string patientId;
    public bool hasPsychosis = true;
    public int trustIdx = 1;             // 1..5 -> very_low .. very_high
    public int trustProgress;            // puncte acumulate spre nivelul urmator
    public int disorganizationLevel = 1; // 1..5
    public int turnCount;

    public string TrustName => PatientTrustLevels.ToName(trustIdx);

    public PatientLocalState() { }

    public PatientLocalState(string patientId, bool hasPsychosis, int initialTrustIdx, int disorganizationLevel)
    {
        this.patientId = patientId;
        this.hasPsychosis = hasPsychosis;
        this.trustIdx = PatientTrustLevels.Clamp(initialTrustIdx);
        this.trustProgress = 0;
        this.disorganizationLevel = hasPsychosis ? Math.Max(1, Math.Min(5, disorganizationLevel)) : 1;
        this.turnCount = 0;
    }

    /// Aplica determinist delta-ul de trust (-1, 0, +1), folosind aceeasi regula ca n8n v2 (UP_STEPS).
    public void ApplyTrustDelta(int delta, int upSteps = 2)
    {
        int step = delta > 0 ? 1 : delta < 0 ? -1 : 0;
        int requiredUp = Math.Max(1, upSteps);
        trustProgress += step;
        if (trustProgress >= requiredUp)
        {
            trustIdx = PatientTrustLevels.Clamp(trustIdx + 1);
            trustProgress = 0;
        }
        else if (trustProgress <= -1)
        {
            trustIdx = PatientTrustLevels.Clamp(trustIdx - 1);
            trustProgress = 0;
        }
    }

    /// Actualizeaza starea locala dupa un raspuns primit de la n8n.
    public void ApplyTurnResult(PatientReply reply, int upSteps = 2)
    {
        turnCount++;
        if (reply == null) return;

        // Unity JsonUtility instantiaza obiectele nested chiar daca lipsesc din JSON;
        // verificam trust_before / turn ca sa stim ca blocul debug v2 a fost populat real.
        bool hasV2Debug = reply.debug != null &&
            (!string.IsNullOrEmpty(reply.debug.trust_before) || reply.debug.turn > 0);

        if (hasV2Debug)
        {
            ApplyTrustDelta(reply.debug.trust_delta, upSteps);
        }
        else if (reply.clinical_state != null && !string.IsNullOrEmpty(reply.clinical_state.current_trust_level))
        {
            trustIdx = PatientTrustLevels.FromName(reply.clinical_state.current_trust_level, trustIdx);
            trustProgress = 0;
        }
    }

    /// La incheierea sesiunii (salvare in memorie), urmatoarea sesiune porneste cu 1 nivel sub trust-ul final.
    public void OnSessionEnded()
    {
        trustIdx = PatientTrustLevels.Clamp(trustIdx - 1);
        trustProgress = 0;
        turnCount = 0;
    }
}