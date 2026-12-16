using UnityEngine;
public static class HandPoses
{
    static Texture2D Shot(Vector3 from, Vector3 at)
    {
        var go = new GameObject("CamH"); var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 40; cam.nearClipPlane = 0.01f;
        var rt = new RenderTexture(450, 450, 24); cam.targetTexture = rt;
        go.transform.position = from; go.transform.LookAt(at); cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(450, 450, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 450, 450), 0, 0); tex.Apply();
        RenderTexture.active = null; Object.DestroyImmediate(go); Object.DestroyImmediate(rt);
        return tex;
    }
    public static string Run()
    {
        var lc = GameObject.Find("Left Controller").transform;
        lc.localPosition = new Vector3(-0.2f, -0.35f, 0.35f); lc.localRotation = Quaternion.Euler(20, 0, 0);
        var hand = lc.GetComponentInChildren<ControllerHand>();
        var poses = new[] { (0.06f, 0.04f), (0.06f, 1f), (1f, 0.04f), (1f, 1f) };
        var sheet = new Texture2D(1800, 900, TextureFormat.RGB24, false);
        for (int i = 0; i < poses.Length; i++)
        {
            hand.PreviewPose(poses[i].Item1, poses[i].Item2);
            var c = lc.position;
            var a = Shot(c + new Vector3(-0.3f, 0.06f, 0.02f), c);
            var b = Shot(c + new Vector3(0.02f, 0.05f, 0.3f), c);
            sheet.SetPixels(i * 450, 450, 450, 450, a.GetPixels());
            sheet.SetPixels(i * 450, 0, 450, 450, b.GetPixels());
        }
        sheet.Apply();
        System.IO.File.WriteAllBytes("Docs/Apercus/interactions/mains_poses.png", sheet.EncodeToPNG());
        hand.PreviewPose(0.06f, 0.04f);
        lc.localPosition = Vector3.zero; lc.localRotation = Quaternion.identity;
        return "ok";
    }
}
