using UnityEngine;

/// Mouvement de vie pour les personnages : balancement au rythme de la musique et leger souffle.
public class Sway : MonoBehaviour
{
    [SerializeField] float angle = 4f;
    [SerializeField] float speed = 1.4f;
    [SerializeField] float bob = 0.015f;
    [SerializeField] Transform strummer;
    [SerializeField] float strumAngle = 18f;
    Vector3 basePos;
    Quaternion baseRot, strumRot;
    float phase;

    void Start()
    {
        basePos = transform.localPosition;
        baseRot = transform.localRotation;
        if (strummer) strumRot = strummer.localRotation;
        phase = transform.position.x * 1.7f;
    }

    float boostUntil = -10f, extra;

    /// Les musiciens jouent avec plus d'entrain pendant quelques secondes.
    public void Boost(float seconds) => boostUntil = Time.time + seconds;

    public bool Boosted => Time.time < boostUntil;

    void Update()
    {
        extra = Mathf.MoveTowards(extra, Boosted ? 1f : 0f, Time.deltaTime * 1.5f);
        phase += Time.deltaTime * speed * extra * 0.8f;
        float t = Time.time * speed + phase;
        transform.localRotation = baseRot * Quaternion.Euler(0, Mathf.Sin(t * 0.5f) * angle * (1 + extra), Mathf.Sin(t) * angle * 0.6f * (1 + extra));
        transform.localPosition = basePos + Vector3.up * Mathf.Sin(t * 2f) * bob;
        if (strummer)
            strummer.localRotation = strumRot * Quaternion.Euler(Mathf.Abs(Mathf.Sin(t * 3.4f)) * strumAngle * (1 + extra * 0.6f), 0, 0);
    }
}
