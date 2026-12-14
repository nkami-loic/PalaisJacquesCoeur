using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Shots
{
    public static string Run()
    {
        foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.Simulate(2f, false, true);
        var go = new GameObject("ShotCam") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.CopyFrom(Camera.main);
        cam.fieldOfView = 70;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        var list = new (string, Vector3, Vector3)[] {
            ("cour", new Vector3(3.5f, 1.7f, -9.5f), new Vector3(-1.5f, 4.2f, 9f)),
            ("flambeau", new Vector3(1.2f, 2.4f, 8.6f), new Vector3(2.4f, 2.6f, 10.7f)),
            ("atre", new Vector3(-2.2f, 1.6f, 18.4f), new Vector3(-5.5f, 0.9f, 19.8f)),
            ("salle", new Vector3(3.5f, 2.3f, 12.6f), new Vector3(-3.5f, 1.8f, 22f)),
            ("chapelle", new Vector3(9.3f, 1.7f, 17.8f), new Vector3(9.8f, 3.2f, 27f)),
        };
        foreach (var (name, pos, look) in list)
        {
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            go.transform.position = pos;
            go.transform.LookAt(look);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            File.WriteAllBytes("Docs/Apercus/" + name + ".png", tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
        Object.DestroyImmediate(go);
        return "ok";
    }
}
