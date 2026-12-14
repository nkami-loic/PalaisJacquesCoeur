using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

public static class BuildApk
{
    public static string Run()
    {
        PlayerSettings.productName = "Palais Jacques Coeur";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.palais.jacquescoeur");
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Builds");
        File.Delete("Logs/build_result.txt");
        EditorApplication.delayCall += () =>
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Palais1450.unity" },
                locationPathName = "Builds/PalaisJacquesCoeur.apk",
                target = BuildTarget.Android,
            });
            var text = report.summary.result + " errors=" + report.summary.totalErrors + " size=" + report.summary.totalSize + "\n";
            foreach (var step in report.steps)
                foreach (var m in step.messages)
                    if (m.type == UnityEngine.LogType.Error) text += m.content + "\n";
            File.WriteAllText("Logs/build_result.txt", text);
        };
        return "build scheduled";
    }
}
