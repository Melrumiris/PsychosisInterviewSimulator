using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// Orchestreaza: microfon -> n8n -> audio si mentine local (in memorie) starea de trust si dezorganizare per pacient.
/// Pune-l pe un GameObject "Patient" impreuna cu N8nClient, MicRecorder si un AudioSource.
[RequireComponent(typeof(N8nClient), typeof(MicRecorder), typeof(AudioSource))]
public class PatientSessionController : MonoBehaviour
{
    [Tooltip("Cate ture pozitive nete sunt necesare ca trust-ul local sa urce cu un nivel (identic cu UP_STEPS=2 din n8n v2).")]
    [Min(1)] public int trustUpSteps = 2;
    [Tooltip("Aplica latenta simulata (response_latency_ms) minus timpul real deja scurs. Debifat = raspunde cat de repede poate.")]
    public bool applySimulatedLatency = true;
    [Tooltip("Multiplicator pentru latenta simulata (1 = valoarea din n8n).")]
    public float simulatedLatencyScale = 1f;
    public bool logNonverbalForLater = true;   // doar loghează, nu animă (etapa următoare)
    [Tooltip("Afiseaza panoul de debug OnGUI (doar afisare stare/log + butoane de test, fara selectie manuala de trust/dezorganizare).")]
    public bool showDebugGui = true;

    N8nClient api; MicRecorder mic; AudioSource speaker;
    enum State { Idle, Recording, Waiting, Speaking, Ending }
    State state = State.Idle;
    readonly StringBuilder log = new StringBuilder();
    readonly Dictionary<string, PatientLocalState> patientStates = new Dictionary<string, PatientLocalState>(StringComparer.OrdinalIgnoreCase);
    Vector2 scroll;
    PatientReply last;
    double tRelease, tReply;   // pentru latenta perceputa

    public PatientLocalState CurrentPatientState => GetOrCreateState(api.PatientId);
    public bool CurrentHasPsychosis => api.CurrentHasPsychosis;
    public int CurrentTrustIdx => CurrentPatientState.trustIdx;
    public string CurrentTrustName => CurrentPatientState.TrustName;
    public int CurrentDisorganizationLevel => api.CurrentHasPsychosis ? Mathf.Clamp(CurrentPatientState.disorganizationLevel, 1, 5) : 1;

    public bool HasPsychosis(int patientIndex) => api.HasPsychosis(patientIndex);
    public bool HasPsychosis(string patientId) => api.HasPsychosis(patientId);

    public PatientLocalState GetOrCreateState(string patientId)
    {
        api.EnsurePsychosisProfilesInitialized();
        if (string.IsNullOrEmpty(patientId)) patientId = api.PatientId;
        if (patientStates.TryGetValue(patientId, out var existing)) return existing;

        bool isControl = patientId.EndsWith("_control", StringComparison.OrdinalIgnoreCase);
        bool hasPsychosis = !isControl && api.HasPsychosis(patientId);
        var entry = api.FindPatient(patientId);
        int initTrust = entry != null ? entry.initialTrustLevel : 1;
        int initDisorg = hasPsychosis && entry != null ? entry.disorganizationLevel : 1;

        var created = new PatientLocalState(patientId, hasPsychosis, initTrust, initDisorg);
        patientStates[patientId] = created;
        return created;
    }

    public void SelectPatient(int index)
    {
        if (state != State.Idle || api == null || api.patients == null || api.patients.Length == 0) return;
        api.SelectPatient(index);
        var st = CurrentPatientState;
        Log($"Pacient activ: {api.PatientLabel} [{api.PatientId}] | local trust={st.TrustName} ({st.trustIdx}/5) | disorg={CurrentDisorganizationLevel}");
    }

    public bool SelectPatientById(string patientId)
    {
        if (state != State.Idle || api == null) return false;
        if (!api.SelectPatientById(patientId)) return false;
        var st = CurrentPatientState;
        Log($"Pacient activ: {api.PatientLabel} [{api.PatientId}] | local trust={st.TrustName} ({st.trustIdx}/5) | disorg={CurrentDisorganizationLevel}");
        return true;
    }

    public void SetCurrentTrustLevel(int trustIdx) => SetTrustLevel(api.PatientId, trustIdx);

    public void SetTrustLevel(string patientId, int trustIdx)
    {
        var st = GetOrCreateState(patientId);
        st.trustIdx = PatientTrustLevels.Clamp(trustIdx);
        st.trustProgress = 0;
    }

    public void SetCurrentDisorganizationLevel(int level) => SetDisorganizationLevel(api.PatientId, level);

    public void SetDisorganizationLevel(string patientId, int level)
    {
        var st = GetOrCreateState(patientId);
        st.disorganizationLevel = st.hasPsychosis ? Mathf.Clamp(level, 1, 5) : 1;
    }

    public void ResetLocalState(string patientId)
    {
        if (!string.IsNullOrEmpty(patientId)) patientStates.Remove(patientId);
    }

    public void ResetAllLocalStates() => patientStates.Clear();

    /// Pentru pornirea unui joc nou in aceeasi rulare: da din nou cu banul 50/50 pentru toti pacientii si reseteaza starile locale.
    public void RerollAllPatientsForNewGame()
    {
        if (state != State.Idle || api == null) return;
        api.RollPsychosisProfiles();
        ResetAllLocalStates();
        Log($"[profiluri 50/50] {api.FormatRolledProfilesSummary()}");
        var st = CurrentPatientState;
        Log($"Pacient activ: {api.PatientLabel} [{api.PatientId}] | local trust={st.TrustName} ({st.trustIdx}/5) | disorg={CurrentDisorganizationLevel}");
    }

    void Awake()
    {
        api = GetComponent<N8nClient>();
        mic = GetComponent<MicRecorder>();
        speaker = GetComponent<AudioSource>();
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
#endif
        api.EnsurePsychosisProfilesInitialized();
        Log($"[profiluri 50/50] {api.FormatRolledProfilesSummary()}");
        var st = CurrentPatientState;
        Log($"patient_id={api.PatientId}  player_id={api.PlayerId}  trust={st.TrustName}({st.trustIdx}/5)  disorg={CurrentDisorganizationLevel}");
    }

    void Update()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Space)) BeginTalk();
        if (Input.GetKeyUp(KeyCode.Space))   EndTalk();
#endif
    }

    // ---- API public (le poti lega mai tarziu la butoane VR / OVRInput) ----
    public void BeginTalk()
    {
        if (state != State.Idle) return;
        mic.StartRecording();
        state = State.Recording;
    }

    public void EndTalk()
    {
        if (state != State.Recording) return;
        byte[] wav = mic.StopRecording();
        if (wav == null) { state = State.Idle; return; }
        tRelease = Time.realtimeSinceStartupAsDouble;
        state = State.Waiting;
        StartCoroutine(Turn(wav));
    }

    public void SaveSessionToMemory() { if (state == State.Idle) StartCoroutine(EndFlow(false)); }
    public void ResetEverything() { if (state == State.Idle) StartCoroutine(EndFlow(true)); }

    /// End of game (sterge chat + memorie) si apoi inchide aplicatia. Daca cererea esueaza, ramane deschis.
    public void EndGameAndQuit() { if (state == State.Idle) StartCoroutine(EndGameThenQuit()); }

    IEnumerator EndGameThenQuit()
    {
        state = State.Ending;
        string activePatientId = api.PatientId;
        string res = null, err = null;
        Log("End of game...");
        yield return api.EndGame(r => res = r, e => err = e);
        if (err != null)
        {
            Log("EROARE End of game, nu inchid aplicatia: " + err);
            state = State.Idle;
            yield break;
        }
        ResetLocalState(activePatientId);
        Log("End of game OK. Inchid aplicatia.");
        yield return new WaitForSecondsRealtime(1f);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---- fluxuri ----
    IEnumerator Turn(byte[] wav)
    {
        string activePatientId = api.PatientId;
        PatientLocalState patientState = GetOrCreateState(activePatientId);
        int sentTrustIdx = patientState.trustIdx;
        string sentTrustName = patientState.TrustName;
        int sentDisorg = api.CurrentHasPsychosis ? Mathf.Clamp(patientState.disorganizationLevel, 1, 5) : 1;

        PatientReply reply = null; double rtt = 0; string err = null;
        yield return api.SendTurn(wav, sentDisorg, sentTrustIdx, (r, t) => { reply = r; rtt = t; }, e => err = e);

        if (err != null) { Log("EROARE: " + err); state = State.Idle; yield break; }

        last = reply;
        tReply = Time.realtimeSinceStartupAsDouble;
        patientState.ApplyTurnResult(reply, trustUpSteps);

        Log($"Pacient: {reply.spoken_response}");
        Log($"  RTT {rtt:F1}s | local_trust={sentTrustName}->{patientState.TrustName} (prog {patientState.trustProgress}/{trustUpSteps}) " +
            $"| n8n_trust={reply.clinical_state?.current_trust_level} " +
            $"| disorg={sentDisorg} (n8n={reply.clinical_state?.applied_disorganization_level}) " +
            $"| topics=[{string.Join(",", reply.clinical_state?.disclosed_topics ?? new string[0])}]");
        if (reply.debug != null && (!string.IsNullOrEmpty(reply.debug.trust_before) || reply.debug.turn > 0))
        {
            var d = reply.debug;
            Log($"  [trust] {d.trust_before} -> {reply.clinical_state?.current_trust_level} " +
                $"(delta {d.trust_delta:+#;-#;0}, progres {d.trust_progress}) \"{d.trust_reason}\" | profil={d.variant} tura={d.turn}");
            if (d.repetition_flag) Log($"  [!] replica seamana cu una recenta (similaritate {d.repetition_similarity:F2})");
        }
        if (logNonverbalForLater && reply.nonverbal_behavior != null)
            Log($"  (nonverbal, neaplicat inca) {JsonUtility.ToJson(reply.nonverbal_behavior)}");

        state = State.Speaking;
        yield return PlayAudio(reply.audio_base64, reply.audio_mime_type);
        state = State.Idle;
    }

    IEnumerator PlayAudio(string b64, string mime)
    {
        if (string.IsNullOrEmpty(b64)) { Log("(fara audio in raspuns)"); yield break; }

        string m = (mime ?? "").ToLowerInvariant();
        AudioType type = m.Contains("wav") ? AudioType.WAV : m.Contains("ogg") ? AudioType.OGGVORBIS : AudioType.MPEG;
        string ext = type == AudioType.WAV ? "wav" : type == AudioType.OGGVORBIS ? "ogg" : "mp3";

        string head = b64.Substring(0, Math.Min(30, b64.Length));
        Log($"[audio] base64 length={b64.Length} start=\"{head}\" mime={mime}");
        if (b64.StartsWith("filesystem"))
        {
            Log("[audio] EROARE: n8n a trimis o referinta 'filesystem', nu audio. Foloseste getBinaryDataBuffer in nodul Code.");
            yield break;
        }

        byte[] bytes = null; string path = null; string decodeErr = null;
        try
        {
            bytes = Convert.FromBase64String(b64);
            path = Path.Combine(Application.persistentDataPath, "patient_reply." + ext);
            File.WriteAllBytes(path, bytes);
        }
        catch (Exception e) { decodeErr = e.Message; }
        if (decodeErr != null) { Log("[audio] EROARE decodare/scriere: " + decodeErr); yield break; }
        Log($"[audio] bytes={bytes.Length} fisier={path}");

        using (var req = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, type))
        {
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success) { Log("Audio: " + req.error); yield break; }

            AudioClip clip = null; string clipErr = null;
            try { clip = DownloadHandlerAudioClip.GetContent(req); } catch (Exception e) { clipErr = e.Message; }
            if (clip == null) { Log("[audio] EROARE clip: " + clipErr); yield break; }
            speaker.clip = clip;

            // Latenta simulata (simptom) minus timpul real deja scurs de la eliberarea butonului.
            double realElapsed = Time.realtimeSinceStartupAsDouble - tRelease;
            double target = (applySimulatedLatency && last?.nonverbal_behavior != null)
                ? last.nonverbal_behavior.response_latency_ms / 1000.0 * simulatedLatencyScale : 0;
            double wait = Math.Max(0, target - realElapsed);
            if (wait > 0) yield return new WaitForSecondsRealtime((float)wait);

            speaker.Play();
            double tPlay = Time.realtimeSinceStartupAsDouble;
            Log($"[latenta] tinta simulata={target:F1}s | real inainte de asteptare={realElapsed:F1}s | " +
                $"asteptare adaugata={wait:F1}s | total perceput={tPlay - tRelease:F1}s | " +
                $"n8n+retea={tReply - tRelease:F1}s");

            var listener = FindFirstObjectByType<AudioListener>();
            Log($"[audio] clip={clip.length:F1}s ch={clip.channels} | volume={speaker.volume} mute={speaker.mute} " +
                $"spatialBlend={speaker.spatialBlend} | AudioListener={(listener ? listener.name : "LIPSA")} " +
                $"| AudioListener.volume={AudioListener.volume} pause={AudioListener.pause}");

            float timeout = Time.realtimeSinceStartup + clip.length + 2f;
            while (speaker.isPlaying && Time.realtimeSinceStartup < timeout) yield return null;
        }
    }

    IEnumerator EndFlow(bool fullReset)
    {
        state = State.Ending;
        string activePatientId = api.PatientId;
        string res = null, err = null;
        Log(fullReset ? "End of game..." : "Salvez sesiunea in memorie (poate dura 10-20 s)...");
        yield return fullReset ? api.EndGame(r => res = r, e => err = e)
                               : api.EndSession(r => res = r, e => err = e);
        if (err != null)
        {
            Log("EROARE: " + err);
        }
        else
        {
            if (fullReset)
            {
                ResetLocalState(activePatientId);
                Log($"OK: {res} (stare locala resetata pentru {activePatientId})");
            }
            else
            {
                var st = GetOrCreateState(activePatientId);
                st.OnSessionEnded();
                Log($"OK: {res} (trust local pregatit pentru sesiunea urmatoare: {st.TrustName})");
            }
        }
        state = State.Idle;
    }

    // ---- UI debug ----
    readonly System.Collections.Generic.List<string> lines = new System.Collections.Generic.List<string>();
    public string StateName => state.ToString();
    public bool IsIdle => state == State.Idle;
    public string RecentLog(int n)
    {
        int start = Mathf.Max(0, lines.Count - n);
        return string.Join("\n", lines.GetRange(start, lines.Count - start));
    }

    void Log(string s) { log.AppendLine(s); lines.Add(s); Debug.Log(s); scroll.y = float.MaxValue; }

    void OnGUI()
    {
        if (!showDebugGui || api == null) return;

        GUILayout.BeginArea(new Rect(10, 10, 560, Screen.height - 20), GUI.skin.box);
        GUILayout.Label($"Stare: {state}   (tine apasat SPACE sau butonul pentru a vorbi)");

        GUI.enabled = state == State.Idle || state == State.Recording;
        string label = state == State.Recording ? "■ Eliberează ca să trimiți" : "● Ține apăsat: vorbește";
        var r = GUILayoutUtility.GetRect(540, 60);
        if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) BeginTalk();
        if (Event.current.type == EventType.MouseUp && state == State.Recording) EndTalk();
        GUI.Box(r, label);

        GUI.enabled = state == State.Idle;
        var st = CurrentPatientState;
        GUILayout.Label($"Activ: {api.PatientLabel}   [{api.PatientId}]");
        GUILayout.Label($"Trust local: {st.TrustName} ({st.trustIdx}/5, progres {st.trustProgress}/{trustUpSteps}) | Dezorganizare: {CurrentDisorganizationLevel}");
        if (GUILayout.Button("Încheie sesiunea (salvează în memorie)", GUILayout.Height(35))) SaveSessionToMemory();
        if (GUILayout.Button("End of game (șterge tot)", GUILayout.Height(30))) ResetEverything();
        GUI.enabled = true;

        scroll = GUILayout.BeginScrollView(scroll);
        GUILayout.Label(log.ToString());
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
}