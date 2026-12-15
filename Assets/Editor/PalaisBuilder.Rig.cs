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

        // Corps un peu plus large : on ne frole plus les murs au point de voir a travers.
        var body = rig.GetComponent<CharacterController>();
        body.radius = 0.2f;
        PrefabUtility.RecordPrefabInstancePropertyModifications(body);
    }

    static void Barrier(string name, Vector3 center, Vector3 size)
    {
        var go = new GameObject(name, typeof(BoxCollider));
        go.transform.position = center;
        go.GetComponent<BoxCollider>().size = size;
    }
}
