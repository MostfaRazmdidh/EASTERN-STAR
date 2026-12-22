using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class ProjectReport
{
    [MenuItem("Eastern Star/Project Report")]
    static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Unity: " + Application.unityVersion);
        var rp = GraphicsSettings.defaultRenderPipeline;
        sb.AppendLine("Render pipeline: " + (rp != null ? rp.name : "Built-in"));
        sb.AppendLine("Build target: " + EditorUserBuildSettings.activeBuildTarget);

        sb.AppendLine("\n== Folders ==");
        foreach (var d in Directory.GetDirectories("Assets")) sb.AppendLine(d);

        sb.AppendLine("\n== Scenes ==");
        foreach (var g in AssetDatabase.FindAssets("t:Scene"))
            sb.AppendLine(AssetDatabase.GUIDToAssetPath(g));

        sb.AppendLine("\n== manifest.json ==");
        sb.AppendLine(File.ReadAllText("Packages/manifest.json"));

        File.WriteAllText("ProjectReport.txt", sb.ToString());
        Debug.Log("ProjectReport.txt written");
    }
}