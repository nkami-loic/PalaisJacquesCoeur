using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// Ce qu'on peut declencher en le visant longtemps, sans appuyer.
public interface IDwellTarget { void Dwell(); }

/// Viser une bulle 3 secondes suffit a l'activer : petites vibrations a 1 s et 2 s, puis la reaction.
/// Il faut quitter la bulle et revenir pour la redeclencher.
[RequireComponent(typeof(XRBaseInteractable))]
public class DwellTrigger : MonoBehaviour
{
    [SerializeField] float seconds = 3f;

    XRBaseInteractable interactable;
    IXRHoverInteractor hoverer;
    float since = -1f;
    int ticks;
    bool fired;

    void Awake() => interactable = GetComponent<XRBaseInteractable>();

    void OnEnable()
    {
        interactable.hoverEntered.AddListener(OnEnter);
        interactable.hoverExited.AddListener(OnExit);
    }

    void OnDisable()
    {
        interactable.hoverEntered.RemoveListener(OnEnter);
        interactable.hoverExited.RemoveListener(OnExit);
        Reset();
    }

    void OnEnter(HoverEnterEventArgs a)
    {
        if (since >= 0f) return;
        hoverer = a.interactorObject;
        since = Time.unscaledTime;
        ticks = 0;
        fired = false;
    }

    void OnExit(HoverExitEventArgs a) { if (!interactable.isHovered) Reset(); }

    void Reset() { since = -1f; hoverer = null; fired = false; ticks = 0; }

    /// Progression de 0 a 1 pendant la visee (0 si on ne vise pas).
    public float Progress => since < 0f || fired ? 0f : Mathf.Clamp01((Time.unscaledTime - since) / seconds);

    void Update()
    {
        if (since < 0f || fired) return;
        if (VisitSettings.Paused) { since = Time.unscaledTime; return; }
        float held = Time.unscaledTime - since;
        if (held >= ticks + 1 && ticks < seconds - 1) { ticks++; Buzz(0.08f, 0.02f); }
        if (held < seconds) return;
        Fire();
    }

    /// Declenche comme si on avait vise assez longtemps (public pour les tests).
    public void Fire()
    {
        fired = true;
        Buzz(0.45f, 0.1f);
        foreach (var target in GetComponents<IDwellTarget>()) target.Dwell();
    }

    void Buzz(float amp, float dur)
    {
        if (hoverer is XRBaseInputInteractor i) i.SendHapticImpulse(amp, dur);
    }
}
