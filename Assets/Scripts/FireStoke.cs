using UnityEngine;

/// On attise le feu de la cheminee : gerbe d'etincelles, flammes plus hautes, lumiere et crepitement qui montent puis retombent.
public class FireStoke : MonoBehaviour
{
    public ParticleSystem flames;
    public ParticleSystem sparks;
    public TorchFlicker light;
    public SoundGroup sound;
    [SerializeField] float duration = 4f;
    float stoked = -100f;
    float baseRate;

    void Start() { if (flames) baseRate = flames.emission.rateOverTimeMultiplier; }

    public bool Stoked => Time.time - stoked < duration;

    public void Stoke()
    {
        stoked = Time.time;
        if (sparks) sparks.Emit(70);
    }

    void Update()
    {
        float k = (Time.time - stoked) / duration;
        // monte vite, redescend doucement
        float b = k < 0 || k > 1 ? 0 : (k < 0.12f ? k / 0.12f : 1f - (k - 0.12f) / 0.88f);
        if (light) light.Boost = 1f + 0.9f * b;
        if (sound) sound.Boost = 1f + 0.8f * b;
        if (flames) { var e = flames.emission; e.rateOverTimeMultiplier = baseRate * (1f + 1.2f * b); }
    }
}
