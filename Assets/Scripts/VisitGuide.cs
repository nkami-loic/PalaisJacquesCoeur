using System.Collections;
using TMPro;
using UnityEngine;

/// Guide de la visite : la voix de Jacques Coeur se declenche quand le visiteur entre dans chaque lieu,
/// avec sous-titres devant les yeux. La derniere replique lance la scene finale.
public class VisitGuide : MonoBehaviour
{
    [System.Serializable]
    public class Line
    {
        public AudioClip clip, clipEn;
        [TextArea] public string text, textEn;
        public int zone;
    }

    [System.Serializable]
    public class Zone
    {
        public string name;
        public Bounds bounds;
    }

    public Line[] lines;
    public Zone[] zones;
    public Transform head;
    public AudioSource voice;
    public AudioSource wind;
    public TMP_Text subtitle;
    public GameObject subtitlePanel;
    public FinaleGlow finale;
    [SerializeField] float startDelay = 2.5f;
    [SerializeField] float gap = 0.8f;
    [SerializeField] float windInCourtyard = 0.35f;
    [SerializeField] float windIndoors = 0.06f;

    int next;
    bool speaking;
    float startTime;

    /// Lieu le plus avance atteint (les repliques ne reviennent jamais en arriere).
    public int ReachedZone { get; private set; }
    public bool Finished => next >= lines.Length && !speaking;
    /// Replique en cours ou derniere dite (-1 avant la premiere).
    public int CurrentLine { get; private set; } = -1;
    public bool Speaking => speaking;
    /// Vrai seulement quand c'est Jacques Coeur qui parle (pas un autre personnage).
    public bool GuideSpeaking => speaking && speaker == null;
    /// Personnage qui parle en ce moment (null : le guide).
    public AudioSource Speaker => speaker;
    AudioSource speaker;
    SoundGroup windGroup;

    void Start()
    {
        startTime = Time.time;
        subtitlePanel.SetActive(false);
        if (wind != null) windGroup = wind.GetComponent<SoundGroup>();
    }

    int CurrentZone()
    {
        if (head == null) return -1;
        for (int i = 0; i < zones.Length; i++)
            if (zones[i].bounds.Contains(head.position)) return i;
        return -1;
    }

    void Update()
    {
        // Sous-titres coupes depuis le menu : ils disparaissent tout de suite, meme au milieu d'une phrase.
        if (!VisitSettings.Subtitles && subtitlePanel.activeSelf) subtitlePanel.SetActive(false);
        int zone = CurrentZone();
        if (zone > ReachedZone) ReachedZone = zone;

        if (windGroup != null)
            windGroup.BaseVolume = Mathf.MoveTowards(windGroup.BaseVolume, zone == 0 ? windInCourtyard : windIndoors, Time.deltaTime * 0.2f);

        if (speaking || next >= lines.Length || Time.time - startTime < startDelay) return;
        if (lines[next].zone <= ReachedZone)
        {
            CurrentLine = next;
            StartCoroutine(Say(lines[next++], true));
        }
    }

    /// Fait parler le guide sur un detail vise par le visiteur (point d'interet).
    /// Refuse si le guide parle deja ; note = precision affichee seulement en sous-titre.
    public bool SayExtra(Line line) => SayExtra(line, null);

    /// Replique d'un autre personnage, jouee depuis sa propre source (sous-titres partages).
    public bool SayExtra(Line line, AudioSource from)
    {
        if (speaking || VisitSettings.Paused) return false;
        speaker = from;
        StartCoroutine(Say(line, false));
        return true;
    }

    IEnumerator Say(Line line, bool narration)
    {
        speaking = true;
        if (narration) speaker = null;
        var source = speaker != null ? speaker : voice;
        bool en = VisitSettings.English && line.clipEn != null;
        source.clip = en ? line.clipEn : line.clip;
        source.Play();
        bool last = narration && next >= lines.Length;
        if (last && finale != null) finale.Begin();

        // Les phrases defilent au rythme de la voix (proportionnel a leur longueur).
        var sentences = SplitSentences(en ? line.textEn : line.text);
        int total = 0;
        foreach (var s in sentences) total += s.Length;
        float length = source.clip != null ? source.clip.length : 4f;
        foreach (var s in sentences)
        {
            subtitle.text = s;
            subtitlePanel.SetActive(VisitSettings.Subtitles);
            yield return new WaitForSeconds(length * s.Length / Mathf.Max(1, total));
        }
        subtitlePanel.SetActive(false);
        yield return new WaitForSeconds(gap);
        speaking = false;
        speaker = null;
    }

    static string[] SplitSentences(string text)
    {
        var parts = new System.Collections.Generic.List<string>();
        int start = 0;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            bool end = c == '.' || c == '!' || c == '?' || (c == ':' && i - start > 40);
            if (end && (i + 1 == text.Length || text[i + 1] == ' '))
            {
                parts.Add(text.Substring(start, i + 1 - start).Trim());
                start = i + 1;
            }
        }
        if (start < text.Length && text.Substring(start).Trim().Length > 0) parts.Add(text.Substring(start).Trim());
        return parts.ToArray();
    }
}
