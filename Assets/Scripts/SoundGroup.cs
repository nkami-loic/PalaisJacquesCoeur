using UnityEngine;

/// Range une source sonore dans un groupe (voix ou ambiance) dont le visiteur regle le volume.
[RequireComponent(typeof(AudioSource))]
public class SoundGroup : MonoBehaviour
{
    public enum Kind { Voice, Ambient }
    public Kind kind = Kind.Ambient;

    /// Volume propre de la source, avant le reglage du visiteur.
    public float BaseVolume { get; set; }

    /// Renfort passager (feu qu'on attise...), 1 = normal.
    public float Boost { get; set; } = 1f;

    /// Baisse des ambiances (musique, feu, vent) pendant que le guide parle : voir AudioDucker.
    public static float AmbientDuck = 1f;
    AudioSource source;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        BaseVolume = source.volume;
    }

    void Update()
    {
        source.volume = BaseVolume * Boost * (kind == Kind.Voice ? VisitSettings.VoiceVolume : VisitSettings.AmbientVolume * AmbientDuck);
    }
}
