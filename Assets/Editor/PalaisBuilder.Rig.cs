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

        new GameObject("XR Interaction Manager", typeof(XRInteractionManager));

        string prefabPath = null;
        foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Samples" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (p.EndsWith("/XR Origin (XR Rig).prefab")) prefabPath = p;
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
    }
}
