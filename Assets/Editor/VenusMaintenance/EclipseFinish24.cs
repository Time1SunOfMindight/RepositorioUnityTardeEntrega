using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Unity.VisualScripting.Antlr3.Runtime;
using static UnityEngine.Audio.GeneratorInstance;
using static TMPro.SpriteAssetUtilities.TexturePacker_JsonArray;

using UnityEngine.Analytics;
using static Unity.Burst.Intrinsics.X86;
using Unity.VisualScripting;


using TMPro;


#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

public static class EclipseFinish24
{
    [MenuItem("Tools/Sol 24/Finalizar arte do menu")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return; EditorSceneManager.SaveOpenScenes(); const string path = "Assets/Resources/MenuEclipse24.jpg"; var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.npotScale = TextureImporterNPOTScale.None; importer.wrapMode = TextureWrapMode.Clamp; importer.SaveAndReimport();
        var code = "Assets/03 - SISTEMA/Scripts/Menu/MainMenuController.cs"; var text = File.ReadAllText(code); if (!text.Contains("EclipseResponsive24.Update(this);")) { int start = text.IndexOf("void Update()", StringComparison.Ordinal); int brace = text.IndexOf('{', start); text = text.Insert(brace + 1, "EclipseResponsive24.Update(this);"); }
        text = text.Replace("EclipseMenu24.Layout(this);", "EclipseMenu24.Layout(this); EclipseResponsive24.Decorate(this);"); File.WriteAllText(code, text);
        var s = EditorSceneManager.OpenScene("Assets/Scenes/menu.unity"); var menu = s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MainMenuController>(true)).Single(); EclipseMenu24.Layout(menu); EclipseResponsive24.Decorate(menu); EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s); AssetDatabase.SaveAssets(); AssetDatabase.Refresh(); Debug.Log("SOL24 MENU FINAL OK");
    }
}
