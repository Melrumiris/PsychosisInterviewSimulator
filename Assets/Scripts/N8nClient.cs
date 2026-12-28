using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// Toate apelurile HTTP catre n8n. Nu stie nimic de microfon sau audio playback.
public class N8nClient : MonoBehaviour
{
    /// Un pacient = id-ul lui (din Initialize_patients), calea webhook si setarile implicite ale sesiunii.
    [Serializable]
    public class PatientEntry
    {
        public string label;
        public string id;
        public string chatPath;
        [Range(1, 5)] public int disorganizationLevel = 1;
        [Range(1, 5)] public int initialTrustLevel = 1;

        public PatientEntry() { }
        public PatientEntry(string label, string id, string chatPath, int disorganizationLevel = 1, int initialTrustLevel = 1)
        {
            this.label = label;
            this.id = id;
            this.chatPath = chatPath;
            this.disorganizationLevel = Mathf.Clamp(disorganizationLevel, 1, 5);
            this.initialTrustLevel = Mathf.Clamp(initialTrustLevel, 1, 5);
        }
    }

    [Header("n8n")]
    [Tooltip("Ex: http://localhost:5678  sau  https://xxxx.ngrok-free.app  (fara slash la final)")]
    public string baseUrl = "https://wildly-refocus-boots.ngrok-free.dev";
    [Tooltip("true = /webhook/ (workflow ACTIV). false = /webhook-test/ (doar dupa 'Listen for test event')")]
    public bool useProductionUrls = true;

    [Header("Pacient si profil")]
    [Tooltip("Pacientii disponibili. Fiecare are propriul workflow (alta cale webhook).")]
    public PatientEntry[] patients =
    {
        new PatientEntry("Matthew Ross",    "matthew_ross",    "ade7a97f-feb3-4b6c-976b-b7bb1af5ad53"),
        new PatientEntry("Emily Carter",    "emily_carter",    "52409f8b-1c27-4e86-89bf-6e0bbfeab143"),
        new PatientEntry("Jake Thompson",   "jake_thompson",   "970a0e02-8f26-4192-a818-344fddcf2f4c"),
        new PatientEntry("Theodore Miller", "theodore_miller", "06a35bc1-ec64-484d-8b1c-1ec888322e4d"),
        new PatientEntry("Rachel Morgan",   "rachel_morgan",   "30282cd9-396f-4982-a01d-8930afefb520"),
    };
    public int patientIndex = 0;
    [Tooltip("La inceputul jocului, da cu banul (50% / 50%) pentru fiecare pacient daca are psihoza sau profil fara psihoza (control).")]
    public bool randomizePsychosisOnStart = true;
    [Tooltip("Folosit doar daca randomizePsychosisOnStart este debifat. Cand randomizarea este activa, arata profilul nimerit pentru pacientul curent.")]
    public bool withoutPsychosis = false;

    [Header("Cai webhook (comune)")]
    public string sessionEndPath = "f21c5e15-3118-4f19-a58c-bdff9802e419"; // Session to long-term - DELETE
    public string endGamePath = "a18e833e-bb2a-4d9f-bfc9-5dbd9be633c0";    // End of game - DELETE

    [Header("Identitati")]
    public string playerIdOverride = "";      // gol = se genereaza unul stabil
    public int timeoutSeconds = 120;

    readonly Dictionary<string, bool> psychosisByBaseId = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
    bool profilesInitialized;

    void Awake() => EnsurePsychosisProfilesInitialized();

    /// Asigura ca fiecare pacient are un profil decis (50/50 la start daca randomizePsychosisOnStart=true).
    public void EnsurePsychosisProfilesInitialized()
    {
        if (profilesInitialized) return;
        if (randomizePsychosisOnStart)
        {
            RollPsychosisProfiles();
        }
        else
        {
            psychosisByBaseId.Clear();
            if (patients != null)
                for (int i = 0; i < patients.Length; i++)
                    psychosisByBaseId[patients[i].id] = !withoutPsychosis;
            profilesInitialized = true;
        }
    }

    /// Da cu banul (50% cu psihoza / 50% fara psihoza) independent pentru fiecare pacient.
    public void RollPsychosisProfiles()
    {
        psychosisByBaseId.Clear();
        if (patients != null)
        {
            for (int i = 0; i < patients.Length; i++)
            {
                bool hasPsychosis = UnityEngine.Random.Range(0, 2) == 0;
                psychosisByBaseId[patients[i].id] = hasPsychosis;
            }
        }
        profilesInitialized = true;
        if (patients != null && patients.Length > 0)
            withoutPsychosis = !HasPsychosis(Current.id);
    }

    static string StripControlSuffix(string patientId)
    {
        if (string.IsNullOrEmpty(patientId)) return "";
        return patientId.EndsWith("_control", StringComparison.OrdinalIgnoreCase)
            ? patientId.Substring(0, patientId.Length - "_control".Length)
            : patientId;
    }

    public bool HasPsychosis(int index)
    {
        EnsurePsychosisProfilesInitialized();
        if (patients == null || patients.Length == 0) return !withoutPsychosis;
        var entry = patients[Mathf.Clamp(index, 0, patients.Length - 1)];
        return HasPsychosis(entry.id);
    }

    public bool HasPsychosis(string patientId)
    {
        EnsurePsychosisProfilesInitialized();
        string baseId = StripControlSuffix(patientId);
        if (!string.IsNullOrEmpty(baseId) && psychosisByBaseId.TryGetValue(baseId, out bool hasPsychosis))
            return hasPsychosis;
        return !withoutPsychosis;
    }

    public string GetResolvedPatientId(int index)
    {
        if (patients == null || patients.Length == 0) return "";
        var entry = patients[Mathf.Clamp(index, 0, patients.Length - 1)];
        return HasPsychosis(entry.id) ? entry.id : entry.id + "_control";
    }

    public string FormatRolledProfilesSummary()
    {
        EnsurePsychosisProfilesInitialized();
        if (patients == null || patients.Length == 0) return "(fara pacienti)";
        var sb = new StringBuilder();
        for (int i = 0; i < patients.Length; i++)
        {
            if (i > 0) sb.Append(" | ");
            bool psych = HasPsychosis(patients[i].id);
            sb.Append(patients[i].label).Append('=').Append(psych ? "psihoza" : "fara psihoza");
        }
        return sb.ToString();
    }

    PatientEntry Current =>
        patients[Mathf.Clamp(patientIndex, 0, patients.Length - 1)];

    /// id-ul trimis la n8n. TREBUIE sa fie acelasi la chat, la Session End si la End of game,
    /// altfel sesiunea si memoria nu se potrivesc. Sufixul _control selecteaza profilul fara psihoza.
    public bool CurrentHasPsychosis => HasPsychosis(patientIndex);
    public string PatientId => CurrentHasPsychosis ? Current.id : Current.id + "_control";
    public string PatientLabel => Current.label + (CurrentHasPsychosis ? " (psihoza)" : " (fara psihoza)");
    public int CurrentDisorganizationLevel => CurrentHasPsychosis ? Mathf.Clamp(Current.disorganizationLevel, 1, 5) : 1;
    public int CurrentInitialTrustLevel => PatientTrustLevels.Clamp(Current.initialTrustLevel);
    string ChatPath => Current.chatPath;

    public PatientEntry FindPatient(string patientId)
    {
        if (string.IsNullOrEmpty(patientId) || patients == null) return null;
        string baseId = StripControlSuffix(patientId);
        for (int i = 0; i < patients.Length; i++)
            if (string.Equals(patients[i].id, baseId, StringComparison.OrdinalIgnoreCase))
                return patients[i];
        return null;
    }

    public void SelectPatient(int index)
    {
        if (patients == null || patients.Length == 0) return;
        EnsurePsychosisProfilesInitialized();
        patientIndex = Mathf.Clamp(index, 0, patients.Length - 1);
        withoutPsychosis = !CurrentHasPsychosis;
    }

    public bool SelectPatientById(string patientId)
    {
        if (string.IsNullOrEmpty(patientId) || patients == null) return false;
        EnsurePsychosisProfilesInitialized();
        string baseId = StripControlSuffix(patientId);
        for (int i = 0; i < patients.Length; i++)
        {
            if (string.Equals(patients[i].id, baseId, StringComparison.OrdinalIgnoreCase))
            {
                patientIndex = i;
                withoutPsychosis = !CurrentHasPsychosis;
                return true;
            }
        }
        return false;
    }

    public string[] PatientLabels
    {
        get
        {
            var l = new string[patients.Length];
            for (int i = 0; i < l.Length; i++) l[i] = patients[i].label;
            return l;
        }
    }

    public string PlayerId
    {
        get
        {
            if (!string.IsNullOrEmpty(playerIdOverride)) return playerIdOverride;
            var id = PlayerPrefs.GetString("player_id", "");
            if (string.IsNullOrEmpty(id))
            {
                id = "player" + Guid.NewGuid().ToString("N").Substring(0, 8);
                PlayerPrefs.SetString("player_id", id);
                PlayerPrefs.Save();
            }
            return id;
        }
    }

    // Evita pagina de avertizare ngrok (free) care ar intoarce HTML in loc de JSON.
    static void Common(UnityWebRequest req) => req.SetRequestHeader("ngrok-skip-browser-warning", "true");

    string Url(string path) =>
        $"{baseUrl.TrimEnd('/')}/{(useProductionUrls ? "webhook" : "webhook-test")}/{path}";

    /// O tura de conversatie: trimite WAV-ul terapeutului + starea locala (disorganization + trust), primeste raspunsul pacientului.
    /// Multipart construit manual: campurile text NU au Content-Type, ca n8n sa le puna in body.*
    /// (WWWForm adauga Content-Type pe fiecare camp si n8n le trateaza ca fisiere binare.)
    public IEnumerator SendTurn(byte[] wav, int disorganizationLevel, int trustIdx,
                                Action<PatientReply, double> onOk, Action<string> onError)
    {
        string boundary = "----PatientVR" + Guid.NewGuid().ToString("N");
        string patientId = PatientId;     // fixat la inceputul turei (include _control daca a picat fara psihoza)
        string chatPath = ChatPath;
        int clampedDisorg = CurrentHasPsychosis ? Mathf.Clamp(disorganizationLevel, 1, 5) : 1;
        int clampedTrustIdx = PatientTrustLevels.Clamp(trustIdx);
        string trustName = PatientTrustLevels.ToName(clampedTrustIdx);
        byte[] body;
        using (var ms = new MemoryStream())
        {
            void Write(string t) { var b = Encoding.UTF8.GetBytes(t); ms.Write(b, 0, b.Length); }
            void Field(string name, string value) =>
                Write($"--{boundary}\r\nContent-Disposition: form-data; name=\"{name}\"\r\n\r\n{value}\r\n");

            Field("patient_id", patientId);
            Field("player_id", PlayerId);
            Field("disorganization_level", clampedDisorg.ToString());
            Field("trust_name", trustName);
            Field("trust_level", trustName);
            Field("trust_idx", clampedTrustIdx.ToString());

            // "data" = numele implicit al proprietatii binare citite de nodul ElevenLabs STT
            Write($"--{boundary}\r\nContent-Disposition: form-data; name=\"data\"; filename=\"audio.wav\"\r\nContent-Type: audio/wav\r\n\r\n");
            ms.Write(wav, 0, wav.Length);
            Write($"\r\n--{boundary}--\r\n");
            body = ms.ToArray();
        }

        double t0 = Time.realtimeSinceStartupAsDouble;
        using (var req = new UnityWebRequest(Url(chatPath), "POST"))
        {
            req.uploadHandler = new UploadHandlerRaw(body);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "multipart/form-data; boundary=" + boundary);
            req.timeout = timeoutSeconds;
            Common(req);
            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke($"Chat {req.responseCode}: {req.error}\n{req.downloadHandler.text}");
                yield break;
            }
            double rtt = Time.realtimeSinceStartupAsDouble - t0;
            try
            {
                var reply = JsonUtility.FromJson<PatientReply>(req.downloadHandler.text);
                onOk?.Invoke(reply, rtt);
            }
            catch (Exception e) { onError?.Invoke("JSON invalid: " + e.Message + "\n" + req.downloadHandler.text); }
        }
    }

    /// Salveaza sesiunea in memoria pe termen lung (Session to long-term) si sterge chat-ul + starea.
    public IEnumerator EndSession(Action<string> onDone, Action<string> onError) =>
        DeleteWithBody(sessionEndPath, onDone, onError);

    /// Reset total pentru acest player + pacient (End of game): sterge chat + stare + memoria.
    public IEnumerator EndGame(Action<string> onDone, Action<string> onError) =>
        DeleteWithBody(endGamePath, onDone, onError);

    IEnumerator DeleteWithBody(string path, Action<string> onDone, Action<string> onError)
    {
        string json = JsonUtility.ToJson(new Ids { player_id = PlayerId, patient_id = PatientId });
        using (var req = new UnityWebRequest(Url(path), "DELETE"))
        {
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            Common(req);
            req.timeout = timeoutSeconds;
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success) onDone?.Invoke(req.downloadHandler.text);
            else onError?.Invoke($"{path} {req.responseCode}: {req.error}\n{req.downloadHandler.text}");
        }
    }

    [Serializable] class Ids { public string player_id; public string patient_id; }
}