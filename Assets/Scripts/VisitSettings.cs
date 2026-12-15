using UnityEngine;

/// Reglages du visiteur, gardes d'une visite a l'autre (PlayerPrefs).
public static class VisitSettings
{
    public enum Lang { Fr = 0, En = 1 }

    public static event System.Action Changed;

    public static Lang Language { get => (Lang)PlayerPrefs.GetInt("lang", 0); set => Set("lang", (int)value); }
    public static bool English => Language == Lang.En;
    public static bool Seated { get => PlayerPrefs.GetInt("seated", 0) == 1; set => Set("seated", value ? 1 : 0); }
    public static bool Subtitles { get => PlayerPrefs.GetInt("subtitles", 1) == 1; set => Set("subtitles", value ? 1 : 0); }
    public static bool GuideVisible { get => PlayerPrefs.GetInt("guide", 1) == 1; set => Set("guide", value ? 1 : 0); }
    public static float VoiceVolume { get => PlayerPrefs.GetFloat("voiceVol", 1f); set => SetF("voiceVol", value); }
    /// Sur Quest : la visite commence dans ta piece (passthrough), un portail s'ouvre vers 1450.
    public static bool MixedRealityPortal { get => PlayerPrefs.GetInt("portal", 1) == 1; set => Set("portal", value ? 1 : 0); }
    /// Vignette anti-nausee pendant les deplacements : 0 = non, 1 = legere, 2 = normale.
    public static int ComfortVignette { get => PlayerPrefs.GetInt("vignette", 2); set => Set("vignette", ((value % 3) + 3) % 3); }
    /// Le menu s'ouvre tout seul quand on retire le casque ou qu'un menu du Quest passe devant (par defaut : non).
    public static bool AutoPause { get => PlayerPrefs.GetInt("autopause", 0) == 1; set => Set("autopause", value ? 1 : 0); }
    /// Panneau d'aide affiche quelques secondes au debut de la visite.
    public static bool StartHelp { get => PlayerPrefs.GetInt("starthelp", 1) == 1; set => Set("starthelp", value ? 1 : 0); }
    public static float AmbientVolume { get => PlayerPrefs.GetFloat("ambientVol", 0.8f); set => SetF("ambientVol", value); }

    /// Visite en pause (menu ouvert).
    public static bool Paused { get; set; }

    /// Choisit le texte selon la langue.
    public static string T(string fr, string en) => English ? en : fr;

    static void Set(string key, int v) { PlayerPrefs.SetInt(key, v); PlayerPrefs.Save(); Changed?.Invoke(); }
    static void SetF(string key, float v) { PlayerPrefs.SetFloat(key, Mathf.Clamp01(v)); PlayerPrefs.Save(); Changed?.Invoke(); }
}
