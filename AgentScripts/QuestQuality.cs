using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class QuestQuality
{
    public static string Run()
    {
        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
            AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("Quest_RPAsset")[0]));
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(
            AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("Quest_Renderer t:UniversalRendererData")[0]));
        // Les nombreux flambeaux demandent Forward+ (sinon limite de lumieres par objet).
        renderer.renderingMode = RenderingMode.ForwardPlus;
        EditorUtility.SetDirty(renderer);
        var names = QualitySettings.names;
        int previous = QualitySettings.GetQualityLevel();
        int mobile = System.Array.IndexOf(names, "Mobile");
        QualitySettings.SetQualityLevel(mobile, false);
        QualitySettings.renderPipeline = asset;
        QualitySettings.SetQualityLevel(previous, false);
        AssetDatabase.SaveAssets();
        var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
        var map = so.FindProperty("m_PerPlatformDefaultQuality");
        var info = "";
        for (int i = 0; i < map.arraySize; i++)
        {
            var e = map.GetArrayElementAtIndex(i);
            if (e.FindPropertyRelative("first").stringValue == "Android")
                info = "Android -> " + names[e.FindPropertyRelative("second").intValue];
        }
        return "Mobile uses " + asset.name + "; " + info;
    }
}
