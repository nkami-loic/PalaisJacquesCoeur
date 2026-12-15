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
    public Transform mouth;
    /// Modele 3D sans squelette (s'il est fourni) : il s'anime d'un seul bloc.
    public Transform body;
    public Transform[] eyes;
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
    Vector3 mouthRest, eyeRest, bodyPos;
    Quaternion bodyRest;
    float nextBlink, blinkStart = -1f;

    void Start()
    {
        renderers = GetComponentsInChildren<Renderer>();
        headRest = head.localRotation;
        pointRest = pointingArm.localRotation;
        restRest = restingArm.localRotation;
        if (mouth != null) mouthRest = mouth.localScale;
        if (body != null) { bodyRest = body.localRotation; bodyPos = body.localPosition; }
        if (eyes != null && eyes.Length > 0) eyeRest = eyes[0].localScale;
        nextBlink = Time.time + 1.5f;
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
        if (guide.GuideSpeaking && voice != null && voice.isPlaying)
        {
            voice.GetOutputData(samples, 0);
            for (int i = 0; i < samples.Length; i++) level += samples[i] * samples[i];
            level = Mathf.Sqrt(level / samples.Length);
        }
        talk = Mathf.Lerp(talk, Mathf.Clamp01(level * 9f), Time.deltaTime * 12f);
        float t = Time.time;
        head.localRotation = headRest * Quaternion.Euler(-4f + talk * 9f * Mathf.Sin(t * 9f), Mathf.Sin(t * 0.7f) * 6f, 0);

        // Montre du bras ce dont il parle, pendant qu'il parle.
        bool pointing = guide.GuideSpeaking && shownLine >= 0 && shownLine < stops.Length && stops[shownLine].point;
        Quaternion armTarget = pointRest;
        if (pointing)
        {
            var dir = stops[shownLine].pointAt - pointingArm.position;
            armTarget = Quaternion.Inverse(pointingArm.parent.rotation) * Quaternion.FromToRotation(Vector3.down, dir.normalized);
        }
        else if (guide.GuideSpeaking)
            armTarget = pointRest * Quaternion.Euler(-35f - talk * 15f, 0, -10f);
        pointingArm.localRotation = Quaternion.Slerp(pointingArm.localRotation, armTarget, Time.deltaTime * 3f);
        // L'autre main accompagne la parole (gestes amples sur les syllabes fortes).
        var restTarget = restRest * Quaternion.Euler(Mathf.Sin(t * 1.1f) * 3f, 0, 0);
        if (guide.GuideSpeaking && !moving)
            restTarget = restRest * Quaternion.Euler(-20f - talk * 30f + Mathf.Sin(t * 2.3f) * 8f, 0, 12f + talk * 10f);
        restingArm.localRotation = Quaternion.Slerp(restingArm.localRotation, restTarget, Time.deltaTime * 4f);

        // Levres : la bouche s'ouvre avec le volume de la voix.
        if (mouth != null)
        {
            var m = mouthRest;
            mouth.localScale = new Vector3(m.x * (1f - talk * 0.25f), m.y * (1f + talk * 5f), m.z);
        }

        // Clignements des yeux, irreguliers.
        if (eyes != null && eyes.Length > 0)
        {
            if (t >= nextBlink) { blinkStart = t; nextBlink = t + Random.Range(2.2f, 5.5f); }
            float b = Mathf.Clamp01((t - blinkStart) / 0.14f);
            float open = b >= 1f ? 1f : Mathf.Abs(b * 2f - 1f);
            foreach (var e in eyes)
                e.localScale = new Vector3(eyeRest.x, eyeRest.y * Mathf.Max(0.1f, open), eyeRest.z);
        }

        // Modele sans squelette : leger balancement en parlant, inclinaison vers ce qu'il montre.
        if (body != null)
        {
            float lean = 0, turn = Mathf.Sin(t * 0.6f) * 2f;
            if (pointing)
            {
                var d = transform.InverseTransformDirection(stops[shownLine].pointAt - transform.position);
                turn += Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg * 0.25f, -18f, 18f);
            }
            if (guide.GuideSpeaking) lean = -1.5f + talk * 2.5f * Mathf.Sin(t * 7f);
            var target = bodyRest * Quaternion.Euler(lean, turn, Mathf.Sin(t * 0.9f) * 0.8f);
            body.localRotation = Quaternion.Slerp(body.localRotation, target, Time.deltaTime * 4f);
            body.localPosition = bodyPos + Vector3.up * Mathf.Sin(t * 1.6f) * 0.004f;
        }

        // Respiration.
        if (!moving) transform.position = targetPos + Vector3.up * Mathf.Sin(t * 1.6f) * 0.006f;
    }
}
