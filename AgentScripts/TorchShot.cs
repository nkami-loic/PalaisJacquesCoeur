using UnityEngine;
public static class TorchShot
{
    public static string Run()
    {
        var go = new GameObject("CamTorche");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 50; cam.nearClipPlane = 0.02f;
        var rt = new RenderTexture(900, 700, 24);
        cam.targetTexture = rt;
        go.transform.position = new Vector3(-5.15f, 2.3f, 14.0f);
        go.transform.LookAt(new Vector3(-5.85f, 2.45f, 14.5f));
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(900, 700, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 900, 700), 0, 0); tex.Apply();
        System.IO.File.WriteAllBytes("Docs/Apercus/interactions/torche_mur.png", tex.EncodeToPNG());
        RenderTexture.active = null; Object.DestroyImmediate(go); Object.DestroyImmediate(rt);
        return "ok";
    }
}
