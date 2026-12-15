using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

/// Menu pause de la visite (bouton menu de la manette gauche) : reprendre, recommencer, quitter,
/// langue, sous-titres, mode assis, guide visible, volumes, et questions au guide (reponses enregistrees, hors ligne).
public class VisitMenu : MonoBehaviour
{
    [System.Serializable]
    public class Question
    {
        public string question, questionEn;
        [TextArea] public string text, textEn;
        public AudioClip clip, clipEn;
    }

    public Transform head;
    public AudioSource answerVoice;
    public Question[] questions;
    [SerializeField] float distance = 1.15f;

    static readonly Color Panel = new(0.03f, 0.04f, 0.09f, 0.94f);
    static readonly Color Button = new(0.33f, 0.09f, 0.09f, 1f);
    static readonly Color Gold = new(0.88f, 0.69f, 0.29f, 1f);
    static readonly Color Linen = new(0.95f, 0.91f, 0.82f, 1f);

    InputAction toggle;
    Canvas canvas;
    TMP_Text title, answer, help, voiceLabel, ambientLabel, questionsTitle;
    readonly List<(TMP_Text label, System.Func<string> text)> labels = new();
    GameObject hint;
    AiGuideClient ai;
    float nextRefresh;
    float hintUntil;
    bool open;

    public bool IsOpen => open;

    void Awake()
    {
        toggle = new InputAction("Menu", InputActionType.Button);
        toggle.AddBinding("<XRController>{LeftHand}/menuButton");
        toggle.AddBinding("<XRController>{LeftHand}/{MenuButton}");
        toggle.AddBinding("<Keyboard>/m");
        ai = GetComponent<AiGuideClient>();
        if (ai == null) ai = gameObject.AddComponent<AiGuideClient>();
        ai.answerVoice = answerVoice;
        ai.Changed += (state, text) => { if (answer != null) { answer.text = text; Refresh(); } };
        Build();
        BuildHint();
        canvas.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        toggle.performed += OnToggle;
        toggle.Enable();
        VisitSettings.Changed += Refresh;
    }

    void OnDisable()
    {
        toggle.performed -= OnToggle;
        toggle.Disable();
        VisitSettings.Changed -= Refresh;
    }

    void OnDestroy() => toggle.Dispose();

    static string VignetteLabel() => VisitSettings.ComfortVignette switch
    {
        0 => VisitSettings.T("non", "off"),
        1 => VisitSettings.T("légère", "light"),
        _ => VisitSettings.T("normale", "normal"),
    };

    void OnToggle(InputAction.CallbackContext _) => SetOpen(!open);

    // Casque retire ou menu Meta ouvert : la visite se met en pause (le menu attend le visiteur).
    void OnApplicationFocus(bool focus) { if (!focus) AutoPause(); }
    void OnApplicationPause(bool paused) { if (paused) AutoPause(); }

    void AutoPause()
    {
        if (Application.isEditor || open || canvas == null || !VisitSettings.AutoPause) return;
        SetOpen(true);
    }

    bool handMenuWas;

    /// Mains (sans manettes) : le geste "menu" de la main gauche (pincer, paume vers soi) ouvre ou ferme le menu.
    void PollHandMenu()
    {
        var hand = UnityEngine.XR.Hands.MetaAimHand.left;
        bool pressed = hand != null && hand.added
            && (hand.aimFlags.ReadValue() & (int)UnityEngine.XR.Hands.MetaAimFlags.MenuPressed) != 0;
        if (pressed && !handMenuWas) SetOpen(!open);
        handMenuWas = pressed;
    }

    void Update()
    {
        PollHandMenu();
        if (open && Time.unscaledTime >= nextRefresh)
        {
            nextRefresh = Time.unscaledTime + 0.25f;
            Refresh();
        }
        if (hint != null && hint.activeSelf)
        {
            PlaceInFront(hint.transform, 1.6f, -0.05f);
            if (Time.unscaledTime > hintUntil) hint.SetActive(false);
        }
    }

    public void SetOpen(bool value)
    {
        open = value;
        VisitSettings.Paused = value;
        Time.timeScale = value ? 0f : 1f;
        AudioListener.pause = value;
        if (!value && answerVoice != null) answerVoice.Stop();
        if (!value && ai != null) ai.Cancel();
        if (value)
        {
            PlaceInFront(canvas.transform, distance, -0.05f);
            answer.text = "";
            if (hint != null) hint.SetActive(false);
            Refresh();
        }
        canvas.gameObject.SetActive(value);
    }

    /// Pose un panneau devant le visiteur, a l'horizontale (il ne suit pas la tete ensuite).
    void PlaceInFront(Transform t, float dist, float drop)
    {
        var fwd = head.forward;
        fwd.y = 0;
        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
        fwd.Normalize();
        t.position = head.position + fwd * dist + Vector3.up * drop;
        t.rotation = Quaternion.LookRotation(fwd);
    }

    void Refresh()
    {
        foreach (var (label, text) in labels) label.text = text();
    }

    // ------------------------------------------------------------------ actions

    void Resume() => SetOpen(false);

    void Restart()
    {
        SetOpen(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void Quit()
    {
        SetOpen(false);
        Application.Quit();
    }

    void Ask(Question q)
    {
        ai.Cancel();
        bool en = VisitSettings.English && q.clipEn != null;
        answer.text = en ? q.textEn : q.text;
        if (answerVoice == null) return;
        answerVoice.Stop();
        answerVoice.clip = en ? q.clipEn : q.clip;
        answerVoice.Play();
    }

    string AiLabel() => ai.Current switch
    {
        AiGuideClient.State.NeedsConsent => VisitSettings.T("J'accepte : poser ma question", "I agree: ask my question"),
        AiGuideClient.State.Recording => VisitSettings.T("Terminer ma question", "Finish my question"),
        AiGuideClient.State.Searching or AiGuideClient.State.Thinking => VisitSettings.T("Patiente…", "Please wait…"),
        AiGuideClient.State.Speaking => VisitSettings.T("Arrêter la réponse", "Stop the answer"),
        _ => VisitSettings.T("Poser ma propre question à voix haute (guide IA)", "Ask my own question out loud (AI guide)"),
    };

    static string Percent(float v) => Mathf.RoundToInt(v * 100) + " %";
    static string YesNo(bool v) => VisitSettings.T(v ? "oui" : "non", v ? "on" : "off");

    // ------------------------------------------------------------------ construction

    void Build()
    {
        var go = new GameObject("MenuPause", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(TrackedDeviceGraphicRaycaster));
        go.transform.SetParent(transform, false);
        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = head.GetComponent<Camera>();
        canvas.sortingOrder = 200;
        var rect = (RectTransform)go.transform;
        rect.sizeDelta = new Vector2(1000, 1360);
        rect.localScale = Vector3.one * 0.001f;

        var bg = Rect("Fond", rect, Vector2.zero, new Vector2(1000, 1360));
        bg.gameObject.AddComponent<Image>().color = Panel;

        float y = 620;
        title = Text(rect, new Vector2(0, y), new Vector2(940, 70), 52, Gold);
        labels.Add((title, () => VisitSettings.T("Pause — Palais Jacques-Cœur", "Pause — Jacques Coeur's Palace")));
        Btn(rect, new Vector2(445, y), 72, () => "X", Resume, 40);

        y -= 100;
        Btn(rect, new Vector2(-310, y), 290, () => VisitSettings.T("Reprendre", "Resume"), Resume);
        Btn(rect, new Vector2(0, y), 290, () => VisitSettings.T("Recommencer", "Restart"), Restart);
        Btn(rect, new Vector2(310, y), 290, () => VisitSettings.T("Quitter", "Quit"), Quit);

        y -= 100;
        Btn(rect, new Vector2(-235, y), 450, () => VisitSettings.T("Langue : Français", "Language: English"),
            () => VisitSettings.Language = VisitSettings.English ? VisitSettings.Lang.Fr : VisitSettings.Lang.En);
        Btn(rect, new Vector2(235, y), 450, () => VisitSettings.T("Sous-titres : ", "Subtitles: ") + YesNo(VisitSettings.Subtitles),
            () => VisitSettings.Subtitles = !VisitSettings.Subtitles);

        y -= 90;
        Btn(rect, new Vector2(-235, y), 450, () => VisitSettings.T("Mode assis : ", "Seated mode: ") + YesNo(VisitSettings.Seated),
            () => VisitSettings.Seated = !VisitSettings.Seated);
        Btn(rect, new Vector2(235, y), 450, () => VisitSettings.T("Guide visible : ", "Show guide: ") + YesNo(VisitSettings.GuideVisible),
            () => VisitSettings.GuideVisible = !VisitSettings.GuideVisible);

        y -= 90;
        Btn(rect, new Vector2(-235, y), 450, () => VisitSettings.T("Portail (réalité mixte) : ", "Mixed reality portal: ")
            + YesNo(VisitSettings.MixedRealityPortal), () => VisitSettings.MixedRealityPortal = !VisitSettings.MixedRealityPortal, 32);
        Btn(rect, new Vector2(235, y), 450, () => VisitSettings.T("Vignette anti-nausée : ", "Comfort vignette: ") + VignetteLabel(),
            () => VisitSettings.ComfortVignette = VisitSettings.ComfortVignette + 1, 32);

        y -= 90;
        Btn(rect, new Vector2(-235, y), 450, () => VisitSettings.T("Menu auto (casque retiré) : ", "Auto menu (headset off): ")
            + YesNo(VisitSettings.AutoPause), () => VisitSettings.AutoPause = !VisitSettings.AutoPause, 30);
        Btn(rect, new Vector2(235, y), 450, () => VisitSettings.T("Aide au départ : ", "Start help: ") + YesNo(VisitSettings.StartHelp),
            () => VisitSettings.StartHelp = !VisitSettings.StartHelp, 32);

        y -= 100;
        VolumeRow(rect, new Vector2(-235, y), () => VisitSettings.T("Voix ", "Voice ") + Percent(VisitSettings.VoiceVolume),
            d => VisitSettings.VoiceVolume = Mathf.Round((VisitSettings.VoiceVolume + d) * 10) / 10);
        VolumeRow(rect, new Vector2(235, y), () => VisitSettings.T("Ambiance ", "Ambience ") + Percent(VisitSettings.AmbientVolume),
            d => VisitSettings.AmbientVolume = Mathf.Round((VisitSettings.AmbientVolume + d) * 10) / 10);

        y -= 95;
        questionsTitle = Text(rect, new Vector2(0, y), new Vector2(940, 60), 40, Gold);
        labels.Add((questionsTitle, () => VisitSettings.T("Questions à Jacques Cœur", "Questions for Jacques Coeur")));

        y -= 75;
        for (int i = 0; i < questions.Length; i++)
        {
            var q = questions[i];
            var pos = new Vector2(i % 2 == 0 ? -235 : 235, y - (i / 2) * 85);
            Btn(rect, pos, 450, () => VisitSettings.T(q.question, q.questionEn), () => Ask(q), 32);
        }
        y -= ((questions.Length + 1) / 2) * 85;
        Btn(rect, new Vector2(0, y), 920, AiLabel, () => ai.Press(), 34);
        y -= 150;

        answer = Text(rect, new Vector2(0, y), new Vector2(920, 230), 30, Linen);
        answer.alignment = TextAlignmentOptions.Top;

        help = Text(rect, new Vector2(0, -645), new Vector2(940, 50), 28, new Color(Linen.r, Linen.g, Linen.b, 0.7f));
        labels.Add((help, () => VisitSettings.T("Bouton Menu de la manette gauche (ou pincer, paume gauche vers soi) : ouvrir / fermer ce menu",
            "Left controller Menu button (or pinch, left palm facing you): open / close this menu")));
        Refresh();
    }

    void BuildHint()
    {
        hint = new GameObject("AideMenu", typeof(RectTransform), typeof(Canvas));
        hint.transform.SetParent(transform, false);
        var c = hint.GetComponent<Canvas>();
        c.renderMode = RenderMode.WorldSpace;
        c.sortingOrder = 150;
        var rect = (RectTransform)hint.transform;
        rect.sizeDelta = new Vector2(1000, 130);
        rect.localScale = Vector3.one * 0.001f;
        rect.gameObject.AddComponent<Image>().color = new Color(Panel.r, Panel.g, Panel.b, 0.75f);
        var t = Text(rect, Vector2.zero, new Vector2(980, 120), 32, Linen);
        t.text = VisitSettings.T("Bouton Menu de la manette gauche : réglages et questions\nVise un point doré et appuie sur la gâchette : Jacques Cœur te raconte",
            "Left controller Menu button: settings and questions\nAim at a golden dot and pull the trigger: Jacques Coeur tells you about it");
        hintUntil = 12f;
        hint.SetActive(VisitSettings.StartHelp);
    }

    void VolumeRow(RectTransform parent, Vector2 pos, System.Func<string> text, System.Action<float> change)
    {
        var label = Text(parent, pos + new Vector2(-60, 0), new Vector2(300, 70), 36, Linen);
        labels.Add((label, text));
        Btn(parent, pos + new Vector2(130, 0), 80, () => "-", () => change(-0.1f), 48);
        Btn(parent, pos + new Vector2(220, 0), 80, () => "+", () => change(0.1f), 48);
    }

    void Btn(RectTransform parent, Vector2 pos, float width, System.Func<string> text, System.Action onClick, float size = 36)
    {
        var r = Rect("Bouton", parent, pos, new Vector2(width, 72));
        var img = r.gameObject.AddComponent<Image>();
        img.color = Button;
        var b = r.gameObject.AddComponent<UnityEngine.UI.Button>();
        var colors = b.colors;
        colors.highlightedColor = new Color(1.5f, 1.3f, 1f);
        colors.pressedColor = new Color(0.7f, 0.6f, 0.5f);
        b.colors = colors;
        b.onClick.AddListener(() => onClick());
        var label = Text(r, Vector2.zero, new Vector2(width - 16, 68), size, Linen);
        labels.Add((label, text));
    }

    static RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false);
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return r;
    }

    static TMP_Text Text(Transform parent, Vector2 pos, Vector2 size, float fontSize, Color color)
    {
        var r = Rect("Texte", parent, pos, size);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.fontSize = fontSize;
        // Textes longs (anglais, reponses) : la taille baisse un peu plutot que de deborder.
        t.enableAutoSizing = true;
        t.fontSizeMax = fontSize;
        t.fontSizeMin = fontSize * 0.7f;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }
}
