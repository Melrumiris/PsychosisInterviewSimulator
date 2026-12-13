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