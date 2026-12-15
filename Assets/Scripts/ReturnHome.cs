using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// Un objet de table perdu (tombe hors d'atteinte, sous le sol, ou laisse par terre) revient doucement a sa place.
public class ReturnHome : MonoBehaviour
{
    [SerializeField] float floorWait = 10f;
    [SerializeField] float maxDistance = 12f;

    Vector3 homePos;
    Quaternion homeRot;
    Rigidbody body;
    XRGrabInteractable grab;
    float onFloorSince = -1f;

    void Awake()
    {
        homePos = transform.position;
        homeRot = transform.rotation;
        body = GetComponent<Rigidbody>();
        grab = GetComponent<XRGrabInteractable>();
    }

    void Update()
    {
        if (grab != null && grab.isSelected) { onFloorSince = -1f; return; }
        var p = transform.position;
        if (p.y < -0.5f || (p - homePos).magnitude > maxDistance) { GoHome(); return; }
        // Pose par terre (bien plus bas que la table) : il revient apres un moment.
        if (p.y < homePos.y - 0.5f)
        {
            if (onFloorSince < 0) onFloorSince = Time.time;
            else if (Time.time - onFloorSince > floorWait) GoHome();
        }
        else onFloorSince = -1f;
    }

    /// Replace l'objet a sa place d'origine (public pour les tests).
    public void GoHome()
    {
        onFloorSince = -1f;
        if (body != null)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = homePos;
            body.rotation = homeRot;
        }
        transform.SetPositionAndRotation(homePos, homeRot);
    }
}
