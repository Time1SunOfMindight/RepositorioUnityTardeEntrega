using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class GlassMenuApply
{
    static GlassMenuApply() { EditorApplication.delayCall+=Apply; }
    static void Apply()
    {
        if(!File.Exists("Logs/GlassMenu.request")) return;
        if(EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall+=Apply; return; }
        if(EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.update-=Wait; EditorApplication.update+=Wait; return; }
        File.Delete("Logs/GlassMenu.request");
        try
        {
            var active=SceneManager.GetActiveScene(); var scene=SceneManager.GetSceneByPath("Assets/Scenes/menu.unity"); bool loaded=scene.IsValid()&&scene.isLoaded;
            if(!loaded) scene=EditorSceneManager.OpenScene("Assets/Scenes/menu.unity",OpenSceneMode.Additive);
            foreach(var root in scene.GetRootGameObjects()) foreach(var menu in root.GetComponentsInChildren<MainMenuController>(true)) MenuGlassStyle.Apply(menu);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            if(!loaded) EditorSceneManager.CloseScene(scene,true);
            if(active.IsValid()&&active.isLoaded) SceneManager.SetActiveScene(active);
            File.WriteAllText("Logs/GlassMenu-report.txt","SUCCESS: rounded glass buttons saved; game navigation installed.");
        }
        catch(System.Exception ex) { File.WriteAllText("Logs/GlassMenu-report.txt",ex.ToString()); Debug.LogException(ex); }
    }
    static void Wait() { if(!EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.update-=Wait; EditorApplication.delayCall+=Apply; } }
}
