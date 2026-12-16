using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

/// Visiteur VR : rig XRI (prefab lie), manettes, teleportation + marche, rotation par crans.
public static partial class PalaisBuilder
{
    static void Visitor()
    {
        foreach (var path in new[] { "Cour/Sol", "SalleDesFestins/Dallage", "Chapelle/Sol" })
        {
            var parts = path.Split('/');
            var floor = GameObject.Find(parts[0]).transform.Find(parts[1]).gameObject;
            var area = floor.AddComponent<TeleportationArea>();
            area.interactionLayers = InteractionLayerMask.GetMask("Teleport");
        }
        // Seuil entre la salle et la chapelle.
        var sill = new GameObject("SeuilChapelle", typeof(BoxCollider));
        sill.transform.position = new Vector3(6.4f, -0.23f, 20.6f);
        sill.GetComponent<BoxCollider>().size = new Vector3(0.6f, 0.5f, 2.2f);
        // Barrieres invisibles : on ne marche ni ne se teleporte dans l'atre ou a travers la table.
        Barrier("BarriereAtre", new Vector3(-5.3f, 1f, 19.6f), new Vector3(1.4f, 2f, 4.6f));
        Barrier("BarriereTable", new Vector3(1.2f, 0.42f, 19.6f), new Vector3(2.9f, 0.84f, 9.2f)); // table + bancs (sinon on monte sur un banc puis sur la table)

        new GameObject("XR Interaction Manager", typeof(XRInteractionManager));

        string prefabPath = null;
        foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Samples" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (p.EndsWith("/XR Origin (XR Rig).prefab") && prefabPath == null) prefabPath = p;
            // Rig "mains + manettes" (XR Hands) : le Quest passe aux mains quand on pose les manettes.
            if (p.EndsWith("/XR Origin Hands (XR Rig).prefab")) { prefabPath = p; break; }
        }
        if (prefabPath == null) throw new System.Exception("Prefab XR Origin introuvable : importer XRI Starter Assets.");

        var rig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath));
        rig.transform.position = new Vector3(0, 0, -8.5f);

        var cam = rig.GetComponentInChildren<Camera>(true);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Palette.Sky;
        cam.farClipPlane = 250;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        PrefabUtility.RecordPrefabInstancePropertyModifications(cam);
        PrefabUtility.RecordPrefabInstancePropertyModifications(cam.GetUniversalAdditionalCameraData());

        foreach (var c in rig.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (c == null || c.GetType().Name != "ControllerInputActionManager") continue;
            var so = new SerializedObject(c);
            // Gauche : marche. Droite : teleportation et rotation par crans.
            so.FindProperty("m_SmoothMotionEnabled").boolValue = c.name.StartsWith("Left");
            so.FindProperty("m_SmoothTurnEnabled").boolValue = false;
            so.ApplyModifiedProperties();
        }

        ControllerHands(rig);

        // Corps un peu plus large : on ne frole plus les murs au point de voir a travers.
        var body = rig.GetComponent<CharacterController>();
        body.radius = 0.2f;
        // Marche de 30 cm : on franchit la marche de l'autel, pas les bancs ni la margelle du puits.
        body.stepOffset = 0.3f;
        PrefabUtility.RecordPrefabInstancePropertyModifications(body);
        // Le rig "mains" de l'exemple XRI desactive la gravite : sans elle, on reste en l'air
        // apres etre monte sur un objet. On la remet.
        var gravity = rig.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity.GravityProvider>(true);
        if (gravity != null)
        {
            var g = new SerializedObject(gravity);
            g.FindProperty("m_UseGravity").boolValue = true;
            g.ApplyModifiedProperties();
            PrefabUtility.RecordPrefabInstancePropertyModifications(gravity);
        }
        // Le joystick fait avancer dans la direction ou pointe la manette, pas dans celle du regard :
        // on peut regarder un tableau en marchant le long du mur.
        foreach (var mover in rig.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mover.GetType().Name != "DynamicMoveProvider") continue;
            var so = new SerializedObject(mover);
            so.FindProperty("m_LeftHandMovementDirection").enumValueIndex = 1;  // HandRelative
            so.FindProperty("m_RightHandMovementDirection").enumValueIndex = 1;
            so.ApplyModifiedProperties();
            PrefabUtility.RecordPrefabInstancePropertyModifications(mover);
        }
    }

    static void Barrier(string name, Vector3 center, Vector3 size)
    {
        var go = new GameObject(name, typeof(BoxCollider));
        go.transform.position = center;
        go.GetComponent<BoxCollider>().size = size;
    }

    /// Reglage de la main sur la manette (position du modele de main dans le repere de la manette).
    public static Vector3 HandOffset = new Vector3(-0.025f, -0.035f, -0.05f), HandEuler = new Vector3(0, 0, 90);

    /// Mains virtuelles (modele XR Hands) qui tiennent les manettes ; le modele de manette est masque.
    static void ControllerHands(GameObject rig)
    {
        foreach (var side in new[] { "Left", "Right" })
        {
            var controller = FindDeep(rig.transform, side + " Controller");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Samples/XR Hands/1.7.3/HandVisualizer/Models/{side}Hand.fbx");
            if (controller == null || model == null) continue;
            var visual = FindDeep(controller, side + " Controller Visual");
            if (visual != null)
                foreach (var r in visual.GetComponentsInChildren<Renderer>(true)) { r.enabled = false; PrefabUtility.RecordPrefabInstancePropertyModifications(r); }

            var hand = (GameObject)Object.Instantiate(model, controller);
            hand.name = "MainManette";
            float m = side == "Left" ? 1f : -1f;
            hand.transform.localPosition = new Vector3(HandOffset.x * m, HandOffset.y, HandOffset.z);
            hand.transform.localRotation = Quaternion.Euler(HandEuler.x, HandEuler.y * m, HandEuler.z * m);
            if (skin == null) skin = Lit("Peau", Palette.Hex("#C9926F"), null, null, 0.3f);
            foreach (var r in hand.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.sharedMaterial = skin; }
            var ch = hand.AddComponent<ControllerHand>();
            ch.node = side == "Left" ? UnityEngine.XR.XRNode.LeftHand : UnityEngine.XR.XRNode.RightHand;
            ch.root = hand.transform;
            ch.palm = FindDeep(hand.transform, (side == "Left" ? "L_" : "R_") + "Palm");
            string p = side == "Left" ? "L_" : "R_";
            Transform[] Chain(params string[] names) => System.Array.ConvertAll(names, n => FindDeep(hand.transform, p + n));
            ch.index = Chain("IndexProximal", "IndexIntermediate", "IndexDistal");
            ch.middle = Chain("MiddleProximal", "MiddleIntermediate", "MiddleDistal");
            ch.ring = Chain("RingProximal", "RingIntermediate", "RingDistal");
            ch.little = Chain("LittleProximal", "LittleIntermediate", "LittleDistal");
            ch.thumb = Chain("ThumbProximal", "ThumbDistal");
        }
    }

    static Material skin;

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t) { var f = FindDeep(c, name); if (f != null) return f; }
        return null;
    }
}
