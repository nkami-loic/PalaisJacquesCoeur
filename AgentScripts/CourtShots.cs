using UnityEngine;
public static class CourtShots
{
    static void Shot(string file, Vector3 from, Vector3 at, float fov = 60)
    {
        var go = new GameObject("CamCour");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov; cam.nearClipPlane = 0.02f;
        var rt = new RenderTexture(1100, 800, 24);
        cam.targetTexture = rt;
        go.transform.position = from;
        go.transform.LookAt(at);
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1100, 800, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1100, 800), 0, 0); tex.Apply();
        System.IO.File.WriteAllBytes("Docs/Apercus/interactions/" + file + ".png", tex.EncodeToPNG());
        RenderTexture.active = null; Object.DestroyImmediate(go); Object.DestroyImmediate(rt);
    }
    public static string Run()
    {
        Shot("cour_entree", new Vector3(0, 1.6f, -3f), new Vector3(0, 4f, -11f));
        Shot("cour_nord", new Vector3(0, 1.6f, -6f), new Vector3(0, 4f, 11f));
        Shot("festin_plats", new Vector3(1.9f, 1.45f, 17.3f), new Vector3(1.2f, 0.95f, 19.6f), 55);
        Shot("festin_table", new Vector3(-1.6f, 1.7f, 14.6f), new Vector3(1.2f, 0.9f, 18.5f), 60);
        Shot("festin_convive", new Vector3(1.2f, 1.35f, 18.1f), new Vector3(2.45f, 0.95f, 17.4f), 55);
        Shot("banniere_porte", new Vector3(0, 2.2f, 4f), new Vector3(0, 5.6f, 11f), 55);
        Shot("torche_cour", new Vector3(-1.75f, 2.2f, 9.9f), new Vector3(-2.4f, 2.3f, 10.9f), 50);
        return "ok";
    }
}
