using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
internal static class CodexBlenderAutoImport
{
    private const string Folder = "Assets/Generated/Blender";
    private static readonly Dictionary<string, string> Imported = new Dictionary<string, string>();
    private static readonly Dictionary<string, string> Pending = new Dictionary<string, string>();
    private static double nextScan;

    static CodexBlenderAutoImport()
    {
        if (!Application.isBatchMode) EditorApplication.update += Scan;
    }

    private static void Scan()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.timeSinceStartup < nextScan) return;
        nextScan = EditorApplication.timeSinceStartup + 2;
        string absolute = Path.Combine(Application.dataPath, "Generated/Blender");
        if (!Directory.Exists(absolute)) return;
        try
        {
            foreach (string file in Directory.GetFiles(absolute, "*.fbx", SearchOption.TopDirectoryOnly))
            {
                var info = new FileInfo(file);
                string stamp = info.LastWriteTimeUtc.Ticks + ":" + info.Length;
                string previous;
                if (Imported.TryGetValue(file, out previous) && previous == stamp) continue;
                // Wait for a stable file on two scans before importing.
                if (!Pending.TryGetValue(file, out previous) || previous != stamp)
                {
                    Pending[file] = stamp;
                    continue;
                }
                string assetPath = Folder + "/" + Path.GetFileName(file);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                Imported[file] = stamp;
                Pending.Remove(file);
                Debug.Log("[Codex Blender] Imported " + assetPath);
            }
        }
        catch (IOException exception)
        {
            Debug.LogWarning("[Codex Blender] Waiting for file: " + exception.Message);
        }
    }
}
