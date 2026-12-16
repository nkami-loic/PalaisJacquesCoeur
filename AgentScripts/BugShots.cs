using UnityEngine;
public static class BugShots
{
    static void Shot(string file, Vector3 from, Vector3 at, float fov = 60)
    {
        var go = new GameObject("CamBug"); var cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov; cam.nearClipPlane = 0.02f;
        var rt = new RenderTexture(1000, 720, 24); cam.targetTexture = rt;
        go.transform.position = from; go.transform.LookAt(at); cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1000, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1000, 720), 0, 0); tex.Apply();
        System.IO.Directory.CreateDirectory("Docs/Apercus/bugs");
        System.IO.File.WriteAllBytes("Docs/Apercus/bugs/" + file + ".png", tex.EncodeToPNG());
        RenderTexture.active = null; Object.DestroyImmediate(go); Object.DestroyImmediate(rt);
    }
    public static string Run()
    {
        var sub = GameObject.Find("SousTitres"); if (sub) sub.SetActive(false);
        Shot("cloche", new Vector3(8.0f, 3.2f, 18.9f), new Vector3(7.25f, 3.45f, 17.6f), 45);
        Shot("cloche_bas", new Vector3(7.6f, 1.6f, 18.6f), new Vector3(7.25f, 3.5f, 17.6f), 55);
        Shot("cloche_loin", new Vector3(10.5f, 1.7f, 23f), new Vector3(7.25f, 2.8f, 17.5f), 60);
        Shot("porte_chapelle_salle", new Vector3(2.5f, 1.7f, 20.6f), new Vector3(6.5f, 1.4f, 20.6f), 65);
        Shot("porte_chapelle_dedans", new Vector3(10.5f, 1.7f, 20.6f), new Vector3(6.3f, 1.4f, 20.6f), 65);
        Shot("fond_salle", new Vector3(-0.5f, 1.7f, 21.5f), new Vector3(-1.8f, 1.2f, 26f), 65);
        Shot("jean", new Vector3(0.6f, 1.6f, 24.3f), new Vector3(0f, 1.1f, 26.5f), 50);
        Shot("convive_mains", new Vector3(1.75f, 1.25f, 16.5f), new Vector3(2.2f, 0.75f, 17.5f), 50);
        Shot("convive_mains2", new Vector3(1.0f, 1.2f, 18.3f), new Vector3(2.2f, 0.75f, 17.4f), 45);
        Shot("puits_ouest", new Vector3(-2f, 1.7f, -1f), new Vector3(-9f, 2.6f, -1f), 90);
        Shot("puits_sud", new Vector3(-4f, 1.7f, 3f), new Vector3(-4f, 2.6f, -11f), 90);
        Shot("puits_nord", new Vector3(-4f, 1.7f, -5f), new Vector3(-4f, 2.6f, 11f), 90);
        Shot("puits_tour", new Vector3(-3f, 1.7f, 3f), new Vector3(-8f, 2.6f, 9f), 80);
        if (sub) sub.SetActive(true);
        return "ok";
    }
}
