using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// Detail du palais que le visiteur peut viser (rayon de la manette) : un point dore pulse ;
/// a la gachette (ou en saisissant), Jacques Coeur en parle.
[RequireComponent(typeof(XRSimpleInteractable))]
public class PointOfInterest : MonoBehaviour, IDwellTarget
{
    public VisitGuide guide;
    public VisitGuide.Line line;
    public Transform marker;
    /// Panneau a lire (meme cadre que les tableaux) qui reprend ce que dit Jacques Coeur.
    public InfoBubble bubble;

    XRSimpleInteractable interactable;
    Vector3 markerScale;
    bool hovered, told;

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
    void OnSelect(SelectEnterEventArgs a) => Tell();
    void OnActivate(ActivateEventArgs a) => Tell();

    public void Dwell() => Tell();

    /// Fait parler le guide (public pour les tests).
    public bool Tell()
    {
        if (guide == null || !guide.SayExtra(line)) return false;
        told = true;
        if (bubble != null) bubble.Show();
        return true;
    }

    void Update()
    {
        if (marker == null) return;
        // Pulsation : plus vive quand on le vise, plus discrete une fois l'histoire entendue.
        float baseSize = hovered ? 1.6f : told ? 0.7f : 1f;
        float pulse = 1f + Mathf.Sin(Time.unscaledTime * (hovered ? 7f : 2.5f)) * 0.18f;
        marker.localScale = markerScale * baseSize * pulse;
    }
}
