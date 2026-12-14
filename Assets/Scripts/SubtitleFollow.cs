using UnityEngine;

/// Sous-titres qui suivent le regard en douceur (pas colles a la tete) :
/// ils restent en place tant que le regard bouge peu, puis glissent pour revenir devant le visiteur.
public class SubtitleFollow : MonoBehaviour
{
    public Transform head;
    public GameObject panel;
    [SerializeField] float distance = 1.3f;
    [SerializeField] float drop = 0.3f;
    [SerializeField] float triggerAngle = 20f;
    [SerializeField] float speed = 3.5f;
    [SerializeField] float maxPitch = 30f;

    Vector3 dir;
    bool following, wasShown;

    void LateUpdate()
    {
        if (head == null) return;
        bool shown = panel == null || panel.activeInHierarchy;
        var gaze = ClampPitch(head.forward);
        if (shown && !wasShown) dir = gaze; // nouvelle phrase : on la pose directement devant les yeux
        wasShown = shown;
        if (!shown) return;

        float angle = Vector3.Angle(dir, gaze);
        if (angle > triggerAngle) following = true;
        if (following)
        {
            dir = Vector3.Slerp(dir, gaze, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime)).normalized;
            if (angle < 2f) following = false;
        }

        var look = Quaternion.LookRotation(dir, Vector3.up);
        transform.position = head.position + look * new Vector3(0, -drop, distance);
        transform.rotation = Quaternion.LookRotation(transform.position - head.position, Vector3.up);
    }

    /// Limite l'inclinaison : en levant les yeux vers la voute, le texte ne la cache pas.
    Vector3 ClampPitch(Vector3 f)
    {
        var flat = new Vector3(f.x, 0, f.z);
        if (flat.sqrMagnitude < 1e-4f) flat = new Vector3(dir.x, 0, dir.z);
        if (flat.sqrMagnitude < 1e-4f) flat = Vector3.forward;
        float pitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(f.y, -1f, 1f)) * Mathf.Rad2Deg, -maxPitch, maxPitch);
        return Quaternion.AngleAxis(-pitch, Vector3.Cross(Vector3.up, flat.normalized)) * flat.normalized;
    }
}
