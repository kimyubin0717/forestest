using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class ForestPrototypeBuild
{
    public const string DirectoryPath = "C:/work/forest/Builds/Windows";
    public const string ReportPath = "C:/work/forest/Builds/build-result.txt";
    public static void Begin()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) throw new InvalidOperationException("Build in edit mode after compilation.");
        Directory.CreateDirectory(DirectoryPath);
        File.WriteAllText(ReportPath, "Building");
        EditorApplication.delayCall += Build;
    }
    private static void Build()
    {
        EditorApplication.delayCall -= Build;
        try
        {
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=new[]{"Assets/Scenes/Gameplay/ForestPlayground.unity"},
                locationPathName=DirectoryPath+"/ForestPrototype.exe",
                target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.Development
            });
            File.WriteAllText(ReportPath,report.summary.result+"\nErrors: "+report.summary.totalErrors+"\nWarnings: "+report.summary.totalWarnings+"\nBytes: "+report.summary.totalSize);
        }
        catch(Exception exception) { File.WriteAllText(ReportPath,"Failed\n"+exception); }
    }
}
