using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class AvatarShot
{
    public static string Run()
    {
        var head = Camera.main;
        var go = new GameObject("ShotCam");
        var cam = go.AddComponent<Camera>();
        cam.CopyFrom(head);
        cam.fieldOfView = 45;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        var fig = GameObject.Find("AvatarGuide").transform;
        var oldPos = fig.position; var oldRot = fig.rotation;
        fig.position = new Vector3(1.4f, 0, -6.2f);
        void Shot(string name, float yaw)
        {
            fig.rotation = Quaternion.Euler(0, yaw, 0);
            go.transform.position = fig.position + new Vector3(0, 1.35f, -2.4f);
            go.transform.LookAt(fig.position + Vector3.up * 1.0f);
            var rt = new RenderTexture(900, 1200, 24);
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(900, 1200, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 900, 1200), 0, 0);
            File.WriteAllBytes("Docs/Apercus/" + name + ".png", tex.EncodeToPNG());
            RenderTexture.active = null; cam.targetTexture = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }
        Shot("jacques_coeur_face", 180);
        Shot("jacques_coeur_cote", 90);
        Shot("jacques_coeur_dos", 0);
        fig.position = oldPos; fig.rotation = oldRot;
        Object.DestroyImmediate(go);
        return "ok";
    }
}
