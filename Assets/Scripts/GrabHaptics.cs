using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// Petite vibration dans la manette quand on saisit un objet, et un choc quand il heurte quelque chose.
[RequireComponent(typeof(XRGrabInteractable))]
public class GrabHaptics : MonoBehaviour
{
    [SerializeField] float grabAmplitude = 0.35f;
    [SerializeField] float grabDuration = 0.06f;
    [SerializeField] float impactThreshold = 0.8f;

    XRGrabInteractable grab;
    XRBaseInputInteractor holder;

    void Awake() => grab = GetComponent<XRGrabInteractable>();

    void OnEnable()
    {
        grab.selectEntered.AddListener(OnGrab);
        grab.selectExited.AddListener(OnRelease);
    }

    void OnDisable()
    {
        grab.selectEntered.RemoveListener(OnGrab);
        grab.selectExited.RemoveListener(OnRelease);
    }

    void OnGrab(SelectEnterEventArgs args)
    {
        holder = args.interactorObject as XRBaseInputInteractor;
        if (holder != null) holder.SendHapticImpulse(grabAmplitude, grabDuration);
    }

    void OnRelease(SelectExitEventArgs args) => holder = null;

    void OnCollisionEnter(Collision c)
    {
        if (holder == null) return;
        float speed = c.relativeVelocity.magnitude;
        if (speed > impactThreshold) holder.SendHapticImpulse(Mathf.Clamp01(speed * 0.25f), 0.04f);
    }
}
