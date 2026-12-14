using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class LightShots
{
    public static string Prefix = "apres";

    static void Grab(Camera cam, string name)
    {
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        File.WriteAllBytes("Docs/Apercus/eclairage/" + Prefix + "_" + name + ".png", tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
    }

    public static string Run()
    {
        var head = Camera.main;
        var go = new GameObject("ShotCam");
        var cam = go.AddComponent<Camera>();
        cam.CopyFrom(head);
        cam.fieldOfView = 75;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        (Vector3 pos, Vector3 look, string name)[] shots =
        {
            (new Vector3(0, 1.7f, -8f), new Vector3(0, 4f, 8f), "cour"),
            (new Vector3(3.5f, 1.7f, 13f), new Vector3(-4f, 1.5f, 21f), "salle"),
            (new Vector3(-1f, 1.7f, 24.5f), new Vector3(-6f, 1.8f, 19.6f), "cheminee"),
            (new Vector3(9.3f, 1.7f, 18.2f), new Vector3(9.6f, 3.5f, 27f), "chapelle"),
        };
        foreach (var s in shots)
        {
            go.transform.position = s.pos;
            go.transform.LookAt(s.look);
            Grab(cam, s.name);
        }
        Object.DestroyImmediate(go);
        return "shots " + Prefix;
    }
}
