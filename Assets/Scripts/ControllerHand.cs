using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

/// Main virtuelle affichee quand on tient une manette : les doigts se referment autour de la poignee
/// (bouton de prise) et l'index suit la gachette. Quand on pose les manettes, le Quest passe aux mains suivies
/// et cette main disparait avec la manette.
public class ControllerHand : MonoBehaviour
{
    public XRNode node = XRNode.LeftHand;
    public Transform root;
    public Transform[] index, middle, ring, little, thumb;
    [Range(0, 1)] public float restGrip = 0.55f, restTrigger = 0.2f;

    struct Joint { public Transform t; public Quaternion rest; public Vector3 axis; public float max; }
    readonly List<Joint> fingers = new(), indexJ = new(), thumbJ = new();
    float grip, trigger;

    void Awake()
    {
        Add(fingers, middle, 1f); Add(fingers, ring, 1f); Add(fingers, little, 1f);
        Add(indexJ, index, 1f);
        Add(thumbJ, thumb, 0.45f);
    }

    void Add(List<Joint> list, Transform[] chain, float scale)
    {
        if (chain == null) return;
        float[] max = { 70f, 95f, 70f };
        for (int i = 0; i < chain.Length; i++)
        {
            var t = chain[i];
            if (t == null) continue;
            list.Add(new Joint { t = t, rest = t.localRotation, axis = t.InverseTransformDirection(root.right), max = max[Mathf.Min(i, 2)] * scale });
        }
    }

    /// Fermeture actuelle (0 = main ouverte, 1 = poing), pour les tests.
    public float Grip => grip;
    public float Trigger => trigger;

    void Update()
    {
        float g = restGrip, tr = restTrigger;
        var device = InputDevices.GetDeviceAtXRNode(node);
        if (device.isValid)
        {
            if (device.TryGetFeatureValue(CommonUsages.grip, out float gv)) g = Mathf.Lerp(restGrip, 1f, gv);
            if (device.TryGetFeatureValue(CommonUsages.trigger, out float tv)) tr = Mathf.Lerp(restTrigger, 1f, tv);
        }
        float k = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
        grip = Mathf.Lerp(grip, g, k);
        trigger = Mathf.Lerp(trigger, tr, k);
        Pose(fingers, grip);
        Pose(indexJ, trigger);
        Pose(thumbJ, Mathf.Max(grip, trigger) * 0.8f);
    }

    /// Pose figee (apercus dans l'editeur).
    public void PreviewPose(float g, float t)
    {
        if (fingers.Count == 0) Awake();
        Pose(fingers, g); Pose(indexJ, t); Pose(thumbJ, Mathf.Max(g, t) * 0.8f);
    }

    static void Pose(List<Joint> joints, float amount)
    {
        foreach (var j in joints) j.t.localRotation = j.rest * Quaternion.AngleAxis(j.max * amount, j.axis);
    }
}
