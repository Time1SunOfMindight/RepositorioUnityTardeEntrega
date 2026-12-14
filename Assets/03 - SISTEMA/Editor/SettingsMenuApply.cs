using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class SettingsMenuApply
{
    static double ready; static SettingsMenuApply() { ready=EditorApplication.timeSinceStartup+3; EditorApplication.update+=Poll; } static void Poll() { if(EditorApplication.timeSinceStartup<ready||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating) return; EditorApplication.update-=Poll; Apply(); }
    static void Apply()
    {
        if(!File.Exists("Logs/SettingsMenu.request")) return;
        if(EditorApplication.isUpdating||EditorApplication.isCompiling) {EditorApplication.delayCall+=Apply;return;}
        if(EditorApplication.isPlayingOrWillChangePlaymode) {EditorApplication.update-=Wait;EditorApplication.update+=Wait;return;}
        File.Delete("Logs/SettingsMenu.request");
        try
        {
            var active=SceneManager.GetActiveScene();var scene=SceneManager.GetSceneByPath("Assets/Scenes/menu.unity");bool loaded=scene.IsValid()&&scene.isLoaded;
            if(!loaded)scene=EditorSceneManager.OpenScene("Assets/Scenes/menu.unity",OpenSceneMode.Additive);
            foreach(var root in scene.GetRootGameObjects())foreach(var menu in root.GetComponentsInChildren<MainMenuController>(true))
            {
                if(menu.motionButton!=null) Object.DestroyImmediate(menu.motionButton.gameObject);menu.motionButton=null;
                MenuGlassStyle.Apply(menu);
                Directory.CreateDirectory("Assets/Resources/UI");
                PrefabUtility.SaveAsPrefabAsset(menu.settingsPanel,"Assets/Resources/UI/GameSettings.prefab");
                EditorUtility.SetDirty(menu);
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            if(!loaded)EditorSceneManager.CloseScene(scene,true);
            if(active.IsValid()&&active.isLoaded)SceneManager.SetActiveScene(active);
            File.WriteAllText("Logs/SettingsMenu-report.txt","SUCCESS: glass settings buttons; background pause button removed; in-game settings prefab saved.");
        }
        catch(System.Exception ex){File.WriteAllText("Logs/SettingsMenu-report.txt",ex.ToString());Debug.LogException(ex);}
    }
    static void Wait(){if(!EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.update-=Wait;EditorApplication.delayCall+=Apply;}}
}
