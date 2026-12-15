using UnityEngine;

/// Fait vaciller la flamme d'un flambeau, d'un cierge ou de la cheminee.
[RequireComponent(typeof(Light))]
public class TorchFlicker : MonoBehaviour
{
    [SerializeField] float amount = 0.25f;
    [SerializeField] float speed = 6f;
    Light lamp;
    float baseIntensity, seed;

    /// 0..1 : permet a LightBudget d'eteindre la lumiere en fondu.
    public float Weight { get; set; } = 1f;

    /// Renfort passager (feu qu'on attise), 1 = normal.
    public float Boost { get; set; } = 1f;

    void Awake()
    {
        lamp = GetComponent<Light>();
        baseIntensity = lamp.intensity;
        seed = Random.value * 100f;
    }

    void Update()
    {
        float n = Mathf.PerlinNoise(seed, Time.time * speed) - 0.5f;
        lamp.intensity = baseIntensity * (1f + n * 2f * amount) * Weight * Boost;
    }
}
