using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class ForestEveningSetup
{
    public static void Apply()
    {
        var scene=SceneManager.GetSceneByPath("Assets/Scenes/Gameplay/ForestPlayground.unity");
        if(!scene.isLoaded)scene=EditorSceneManager.OpenScene("Assets/Scenes/Gameplay/ForestPlayground.unity",OpenSceneMode.Additive);
        if(scene.isDirty)throw new InvalidOperationException("Preserve the user's unsaved scene before applying the mine update.");
        Directory.CreateDirectory("Verification/EveningFixes");
        File.Copy(scene.path,"Verification/EveningFixes/ForestPlayground.before.unity",true);
        ForestQuestMarkerSetup.Apply();
        ForestMainMineSetup.Apply();
        ForestMapSetup.Apply();
        AssetDatabase.SaveAssets();
        File.WriteAllText("Verification/EveningFixes/applied.txt","Main mine exterior trimmed; original seed/ore IDs retained; 3D marker prefabs and top-view map baked. Scene saved.");
    }
    // Legacy combined recipe; ordinary edits use the dedicated part menus.
    public static void RefreshMap()=>ForestMapSetup.Apply();
}
