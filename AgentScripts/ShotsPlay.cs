using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class ShotsPlay
{
    static void Grab(Camera cam, string name)
    {
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        var prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        File.WriteAllBytes("Docs/Apercus/" + name + ".png", tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = prev;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
    }

    public static string Run()
    {
        var head = Camera.main;
        head.transform.localRotation = Quaternion.Euler(-12, 0, 0);
        var g = Object.FindFirstObjectByType<VisitGuide>();
        g.subtitlePanel.SetActive(true);
        g.subtitle.text = "Lève les yeux : des anges veillent sous un ciel d'étoiles.";
        Grab(head, "vue_casque_soustitres");
        g.subtitlePanel.SetActive(false);
        var go = new GameObject("ShotCam");
        var cam = go.AddComponent<Camera>();
        cam.CopyFrom(head);
        cam.fieldOfView = 70;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        go.transform.position = new Vector3(9.3f, 1.7f, 17.8f);
        go.transform.LookAt(new Vector3(9.8f, 3.2f, 27f));
        Grab(cam, "chapelle_final");
        go.transform.position = new Vector3(3.5f, 2.3f, 12.6f);
        go.transform.LookAt(new Vector3(-3.5f, 1.8f, 22f));
        Grab(cam, "salle_vivante");
        Object.Destroy(go);
        return "ok";
    }
}
