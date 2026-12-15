using UnityEngine;

/// Corde de la cloche de la chapelle : on la tire, elle descend puis remonte, et les cloches sonnent.
public class BellRope : MonoBehaviour
{
    public AudioSource bell;
    public Transform rope;
    float pulled = -10f;
    Vector3 rest;

    void Awake() { if (rope != null) rest = rope.localPosition; }

    public void Pull()
    {
        pulled = Time.time;
        if (bell != null && !bell.isPlaying) bell.Play();
    }

    public bool Ringing => bell != null && bell.isPlaying;

    void Update()
    {
        if (rope == null) return;
        float k = (Time.time - pulled) / 1.2f;
        float drop = k >= 0 && k <= 1 ? Mathf.Sin(k * Mathf.PI) * 0.3f : 0;
        rope.localPosition = rest + Vector3.down * drop;
    }
}
