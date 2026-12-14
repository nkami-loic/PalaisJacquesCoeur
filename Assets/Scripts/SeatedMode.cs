using Unity.XR.CoreUtils;
using UnityEngine;

/// Mode assis : remonte le point de vue pour voir le palais a hauteur d'une personne debout.
[RequireComponent(typeof(XROrigin))]
public class SeatedMode : MonoBehaviour
{
    [SerializeField] float seatedLift = 0.5f;
    XROrigin origin;

    void Awake() => origin = GetComponent<XROrigin>();

    void LateUpdate()
    {
        var offset = origin.CameraFloorOffsetObject;
        if (offset == null) return;
        float baseHeight = origin.CurrentTrackingOriginMode == UnityEngine.XR.TrackingOriginModeFlags.Floor ? 0f : origin.CameraYOffset;
        var p = offset.transform.localPosition;
        p.y = baseHeight + (VisitSettings.Seated ? seatedLift : 0f);
        offset.transform.localPosition = p;
    }
}
