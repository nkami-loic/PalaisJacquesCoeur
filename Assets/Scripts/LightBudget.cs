using System.Collections.Generic;
using UnityEngine;

/// Sur casque autonome (Quest), seules les flammes proches du visiteur eclairent la scene ;
/// les autres s'eteignent en douceur (leurs particules et halos restent visibles). Sur PC, tout reste allume.
public class LightBudget : MonoBehaviour
{
    public Transform head;
    [SerializeField] int mobileBudget = 4; // la lumiere de base est precalculee : 4 flammes vivantes suffisent
    [SerializeField] int desktopBudget = 64;
    [SerializeField] float fadeSpeed = 2.5f;
    [SerializeField] float refresh = 0.4f;

    readonly List<(Light light, float target, float baseIntensity, TorchFlicker flicker)> lamps = new();
    readonly HashSet<Light> active = new();
    float nextRefresh;
    int budget;

    void Start()
    {
        budget = Application.isMobilePlatform ? mobileBudget : desktopBudget;
        foreach (var f in FindObjectsByType<TorchFlicker>(FindObjectsSortMode.None))
        {
            var l = f.GetComponent<Light>();
            lamps.Add((l, 1, l.intensity, f));
        }
    }

    void Update()
    {
        if (head == null || lamps.Count <= budget) return;
        if (Time.time >= nextRefresh)
        {
            nextRefresh = Time.time + refresh;
            lamps.Sort((a, b) =>
                (a.light.transform.position - head.position).sqrMagnitude
                    .CompareTo((b.light.transform.position - head.position).sqrMagnitude));
            active.Clear();
            for (int i = 0; i < budget && i < lamps.Count; i++) active.Add(lamps[i].light);
        }
        foreach (var (light, _, _, flicker) in lamps)
        {
            bool on = active.Contains(light);
            float w = Mathf.MoveTowards(flicker.Weight, on ? 1 : 0, Time.deltaTime * fadeSpeed);
            flicker.Weight = w;
            light.enabled = w > 0.01f;
        }
    }
}
