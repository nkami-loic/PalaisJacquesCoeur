using System;
using System.Collections;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

/// Guide IA (facultatif) : enregistre la question au micro, l'envoie au serveur du guide sur le PC
/// (meme Wi-Fi, trouve automatiquement), puis joue la reponse de Jacques Coeur.
/// Le micro ne s'ouvre que sur action du visiteur, apres son accord.
public class AiGuideClient : MonoBehaviour
{
    public enum State { Idle, NeedsConsent, Searching, Recording, Thinking, Speaking }

    public AudioSource answerVoice;
    [SerializeField] int maxSeconds = 10;
    [SerializeField] int sampleRate = 16000;
    [SerializeField] int discoveryPort = 8766;
    [SerializeField] float requestTimeout = 45f;

    public State Current { get; private set; }
    public static bool Consented
    {
        get => PlayerPrefs.GetInt("aiConsent", 0) == 1;
        set { PlayerPrefs.SetInt("aiConsent", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    /// Appele a chaque changement : (etat, texte a afficher).
    public event Action<State, string> Changed;

    string server;
    AudioClip recording;
    string device;
    float recordStart;

    [Serializable] class Reply { public bool ok; public string error, question, answer, audio; }

    /// Bouton du menu : demande l'accord, commence ou termine l'enregistrement.
    public void Press()
    {
        switch (Current)
        {
            case State.Idle:
                if (!Consented) { Set(State.NeedsConsent, Consent()); return; }
                StartCoroutine(Begin());
                break;
            case State.NeedsConsent:
                Consented = true;
                StartCoroutine(Begin());
                break;
            case State.Recording:
                StopAndSend();
                break;
            case State.Speaking:
                answerVoice.Stop();
                Set(State.Idle, "");
                break;
        }
    }

    public void Cancel()
    {
        if (Current == State.Recording) Microphone.End(device);
        if (answerVoice != null && Current == State.Speaking) answerVoice.Stop();
        StopAllCoroutines();
        Set(State.Idle, "");
    }

    static string Consent() => VisitSettings.T(
        "Guide IA : ta question est enregistrée au micro et envoyée à l'ordinateur du guide, qui la transcrit sur place. " +
        "Seul le texte de la question est envoyé au service d'IA Claude (Anthropic) pour préparer la réponse. Rien n'est conservé. " +
        "Appuie encore pour accepter, ou referme le menu.",
        "AI guide: your question is recorded with the microphone and sent to the guide's computer, which transcribes it there. " +
        "Only the text of the question goes to the Claude AI service (Anthropic) to prepare the answer. Nothing is kept. " +
        "Press again to accept, or close the menu.");

    IEnumerator Begin()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
        {
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
            float until = Time.realtimeSinceStartup + 15f;
            while (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone)
                   && Time.realtimeSinceStartup < until)
                yield return null;
        }
#endif
        if (Microphone.devices.Length == 0)
        {
            Set(State.Idle, VisitSettings.T("Aucun micro disponible.", "No microphone available."));
            yield break;
        }

        if (server == null)
        {
            Set(State.Searching, VisitSettings.T("Je cherche le guide sur le Wi-Fi…", "Looking for the guide on the Wi-Fi…"));
            var find = Discover();
            while (!find.IsCompleted) yield return null;
            server = find.Result;
            if (server == null)
            {
                Set(State.Idle, Offline());
                yield break;
            }
        }

        device = Microphone.devices[0];
        recording = Microphone.Start(device, false, maxSeconds, sampleRate);
        recordStart = Time.realtimeSinceStartup;
        Set(State.Recording, VisitSettings.T("Je t'écoute… Pose ta question, puis appuie pour terminer.",
            "I'm listening… Ask your question, then press to finish."));
    }

    void Update()
    {
        if (Current == State.Recording && Time.realtimeSinceStartup - recordStart >= maxSeconds - 0.1f) StopAndSend();
        if (Current == State.Speaking && answerVoice != null && !answerVoice.isPlaying) Current = State.Idle;
    }

    void StopAndSend()
    {
        int samples = Microphone.GetPosition(device);
        Microphone.End(device);
        if (samples < sampleRate / 2)
        {
            Set(State.Idle, VisitSettings.T("Je n'ai rien entendu. Réessaie.", "I didn't hear anything. Try again."));
            return;
        }
        var data = new float[samples * recording.channels];
        recording.GetData(data, 0);
        StartCoroutine(Send(EncodeWav(data, recording.channels, recording.frequency)));
    }

    IEnumerator Send(byte[] wav)
    {
        Set(State.Thinking, VisitSettings.T("Jacques Cœur réfléchit…", "Jacques Coeur is thinking…"));
        using var req = new UnityWebRequest(server + "/ask", "POST");
        req.uploadHandler = new UploadHandlerRaw(wav) { contentType = "audio/wav" };
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("X-Lang", VisitSettings.English ? "en" : "fr");
        req.timeout = Mathf.CeilToInt(requestTimeout);
        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success && req.responseCode != 500)
        {
            server = null;   // le PC a peut-etre change d'adresse : on le recherchera
            Set(State.Idle, Offline());
            yield break;
        }
        Reply reply;
        try { reply = JsonUtility.FromJson<Reply>(req.downloadHandler.text); }
        catch (Exception) { reply = null; }
        if (reply == null || !reply.ok)
        {
            Set(State.Idle, ErrorText(reply?.error, reply?.question));
            yield break;
        }

        string shown = VisitSettings.T("Ta question : ", "Your question: ") + reply.question + "\n\n" + reply.answer;
        var clip = string.IsNullOrEmpty(reply.audio) ? null : DecodeWav(Convert.FromBase64String(reply.audio));
        if (clip != null && answerVoice != null)
        {
            answerVoice.Stop();
            answerVoice.clip = clip;
            answerVoice.Play();
            Set(State.Speaking, shown);
        }
        else Set(State.Idle, shown);
    }

    static string Offline() => VisitSettings.T(
        "Le guide IA n'est pas joignable (ordinateur éteint ou autre Wi-Fi). Les questions enregistrées restent disponibles.",
        "The AI guide can't be reached (computer off or another Wi-Fi). The recorded questions are still available.");

    static string ErrorText(string error, string question)
    {
        string prefix = string.IsNullOrEmpty(question) ? "" : VisitSettings.T("Ta question : ", "Your question: ") + question + "\n\n";
        return prefix + error switch
        {
            "not_heard" => VisitSettings.T("Je n'ai pas compris. Réessaie, un peu plus fort.", "I didn't catch that. Try again, a little louder."),
            "busy" => VisitSettings.T("Trop de questions d'un coup : attends un instant.", "Too many questions at once: wait a moment."),
            "no_credentials" => VisitSettings.T("Le guide IA n'est pas encore configuré sur l'ordinateur (identifiants Claude manquants).",
                "The AI guide is not set up on the computer yet (missing Claude credentials)."),
            "offline" => VisitSettings.T("L'ordinateur du guide n'a pas accès à internet.", "The guide's computer has no internet access."),
            _ => VisitSettings.T("Le guide IA a rencontré un problème. Réessaie plus tard.", "The AI guide ran into a problem. Try again later."),
        };
    }

    void Set(State state, string text)
    {
        Current = state;
        Changed?.Invoke(state, text);
    }

    /// Cherche le serveur du guide : diffusion UDP sur le Wi-Fi, reponse du PC.
    Task<string> Discover() => Task.Run(() =>
    {
        try
        {
            using var udp = new UdpClient();
            udp.EnableBroadcast = true;
            udp.Client.ReceiveTimeout = 2500;
            var probe = Encoding.ASCII.GetBytes("PALAIS_GUIDE?");
            for (int attempt = 0; attempt < 2; attempt++)
            {
                udp.Send(probe, probe.Length, new IPEndPoint(IPAddress.Broadcast, discoveryPort));
                try
                {
                    var from = new IPEndPoint(IPAddress.Any, 0);
                    var answer = Encoding.ASCII.GetString(udp.Receive(ref from));
                    if (answer.StartsWith("PALAIS_GUIDE "))
                        return $"http://{from.Address}:{answer.Substring(13).Trim()}";
                }
                catch (SocketException) { }
            }
        }
        catch (Exception e) { Debug.LogWarning("Recherche du guide IA : " + e.Message); }
        return (string)null;
    });

    static byte[] EncodeWav(float[] samples, int channels, int rate)
    {
        var bytes = new byte[44 + samples.Length * 2];
        void W32(int o, int v) => BitConverter.GetBytes(v).CopyTo(bytes, o);
        void W16(int o, short v) => BitConverter.GetBytes(v).CopyTo(bytes, o);
        Encoding.ASCII.GetBytes("RIFF").CopyTo(bytes, 0);
        W32(4, bytes.Length - 8);
        Encoding.ASCII.GetBytes("WAVEfmt ").CopyTo(bytes, 8);
        W32(16, 16); W16(20, 1); W16(22, (short)channels); W32(24, rate);
        W32(28, rate * channels * 2); W16(32, (short)(channels * 2)); W16(34, 16);
        Encoding.ASCII.GetBytes("data").CopyTo(bytes, 36);
        W32(40, samples.Length * 2);
        for (int i = 0; i < samples.Length; i++)
            W16(44 + i * 2, (short)(Mathf.Clamp(samples[i], -1f, 1f) * short.MaxValue));
        return bytes;
    }

    /// Lit un WAV PCM 16 bits (format de VoiceStudio).
    static AudioClip DecodeWav(byte[] wav)
    {
        if (wav.Length < 44 || Encoding.ASCII.GetString(wav, 0, 4) != "RIFF") return null;
        int channels = 1, rate = 24000, bits = 16, pos = 12;
        while (pos + 8 <= wav.Length)
        {
            string id = Encoding.ASCII.GetString(wav, pos, 4);
            int size = BitConverter.ToInt32(wav, pos + 4);
            if (id == "fmt ")
            {
                channels = BitConverter.ToInt16(wav, pos + 10);
                rate = BitConverter.ToInt32(wav, pos + 12);
                bits = BitConverter.ToInt16(wav, pos + 22);
            }
            else if (id == "data" && bits == 16)
            {
                size = Math.Min(size, wav.Length - pos - 8);
                var data = new float[size / 2];
                for (int i = 0; i < data.Length; i++) data[i] = BitConverter.ToInt16(wav, pos + 8 + i * 2) / 32768f;
                var clip = AudioClip.Create("ReponseIA", data.Length / channels, channels, rate, false);
                clip.SetData(data, 0);
                return clip;
            }
            pos += 8 + size + (size & 1);
        }
        return null;
    }
}
