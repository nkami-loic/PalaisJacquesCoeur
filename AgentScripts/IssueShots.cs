using UnityEngine;
public static class IssueShots
{
    static void Shot(string file, Vector3 from, Vector3 at, float fov = 60)
    {
        var go = new GameObject("CamIss"); var cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov; cam.nearClipPlane = 0.02f;
        var rt = new RenderTexture(1100, 800, 24); cam.targetTexture = rt;
        go.transform.position = from; go.transform.LookAt(at); cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1100, 800, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1100, 800), 0, 0); tex.Apply();
        System.IO.File.WriteAllBytes("Docs/Apercus/interactions/" + file + ".png", tex.EncodeToPNG());
        RenderTexture.active = null; Object.DestroyImmediate(go); Object.DestroyImmediate(rt);
    }
    public static string Run()
    {
        var sub = GameObject.Find("SousTitres"); if (sub) sub.SetActive(false);
        Shot("p_devise", new Vector3(0, 1.7f, 5f), new Vector3(0, 3.6f, 11f), 55);
        Shot("q_porte_nord", new Vector3(1.2f, 1.6f, 7.5f), new Vector3(0, 0.1f, 10.3f), 60);
        Shot("p_cheminee", new Vector3(-2.5f, 1.6f, 19.6f), new Vector3(-5.4f, 0.8f, 19.6f), 65);
        Shot("c_autel", new Vector3(9.6f, 1.7f, 21.5f), new Vector3(9.6f, 2.6f, 27f), 75);
        Shot("c_croix", new Vector3(9.0f, 1.6f, 24.8f), new Vector3(9.6f, 1.5f, 26.4f), 60);
        Shot("c_vitraux", new Vector3(8.0f, 1.7f, 21f), new Vector3(12.6f, 3.2f, 21f), 80);
        Shot("c_corde", new Vector3(9.4f, 1.7f, 20.2f), new Vector3(7.25f, 2.2f, 17.7f), 70);
        if (sub) sub.SetActive(true);
        return "ok";
    }
}
