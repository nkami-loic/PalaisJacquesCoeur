using UnityEngine;

/// Corde de la cloche de la chapelle : on la tire, la cloche bascule sur sa potence et sonne,
/// puis se balance de moins en moins ; la corde suit le bout du levier.
public class BellRope : MonoBehaviour
{
    public AudioSource bell;
    public Transform rope;
    public Transform swing;
    [SerializeField] float amplitude = 35f;
    [SerializeField] float lever = 0.3f;
    float pulled = -10f;
    Vector3 ropeRest;
    Quaternion swingRest;

    void Awake()
    {
        if (rope != null) ropeRest = rope.localPosition;
        if (swing != null) swingRest = swing.localRotation;
    }

    public void Pull()
    {
        pulled = Time.time;
        if (bell != null) { bell.Stop(); bell.Play(); }
    }

    public bool Ringing => bell != null && bell.isPlaying;

    /// Angle actuel de la cloche (degres), pour les tests.
    public float Angle { get; private set; }

    void Update()
    {
        float t = Time.time - pulled;
        Angle = t >= 0 && t < 5f ? amplitude * Mathf.Sin(t * Mathf.PI * 2f / 1.4f) * Mathf.Exp(-t / 1.6f) : 0f;
        if (swing != null) swing.localRotation = swingRest * Quaternion.Euler(Angle, 0, 0);
        if (rope != null) rope.localPosition = ropeRest + Vector3.down * Mathf.Sin(Angle * Mathf.Deg2Rad) * lever;
    }
}
