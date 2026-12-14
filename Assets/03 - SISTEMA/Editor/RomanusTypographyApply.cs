using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

[InitializeOnLoad]
public static class RomanusTypographyApply
{
    const string Request = "Logs/RomanusTypography.request";
    const string Report = "Logs/RomanusTypography-report.txt";
    const string FontPath = "Assets/Resources/Fonts/ROMANUS.otf";
    const string TmpPath = "Assets/Resources/Fonts/Romanus SDF.asset";
    static Font font;
    static TMP_FontAsset tmp; static Font basic; static TMP_FontAsset basicTmp;
    static int count;
    static readonly List<string> lines = new List<string>();
    static RomanusTypographyApply() { EditorApplication.delayCall += Run; }
    static void Run()
    {
        if (!File.Exists(Request)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += Run; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) { File.WriteAllText(Report, "WAITING_FOR_EDIT_MODE"); EditorApplication.update += WaitForEdit; return; }
        File.Delete(Request);
        try
        {
            basic = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); basicTmp = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset"); font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null) throw new Exception("Font import not ready.");
            tmp = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpPath);
            if (tmp == null)
            {
                tmp = TMP_FontAsset.CreateFontAsset(font);
                tmp.name = "Romanus SDF";
                var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
                if (fallback != null) tmp.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
                AssetDatabase.CreateAsset(tmp, TmpPath);
                tmp.material.name = "Romanus SDF Material";
                AssetDatabase.AddObjectToAsset(tmp.material, tmp);
                foreach (var texture in tmp.atlasTextures) { texture.name = "Romanus Atlas"; AssetDatabase.AddObjectToAsset(texture, tmp); }
            }
            var starPath = "Assets/Resources/UI/WhiteStar.png";
Directory.CreateDirectory("Assets/Resources/UI");
File.WriteAllBytes(starPath, WhiteStarSliderHandle.GetSprite().texture.EncodeToPNG());
AssetDatabase.ImportAsset(starPath, ImportAssetOptions.ForceSynchronousImport);
var importer = (TextureImporter)AssetImporter.GetAtPath(starPath);
importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.SaveAndReimport();
var active = SceneManager.GetActiveScene();
            foreach (string path in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var content = File.ReadAllText(path);
                var scene = SceneManager.GetSceneByPath(path);
                bool loaded = scene.IsValid() && scene.isLoaded;
                if (!loaded && !content.Contains("m_fontAsset:") && !content.Contains("m_Font:")) continue;
                if (!loaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                bool wasDirty = scene.isDirty;
                int before = count;
                foreach (var root in scene.GetRootGameObjects()) Apply(root);
                if (count != before)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!wasDirty) EditorSceneManager.SaveScene(scene);
                    lines.Add(path + ": " + (count-before) + (wasDirty ? " (alteracoes anteriores preservadas; cena permanece sem salvar)" : " saved"));
                }
                if (!loaded) EditorSceneManager.CloseScene(scene, true);
            }
            if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
            foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var content = File.ReadAllText(path);
                if (!content.Contains("m_fontAsset:") && !content.Contains("m_Font:")) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                try { int before = count; Apply(root); if(count != before) { PrefabUtility.SaveAsPrefabAsset(root, path); lines.Add(path + ": " + (count-before)); } }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            if (TMP_Settings.instance != null)
            {
                var settings = new SerializedObject(TMP_Settings.instance);
                var property = settings.FindProperty("m_defaultFontAsset");
                if (property != null) { property.objectReferenceValue = basicTmp; settings.ApplyModifiedProperties(); }
            }
            EditorUtility.SetDirty(tmp);
            AssetDatabase.SaveAssets();
            File.WriteAllText(Report, "SUCCESS\nText components updated: " + count + "\n" + string.Join("\n", lines));
            Debug.Log("Romanus applied to " + count + " text components.");
        }
        catch (Exception ex) { File.WriteAllText(Report, "ERROR\n" + ex); Debug.LogException(ex); }
    }
    static void WaitForEdit() { if (!EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.update -= WaitForEdit; EditorApplication.delayCall += Run; } }
    static bool IsTitle(string name) { return name.StartsWith("Título", StringComparison.OrdinalIgnoreCase) || name == "Destino"; }
    static void Apply(GameObject root)
    {
        foreach (var text in root.GetComponentsInChildren<Text>(true))
        {
            Undo.RecordObject(text, "Apply Romanus"); text.font = IsTitle(text.name) ? font : basic; EditorUtility.SetDirty(text); count++;
        }
        foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            Undo.RecordObject(text, "Apply Romanus"); var selectedFont = IsTitle(text.name) ? tmp : basicTmp; text.font = selectedFont; text.fontSharedMaterial = selectedFont.material; EditorUtility.SetDirty(text); count++;
        }
        foreach (var text in root.GetComponentsInChildren<TextMesh>(true))
        {
            Undo.RecordObject(text, "Apply Romanus"); text.font = IsTitle(text.name) ? font : basic;
            var renderer = text.GetComponent<MeshRenderer>(); if(renderer != null) renderer.sharedMaterial = text.font.material;
            EditorUtility.SetDirty(text); count++;
        }
        foreach (var slider in root.GetComponentsInChildren<Slider>(true)) { WhiteStarSliderHandle.Apply(slider); EditorUtility.SetDirty(slider); EditorUtility.SetDirty(slider.handleRect.GetComponent<Image>()); }
        foreach (var menu in root.GetComponentsInChildren<MainMenuController>(true)) { Undo.RecordObject(menu, "Apply Romanus"); menu.titleFont = font; EditorUtility.SetDirty(menu); }
    }
}
