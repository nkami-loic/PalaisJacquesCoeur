using UnityEngine;
public static class HandShots
{
    static void Shot(string file, Vector3 from, Vector3 at, float fov)
    {
        var go = new GameObject("CamH"); var cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov; cam.nearClipPlane = 0.01f;
        var rt = new RenderTexture(900, 700, 24); cam.targetTexture = rt;
        go.transform.position = from; go.transform.LookAt(at); cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(900, 700, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 900, 700), 0, 0); tex.Apply();
        System.IO.File.WriteAllBytes("Docs/Apercus/interactions/" + file + ".png", tex.EncodeToPNG());
        RenderTexture.active = null; Object.DestroyImmediate(go); Object.DestroyImmediate(rt);
    }
    public static string Run()
    {
        var lc = GameObject.Find("Left Controller").transform;
        var rc = GameObject.Find("Right Controller").transform;
        // On ecarte les manettes comme tenues devant soi.
        lc.localPosition = new Vector3(-0.2f, -0.35f, 0.35f); rc.localPosition = new Vector3(0.2f, -0.35f, 0.35f);
        lc.localRotation = Quaternion.Euler(20, 0, 0); rc.localRotation = Quaternion.Euler(20, 0, 0);
        var vis = new System.Collections.Generic.List<Renderer>();
        foreach (var n in new[] { "Left Controller Visual", "Right Controller Visual" })
            foreach (var r in GameObject.Find(n).GetComponentsInChildren<Renderer>(true)) { if (!r.enabled) { r.enabled = true; vis.Add(r); } }
        if (!Application.isPlaying) foreach (var h in Object.FindObjectsByType<ControllerHand>(FindObjectsSortMode.None)) h.PreviewPose(0.55f, 0.2f);
        var c = lc.position;
        Shot("main_g_cote", c + new Vector3(-0.35f, 0.08f, 0), c, 45);
        Shot("main_g_dessus", c + new Vector3(0.05f, 0.35f, -0.15f), c, 45);
        Shot("main_d_cote", rc.position + new Vector3(0.35f, 0.08f, 0), rc.position, 45);
        foreach (var r in vis) r.enabled = false;
        Shot("main_vue", lc.parent.position + new Vector3(0, 0.0f, 0.02f), (lc.position + rc.position) / 2 + new Vector3(0, 0, 0.1f), 80);
        lc.localPosition = rc.localPosition = Vector3.zero; lc.localRotation = rc.localRotation = Quaternion.identity;
        return "ok";
    }
}
