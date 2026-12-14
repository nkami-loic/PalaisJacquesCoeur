using UnityEngine;

/// Final de la visite : le vitrail au navire et la voute s'embrasent, une lumiere doree monte et les cloches sonnent.
public class FinaleGlow : MonoBehaviour
{
    public Renderer[] glowing;
    public Light[] lights;
    public AudioSource bells;
    [SerializeField] float duration = 7f;
    [SerializeField] float glowBoost = 1.45f;
    [SerializeField] float lightBoost = 1.6f;

    static readonly int Emission = Shader.PropertyToID("_EmissionColor");
    MaterialPropertyBlock block;
    Color[] baseEmission;
    float[] baseIntensity;
    float started = -1;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        baseEmission = new Color[glowing.Length];
        for (int i = 0; i < glowing.Length; i++)
            baseEmission[i] = glowing[i].sharedMaterial.GetColor(Emission);
        baseIntensity = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++)
        {
            baseIntensity[i] = lights[i].intensity;
            lights[i].intensity = 0;
        }
    }

    public void Begin()
    {
        if (started >= 0) return;
        started = Time.time;
        if (bells != null) bells.PlayDelayed(1.5f);
    }

    void Update()
    {
        if (started < 0) return;
        float k = Mathf.SmoothStep(0, 1, (Time.time - started) / duration);
        float pulse = 1 + 0.08f * Mathf.Sin(Time.time * 2.1f) * k;
        for (int i = 0; i < glowing.Length; i++)
        {
            glowing[i].GetPropertyBlock(block);
            block.SetColor(Emission, baseEmission[i] * Mathf.Lerp(1, glowBoost, k) * pulse);
            glowing[i].SetPropertyBlock(block);
        }
        for (int i = 0; i < lights.Length; i++)
            lights[i].intensity = baseIntensity[i] * lightBoost * k * pulse;
    }
}
