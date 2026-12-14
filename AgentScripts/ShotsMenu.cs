using System.IO;
using UnityEngine;

public static class ShotsMenu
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
        head.transform.localRotation = Quaternion.Euler(5, 10, 0);
        Grab(head, "guide_avatar");
        var menu = Object.FindFirstObjectByType<VisitMenu>();
        menu.SetOpen(true);
        Canvas.ForceUpdateCanvases();
        Grab(head, "menu_pause");
        menu.SetOpen(false);
        return "ok";
    }
}
