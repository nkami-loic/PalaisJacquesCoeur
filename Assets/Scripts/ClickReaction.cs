using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// Petite interaction generique : viser (vibration legere) puis gachette ou pincement -> une reaction.
/// Sert aux invites (trinquer) et a la corde de la cloche.
[RequireComponent(typeof(XRSimpleInteractable))]
public class ClickReaction : MonoBehaviour, IDwellTarget
{
    public UnityEvent onClick = new();
    [SerializeField] float cooldown = 1.5f;

    XRSimpleInteractable interactable;
    float last = -10f;

    void Awake() => interactable = GetComponent<XRSimpleInteractable>();

    void OnEnable()
    {
        interactable.hoverEntered.AddListener(OnHover);
        interactable.selectEntered.AddListener(OnSelect);
        interactable.activated.AddListener(OnActivate);
    }

    void OnDisable()
    {
        interactable.hoverEntered.RemoveListener(OnHover);
        interactable.selectEntered.RemoveListener(OnSelect);
        interactable.activated.RemoveListener(OnActivate);
    }

    void OnHover(HoverEnterEventArgs a)
    {
        if (a.interactorObject is XRBaseInputInteractor i) i.SendHapticImpulse(0.12f, 0.03f);
    }

    void OnSelect(SelectEnterEventArgs a) { if (Click() && a.interactorObject is XRBaseInputInteractor i) i.SendHapticImpulse(0.4f, 0.08f); }
    void OnActivate(ActivateEventArgs a) => Click();

    public void Dwell() => Click();

    /// Declenche la reaction (public pour les tests).
    public bool Click()
    {
        if (VisitSettings.Paused || Time.time - last < cooldown) return false;
        last = Time.time;
        onClick.Invoke();
        return true;
    }
}
