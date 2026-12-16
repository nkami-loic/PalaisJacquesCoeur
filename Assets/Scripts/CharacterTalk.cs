using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// Proche de Jacques Coeur avec qui le visiteur peut parler : viser + gachette, il dit sa replique suivante.
/// Il se tourne vers le visiteur et s'anime pendant qu'il parle.
[RequireComponent(typeof(XRSimpleInteractable))]
public class CharacterTalk : MonoBehaviour, IDwellTarget
{
    public VisitGuide guide;
    public VisitGuide.Line[] lines;
    public AudioSource voice;
    public Transform head;
    public Transform body;
    public Transform marker;
    public Transform visitor;
    /// Panneau a lire (meme cadre que les tableaux) : nom, qualite et texte de la replique en cours.
    public InfoBubble bubble;

    XRSimpleInteractable interactable;
    int next;
    bool hovered;
    Quaternion bodyRest, headRest;
    Vector3 markerScale;
    readonly float[] samples = new float[128];
    float talk;

    public int LinesSaid => next;
    public bool Talking => guide != null && guide.Speaking && guide.Speaker == voice;

    void Awake()
    {
        interactable = GetComponent<XRSimpleInteractable>();
        if (body != null) bodyRest = body.localRotation;
        if (head != null) headRest = head.localRotation;
        if (marker != null) markerScale = marker.localScale;
    }

    void OnEnable()
    {
        interactable.hoverEntered.AddListener(OnHover);
        interactable.hoverExited.AddListener(OnHoverExit);
        interactable.selectEntered.AddListener(OnSelect);
        interactable.activated.AddListener(OnActivate);
    }

    void OnDisable()
    {
        interactable.hoverEntered.RemoveListener(OnHover);
        interactable.hoverExited.RemoveListener(OnHoverExit);
        interactable.selectEntered.RemoveListener(OnSelect);
        interactable.activated.RemoveListener(OnActivate);
    }

    void OnHover(HoverEnterEventArgs a)
    {
        hovered = true;
        if (a.interactorObject is XRBaseInputInteractor i) i.SendHapticImpulse(0.15f, 0.03f);
    }

    void OnHoverExit(HoverExitEventArgs a) => hovered = interactable.isHovered;
    void OnSelect(SelectEnterEventArgs a) => Talk();
    void OnActivate(ActivateEventArgs a) => Talk();

    /// Dit la replique suivante (elles tournent en boucle). Faux si quelqu'un parle deja.
    public void Dwell() { if (!Talking) Talk(); }

    public bool Talk()
    {
        if (guide == null || lines == null || lines.Length == 0) return false;
        var line = lines[next % lines.Length];
        if (!guide.SayExtra(line, voice)) return false;
        next++;
        if (bubble != null)
        {
            bubble.bodyFr = line.text;
            bubble.bodyEn = line.textEn;
            bubble.Show();
        }
        return true;
    }

    void Update()
    {
        float t = Time.time;
        bool talking = Talking;
        float level = 0f;
        if (talking && voice.isPlaying)
        {
            voice.GetOutputData(samples, 0);
            foreach (var s in samples) level += s * s;
            level = Mathf.Sqrt(level / samples.Length) * 6f;
        }
        talk = Mathf.Lerp(talk, Mathf.Clamp01(level), Time.deltaTime * 12f);

        // Se tourne vers le visiteur quand on le vise ou qu'il parle.
        if (body != null)
        {
            var target = bodyRest;
            if ((talking || hovered) && visitor != null)
            {
                var d = visitor.position - body.position;
                d.y = 0;
                if (d.sqrMagnitude > 0.01f) target = Quaternion.LookRotation(d);
                target = Quaternion.Inverse(body.parent != null ? body.parent.rotation : Quaternion.identity) * target;
            }
            body.localRotation = Quaternion.Slerp(body.localRotation, target, Time.deltaTime * 2.5f);
        }
        if (head != null)
            head.localRotation = headRest * Quaternion.Euler(-3f + talk * 10f * Mathf.Sin(t * 9f) + Mathf.Sin(t * 0.8f) * 2f, Mathf.Sin(t * 0.5f) * 5f, 0);

        if (marker != null)
        {
            marker.gameObject.SetActive(!talking);
            float size = hovered ? 1.6f : next > 0 ? 0.7f : 1f;
            marker.localScale = markerScale * size * (1f + Mathf.Sin(Time.unscaledTime * (hovered ? 7f : 2.5f)) * 0.18f);
        }
    }
}
