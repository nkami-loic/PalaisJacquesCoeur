using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class FeatureShots
{
    public static string Run()
    {
        var go = new GameObject("ShotCam");
        var cam = go.AddComponent<Camera>();
        cam.CopyFrom(Camera.main);
        cam.fieldOfView = 60;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        void Shot(string name, Vector3 pos, Vector3 look)
        {
            go.transform.position = pos;
            go.transform.LookAt(look);
            var rt = new RenderTexture(1280, 800, 24);
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(1280, 800, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
            File.WriteAllBytes("Docs/Apercus/interactions/" + name + ".png", tex.EncodeToPNG());
            RenderTexture.active = null; cam.targetTexture = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }
        InfoBubble Open(string id)
        {
            foreach (var p in Object.FindObjectsByType<PaintingInfo>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (p.name.EndsWith(id)) { p.bubble.head = go.transform; return p.bubble; }
            return null;
        }
        Shot("fenetre_armoiries", new Vector3(3.6f, 2.0f, 8.4f), new Vector3(3.6f, 2.6f, 11f));
        Shot("chapelle_tympan", new Vector3(9.6f, 1.7f, 21.5f), new Vector3(9.6f, 4.0f, 26.8f));
        go.transform.position = new Vector3(-3.4f, 1.7f, 16.9f);
        var b = Open("t1_charles7"); b.Show();
        Shot("tableau_charles7_bulle", new Vector3(-3.4f, 1.7f, 16.9f), new Vector3(-5.6f, 2.0f, 16.6f));
        b.Hide();
        Shot("macee_portrait", new Vector3(-1.0f, 1.6f, 21.6f), new Vector3(-4.2f, 1.4f, 24.4f));
        Shot("jean_coeur_table", new Vector3(1.6f, 1.6f, 22.4f), new Vector3(0.2f, 1.2f, 26.4f));
        go.transform.position = new Vector3(3.4f, 1.7f, 18.2f);
        b = Open("t2_atlas"); b.Show();
        Shot("atlas_bulle", new Vector3(3.4f, 1.7f, 18.2f), new Vector3(5.9f, 2.0f, 18.9f));
        b.Hide();
        Object.DestroyImmediate(go);
        return "ok";
    }
}
