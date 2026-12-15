using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// Tableau cliquable : viser + gachette ouvre ou ferme sa bulle d'informations.
[RequireComponent(typeof(XRSimpleInteractable))]
public class PaintingInfo : MonoBehaviour, IDwellTarget
{
    public InfoBubble bubble;
    /// Petit point dore sous le tableau, qui pulse quand on le vise.
    public Transform marker;

    XRSimpleInteractable interactable;
    Vector3 markerScale;
    bool hovered;

    void Awake()
    {
        interactable = GetComponent<XRSimpleInteractable>();
        if (marker != null) markerScale = marker.localScale;
    }

    void OnEnable()
    {
        interactable.hoverEntered.AddListener(OnHover);
        interactable.hoverExited.AddListener(OnHoverExit);
        interactable.selectEntered.AddListener(OnSelect);
        interactable.activated.AddListener(OnActivate);
    }

    void OnDisable()
    {
        interactable.hoverEntered.RemoveListener(OnHover);
        interactable.hoverExited.RemoveListener(OnHoverExit);
        interactable.selectEntered.RemoveListener(OnSelect);
        interactable.activated.RemoveListener(OnActivate);
    }

    void OnHover(HoverEnterEventArgs a)
    {
        hovered = true;
        if (a.interactorObject is XRBaseInputInteractor i) i.SendHapticImpulse(0.15f, 0.03f);
    }

    void OnHoverExit(HoverExitEventArgs a) => hovered = interactable.isHovered;
    void OnSelect(SelectEnterEventArgs a) => Click();
    void OnActivate(ActivateEventArgs a) => Click();

    /// Viser longtemps ouvre la bulle (sans jamais la refermer).
    public void Dwell() { if (bubble != null && !bubble.Visible && !VisitSettings.Paused) bubble.Show(); }

    /// Ouvre ou ferme la bulle (public pour les tests).
    public void Click()
    {
        if (bubble != null && !VisitSettings.Paused) bubble.Toggle();
    }

    void Update()
    {
        if (marker == null) return;
        bool open = bubble != null && bubble.Visible;
        float size = hovered ? 1.6f : open ? 0.6f : 1f;
        marker.localScale = markerScale * size * (1f + Mathf.Sin(Time.unscaledTime * (hovered ? 7f : 2.5f)) * 0.18f);
    }
}
