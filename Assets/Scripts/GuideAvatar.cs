using UnityEngine;

/// Le guide en 3D : il apparait la ou il parle, se tourne vers le visiteur,
/// hoche la tete au rythme de sa voix et montre du bras ce dont il parle.
public class GuideAvatar : MonoBehaviour
{
    [System.Serializable]
    public class Stop
    {
        public Vector3 position;
        public Vector3 pointAt;
        public bool point;
    }

    public VisitGuide guide;
    public Transform visitor;
    public Transform head;
    public Transform pointingArm;
    public Transform restingArm;
    public AudioSource voice;
    public Stop[] stops;
    [SerializeField] float turnSpeed = 4f;
    [SerializeField] float vanishTime = 0.35f;

    Renderer[] renderers;
    Quaternion headRest, pointRest, restRest;
    readonly float[] samples = new float[256];
    int shownLine = -1;
    float vanish = 1f;
    Vector3 targetPos;
    bool moving;
    float talk;

    void Start()
    {
        renderers = GetComponentsInChildren<Renderer>();
        headRest = head.localRotation;
        pointRest = pointingArm.localRotation;
        restRest = restingArm.localRotation;
        if (stops.Length > 0) transform.position = stops[0].position;
        targetPos = transform.position;
    }

    void Update()
    {
        bool visible = VisitSettings.GuideVisible;
        foreach (var r in renderers) r.enabled = visible;

        int line = guide.CurrentLine;
        if (line != shownLine && line >= 0 && line < stops.Length)
        {
            shownLine = line;
            if ((stops[line].position - transform.position).sqrMagnitude > 0.25f)
            {
                targetPos = stops[line].position;
                moving = true;
            }
        }

        // Disparait puis reapparait au nouvel endroit, sans glisser devant le visiteur.
        if (moving)
        {
            vanish = Mathf.MoveTowards(vanish, 0, Time.deltaTime / vanishTime);
            if (vanish <= 0) { transform.position = targetPos; moving = false; }
        }
        else vanish = Mathf.MoveTowards(vanish, 1, Time.deltaTime / vanishTime);
        float s = Mathf.SmoothStep(0, 1, vanish);
        transform.localScale = new Vector3(s, Mathf.Lerp(0.2f, 1, s), s);

        // Se tourne vers le visiteur.
        var to = visitor.position - transform.position;
        to.y = 0;
        if (to.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * turnSpeed);

        // Parole : la tete suit l'intensite de la voix.
        float level = 0;
        if (guide.Speaking && voice != null && voice.isPlaying)
        {
            voice.GetOutputData(samples, 0);
            for (int i = 0; i < samples.Length; i++) level += samples[i] * samples[i];
            level = Mathf.Sqrt(level / samples.Length);
        }
        talk = Mathf.Lerp(talk, Mathf.Clamp01(level * 9f), Time.deltaTime * 12f);
        float t = Time.time;
        head.localRotation = headRest * Quaternion.Euler(-4f + talk * 9f * Mathf.Sin(t * 9f), Mathf.Sin(t * 0.7f) * 6f, 0);

        // Montre du bras ce dont il parle, pendant qu'il parle.
        bool pointing = guide.Speaking && shownLine >= 0 && shownLine < stops.Length && stops[shownLine].point;
        Quaternion armTarget = pointRest;
        if (pointing)
        {
            var dir = stops[shownLine].pointAt - pointingArm.position;
            armTarget = Quaternion.Inverse(pointingArm.parent.rotation) * Quaternion.FromToRotation(Vector3.down, dir.normalized);
        }
        else if (guide.Speaking)
            armTarget = pointRest * Quaternion.Euler(-35f - talk * 15f, 0, -10f);
        pointingArm.localRotation = Quaternion.Slerp(pointingArm.localRotation, armTarget, Time.deltaTime * 3f);
        restingArm.localRotation = restRest * Quaternion.Euler(Mathf.Sin(t * 1.1f) * 3f, 0, 0);

        // Respiration.
        if (!moving) transform.position = targetPos + Vector3.up * Mathf.Sin(t * 1.6f) * 0.006f;
    }
}
