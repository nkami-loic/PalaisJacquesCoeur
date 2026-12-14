using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// Eclairage precalcule (lightmaps) : lumiere des flammes et de la lune, rebonds, ombres douces
/// et occlusion ambiante cuits dans des textures. Les objets mobiles (guide, gobelets, musiciens)
/// sont eclaires par des sondes de lumiere.
public static partial class PalaisBuilder
{
    /// Mettre a false pour reconstruire vite la scene sans recuire l'eclairage (apercu seulement).
    public static bool BakeLighting = true;

    static void SetupLightingSettings()
    {
        const string path = Root + "/Nuit1450_Eclairage.lighting";
        var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
        if (ls == null)
        {
            ls = new LightingSettings { name = "Nuit1450_Eclairage" };
            AssetDatabase.CreateAsset(ls, path);
        }
        ls.bakedGI = true;
        ls.realtimeGI = false;
        ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU; // retombe sur le CPU si besoin
        ls.mixedBakeMode = MixedLightingMode.IndirectOnly;
        ls.lightmapResolution = 8;   // texels par metre : leger pour le Quest
        ls.lightmapPadding = 3;
        ls.lightmapMaxSize = 2048;
        ls.directSampleCount = 32;
        ls.indirectSampleCount = 256;
        ls.environmentSampleCount = 256;
        ls.maxBounces = 2;
        ls.ao = true;                // joints et recoins plus sombres : la pierre gagne du relief
        ls.aoMaxDistance = 0.8f;
        ls.aoExponentIndirect = 1f;
        ls.aoExponentDirect = 0.4f;
        ls.directionalityMode = LightmapsMode.CombinedDirectional; // garde le relief des paves et des pierres (normal maps)
        ls.lightmapCompression = LightmapCompression.NormalQuality;
        ls.filteringMode = LightingSettings.FilterMode.Auto;
        EditorUtility.SetDirty(ls);
        Lightmapping.lightingSettings = ls;
    }

    /// Grille de sondes de lumiere dans chaque zone praticable.
    static void LightProbes()
    {
        var go = new GameObject("SondesDeLumiere");
        var positions = new List<Vector3>();
        void Grid(Vector3 min, Vector3 max, float step)
        {
            for (float x = min.x; x <= max.x + 0.01f; x += step)
            for (float z = min.z; z <= max.z + 0.01f; z += step)
            foreach (float y in new[] { 0.4f, 1.4f, 2.8f, 4.6f })
                if (y <= max.y) positions.Add(new Vector3(x, y, z));
        }
        Grid(new Vector3(-8, 0, -10), new Vector3(8, 4.6f, 10), 2f);       // cour
        Grid(new Vector3(-5.5f, 0, 12.2f), new Vector3(5.5f, 4.6f, 27f), 1.6f); // salle des festins
        Grid(new Vector3(7.4f, 0, 17.8f), new Vector3(11.8f, 4.6f, 26.4f), 1.4f); // chapelle
        go.AddComponent<LightProbeGroup>().probePositions = positions.ToArray();
    }

    static string BakeLights()
    {
        LightProbes();
        SetupLightingSettings();
        var t = Time.realtimeSinceStartup;
        bool ok = Lightmapping.Bake();
        return (ok ? "eclairage cuit" : "ECHEC cuisson") + " en " + (Time.realtimeSinceStartup - t).ToString("F0") + " s, "
            + LightmapSettings.lightmaps.Length + " lightmap(s)";
    }
}
