using UnityEngine;
public static class Look
{
    static void Shot(string file, Vector3 from, Vector3 at, float fov = 60)
    {
        var go = new GameObject("CamBug"); var cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 400;
        var rt = new RenderTexture(1000, 720, 24); cam.targetTexture = rt;
        go.transform.position = from; go.transform.LookAt(at); cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1000, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1000, 720), 0, 0); tex.Apply();
        System.IO.Directory.CreateDirectory("Docs/Apercus/bugs2");
        System.IO.File.WriteAllBytes("Docs/Apercus/bugs2/" + file + ".png", tex.EncodeToPNG());
        RenderTexture.active = null; Object.DestroyImmediate(go); Object.DestroyImmediate(rt);
    }
    public static string Run()
    {
        var sub = GameObject.Find("SousTitres"); if (sub) sub.SetActive(false);
        Shot("mus_face", new Vector3(0.3f, 5.9f, 15.2f), new Vector3(0f, 5.2f, 12.4f), 40);
        Shot("mus_sol", new Vector3(0f, 1.7f, 18f), new Vector3(0f, 5.2f, 12.4f), 45);
        Shot("mus_un", new Vector3(1.6f, 5.5f, 13.9f), new Vector3(1.6f, 5.3f, 12.4f), 60);
        if (sub) sub.SetActive(true);
        return "ok";
    }
}
