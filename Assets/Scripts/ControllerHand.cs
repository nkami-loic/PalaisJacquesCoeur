using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

/// Main virtuelle affichee quand on tient une manette. Sans appui, la main est ouverte (doigts a peine
/// flechis, comme une main detendue). La gachette replie l'index, le bouton de prise replie le majeur,
/// l'annulaire et l'auriculaire, et le pouce se pose quand il touche les boutons ou le joystick.
/// Quand on pose les manettes, le Quest passe aux mains suivies et cette main disparait avec la manette.
public class ControllerHand : MonoBehaviour
{
    public XRNode node = XRNode.LeftHand;
    public Transform root;
    /// Articulation de la paume (convention OpenXR : son axe Y sort du dos de la main).
    public Transform palm;
    /// Sens de la paume : -1 si le modele a l'axe Y vers la paume plutot que vers le dos.
    public float palmSign = 1f;
    public Transform[] index, middle, ring, little, thumb;
    /// Flexion au repos : presque ouverte, mais pas raide.
    [Range(0, 1)] public float restGrip = 0.06f, restTrigger = 0.04f, restThumb = 0.05f;

    struct Joint { public Transform t; public Quaternion rest; public Vector3 axis; public float max; }
    readonly List<Joint> fingers = new(), indexJ = new(), thumbJ = new();
    float grip, trigger, thumbAmount;

    void Awake()
    {
        Add(fingers, middle, 1f); Add(fingers, ring, 1f); Add(fingers, little, 1f);
        Add(indexJ, index, 1f);
        Add(thumbJ, thumb, 0.6f, true);
    }

    /// Chaque phalange plie autour de l'axe perpendiculaire a sa longueur et a la normale de la paume,
    /// dans le sens qui rapproche le doigt de la paume (avant : elle tournait sur elle-meme, rien ne se voyait).
    void Add(List<Joint> list, Transform[] chain, float scale, bool isThumb = false)
    {
        if (chain == null) return;
        float[] max = { 70f, 95f, 70f };
        var toPalm = palm != null ? -palm.up * palmSign : -root.up;
        for (int i = 0; i < chain.Length; i++)
        {
            var t = chain[i];
            if (t == null) continue;
            Vector3 along = i + 1 < chain.Length && chain[i + 1] != null ? chain[i + 1].position - t.position
                          : i > 0 && chain[i - 1] != null ? t.position - chain[i - 1].position : t.forward;
            along.Normalize();
            var target = toPalm;
            // Le pouce se replie en travers de la paume, vers l'index.
            if (isThumb && index != null && index.Length > 0 && index[0] != null)
                target = (toPalm * 0.6f + (index[0].position - t.position).normalized * 0.8f).normalized;
            var axis = Vector3.Cross(along, target);
            if (axis.sqrMagnitude < 1e-6f) axis = root.right;
            axis.Normalize();
            if (Vector3.Dot(Quaternion.AngleAxis(10f, axis) * along, target) < Vector3.Dot(along, target)) axis = -axis;
            list.Add(new Joint { t = t, rest = t.localRotation, axis = t.InverseTransformDirection(axis), max = max[Mathf.Min(i, 2)] * scale });
        }
    }

    /// Fermeture actuelle (0 = main ouverte, 1 = poing), pour les tests.
    public float Grip => grip;
    public float Trigger => trigger;

    void Update()
    {
        float g = restGrip, tr = restTrigger, th = restThumb;
        var device = InputDevices.GetDeviceAtXRNode(node);
        if (device.isValid)
        {
            if (device.TryGetFeatureValue(CommonUsages.grip, out float gv)) g = Mathf.Lerp(restGrip, 1f, gv);
            if (device.TryGetFeatureValue(CommonUsages.trigger, out float tv)) tr = Mathf.Lerp(restTrigger, 1f, tv);
            bool touch = (device.TryGetFeatureValue(CommonUsages.primaryTouch, out bool a) && a)
                      || (device.TryGetFeatureValue(CommonUsages.secondaryTouch, out bool b) && b)
                      || (device.TryGetFeatureValue(CommonUsages.primary2DAxisTouch, out bool s) && s)
                      || (device.TryGetFeatureValue(CommonUsages.primaryButton, out bool pa) && pa)
                      || (device.TryGetFeatureValue(CommonUsages.secondaryButton, out bool pb) && pb);
            // Le pouce se pose sur les boutons quand il les touche, et accompagne le poing.
            th = Mathf.Max(touch ? 0.55f : restThumb, g * 0.7f);
        }
        float k = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
        grip = Mathf.Lerp(grip, g, k);
        trigger = Mathf.Lerp(trigger, tr, k);
        thumbAmount = Mathf.Lerp(thumbAmount, th, k);
        Pose(fingers, grip);
        Pose(indexJ, trigger);
        Pose(thumbJ, thumbAmount);
    }

    /// Pose figee (apercus dans l'editeur).
    public void PreviewPose(float g, float t)
    {
        if (fingers.Count == 0) Awake();
        Pose(fingers, g); Pose(indexJ, t); Pose(thumbJ, g * 0.7f);
    }

    static void Pose(List<Joint> joints, float amount)
    {
        foreach (var j in joints) j.t.localRotation = j.rest * Quaternion.AngleAxis(j.max * amount, j.axis);
    }
}
