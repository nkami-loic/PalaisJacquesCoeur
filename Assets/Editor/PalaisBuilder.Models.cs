using UnityEditor;
using UnityEngine;

/// Modeles 3D fournis par l'utilisateur (Assets/Modeles) et leurs reglages pour le Quest.
public static partial class PalaisBuilder
{
    const string JacquesCoeurDir = "Assets/Modeles/JacquesCoeur";
    /// Taille de Jacques Coeur en metres (le modele source mesure 1 unite).
    const float ModelHeight = 1.75f;

    static GameObject JacquesCoeurModel()
    {
        var path = JacquesCoeurDir + "/JacquesCoeur.obj";
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp == null) return null;
        if (imp.importNormals != ModelImporterNormals.Calculate || imp.materialImportMode != ModelImporterMaterialImportMode.None)
        {
            imp.importNormals = ModelImporterNormals.Calculate;
            imp.normalSmoothingAngle = 70;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.SaveAndReimport();
        }
        var tex = (TextureImporter)AssetImporter.GetAtPath(JacquesCoeurDir + "/JacquesCoeur.png");
        var android = tex.GetPlatformTextureSettings("Android");
        if (!android.overridden || android.maxTextureSize != 1024)
        {
            android.overridden = true;
            android.maxTextureSize = 1024; // leger pour le Quest, le visage reste net a 2 m
            android.format = TextureImporterFormat.ASTC_6x6;
            tex.SetPlatformTextureSettings(android);
            tex.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    static Material JacquesCoeurMaterial()
    {
        var path = JacquesCoeurDir + "/JacquesCoeur_URP.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(JacquesCoeurDir + "/JacquesCoeur.png");
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", 0.18f);
        // La texture generee est sombre : une legere emission la rend lisible a la lueur des flammes.
        m.SetFloat("_EmissionEnabled", 1f);
        m.EnableKeyword("_EMISSION");
        m.SetTexture("_EmissionMap", tex);
        m.SetColor("_EmissionColor", new Color(0.32f, 0.32f, 0.32f));
        // RealtimeEmissive : sans ce drapeau, URP retire _EMISSION a la sauvegarde (modele noir).
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
        return m;
    }
}
