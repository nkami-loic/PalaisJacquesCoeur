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
    /// Bulle autour de laquelle l'anneau de chargement se dessine (facultatif).
    public Transform marker;
    public Material ringMaterial;
    [SerializeField] float ringRadius = 0.075f;

    LineRenderer ring;
    const int Segments = 40;

    XRBaseInteractable interactable;
    IXRHoverInteractor hoverer;
    float since = -1f;
    int ticks;
    bool fired;

    void Awake()
    {
        interactable = GetComponent<XRBaseInteractable>();
        if (marker == null || ringMaterial == null) return;
        var go = new GameObject("AnneauVisee");
        go.transform.SetParent(transform, false);
        ring = go.AddComponent<LineRenderer>();
        ring.sharedMaterial = ringMaterial;
        ring.useWorldSpace = true;
        ring.widthMultiplier = 0.012f;
        ring.numCapVertices = 2;
        ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ring.receiveShadows = false;
        ring.positionCount = 0;
    }

    /// Arc dore qui se remplit autour de la bulle, tourne vers le visiteur.
    void DrawRing(float p)
    {
        if (ring == null) return;
        if (p <= 0f || Camera.main == null) { ring.positionCount = 0; return; }
        var c = marker.position;
        var toCam = (Camera.main.transform.position - c).normalized;
        var up = Vector3.ProjectOnPlane(Vector3.up, toCam).normalized;
        if (up.sqrMagnitude < 1e-4f) up = Vector3.forward;
        var right = Vector3.Cross(up, toCam);
        int n = Mathf.Max(2, Mathf.CeilToInt(Segments * p) + 1);
        ring.positionCount = n;
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.PI * 2f * p * i / (n - 1);
            ring.SetPosition(i, c + toCam * 0.01f + (up * Mathf.Cos(a) + right * Mathf.Sin(a)) * ringRadius);
        }
    }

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
        DrawRing(Progress);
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
