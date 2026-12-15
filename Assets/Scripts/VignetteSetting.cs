using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;

/// Applique le reglage "Vignette anti-nausee" du menu : non, legere ou normale.
[RequireComponent(typeof(TunnelingVignetteController))]
public class VignetteSetting : MonoBehaviour
{
    TunnelingVignetteController controller;
    Renderer[] renderers;
    float normalAperture;

    void Awake()
    {
        controller = GetComponent<TunnelingVignetteController>();
        renderers = GetComponentsInChildren<Renderer>(true);
        normalAperture = controller.defaultParameters.apertureSize;
    }

    void OnEnable() { VisitSettings.Changed += Apply; Apply(); }
    void OnDisable() => VisitSettings.Changed -= Apply;

    void Apply()
    {
        int level = VisitSettings.ComfortVignette;
        // Plus l'ouverture est grande, moins la vue est retrecie pendant la marche.
        controller.defaultParameters.apertureSize = level == 1 ? Mathf.Lerp(normalAperture, 1f, 0.5f) : normalAperture;
        controller.enabled = level != 0;
        foreach (var r in renderers) r.enabled = level != 0;
    }

    public float Aperture => controller.defaultParameters.apertureSize;
}
