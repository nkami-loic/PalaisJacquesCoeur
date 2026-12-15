using UnityEngine;

/// Invite du banquet : il tourne la tete vers ses voisins, rit, et leve parfois son gobelet.
public class GuestIdle : MonoBehaviour
{
    public Transform head;
    public Transform arm;
    [SerializeField] float phase;
    /// Axes locaux (os d'un squelette importe) ; zero = figurine simple (axes X/Y par defaut).
    [SerializeField] Vector3 armAxis, headAxis, nodAxis;

    Quaternion headRest, armRest;
    Vector3 bodyPos;
    float nextToast, toastStart = -10f;

    void Start()
    {
        headRest = head.localRotation;
        armRest = arm.localRotation;
        bodyPos = transform.localPosition;
        if (phase == 0) phase = Random.value * 100f;
        nextToast = Time.time + Random.Range(3f, 12f);
    }

    /// Le visiteur trinque avec lui : il leve son gobelet tout de suite.
    public void ToastNow()
    {
        if (Time.time - toastStart < 2.6f) return;
        toastStart = Time.time;
        nextToast = Time.time + Random.Range(8f, 18f);
    }

    public bool Toasting => Time.time - toastStart < 2.6f;

    void Update()
    {
        float t = Time.time + phase;
        // Conversation : la tete se tourne lentement d'un voisin a l'autre, avec de petits hochements.
        float yaw = Mathf.PerlinNoise(phase, t * 0.15f) * 80f - 40f;
        float nod = Mathf.Sin(t * 5.3f) * 3f * Mathf.PerlinNoise(t * 0.4f, phase);
        head.localRotation = headAxis == Vector3.zero ? headRest * Quaternion.Euler(nod, yaw, 0)
            : headRest * Quaternion.AngleAxis(yaw * 0.6f, headAxis) * Quaternion.AngleAxis(nod, nodAxis);

        // Rire de temps en temps : le buste sautille.
        float laugh = Mathf.Max(0, Mathf.PerlinNoise(t * 0.25f, phase + 7f) - 0.62f) * 2.6f;
        transform.localPosition = bodyPos + Vector3.up * Mathf.Abs(Mathf.Sin(t * 14f)) * 0.012f * laugh;

        // Leve son gobelet (porte un toast), puis le repose.
        if (Time.time >= nextToast) { toastStart = Time.time; nextToast = Time.time + Random.Range(8f, 18f); }
        float k = (Time.time - toastStart) / 2.6f;
        float lift = k >= 0 && k <= 1 ? Mathf.Sin(k * Mathf.PI) : 0;
        arm.localRotation = armAxis == Vector3.zero ? armRest * Quaternion.Euler(-lift * 75f, 0, 0)
            : armRest * Quaternion.AngleAxis(-lift * 60f, armAxis);
    }
}
