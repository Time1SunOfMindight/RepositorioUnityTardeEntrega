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
public static class RamadhanFontApply
{
    const string Request = "Logs/RamadhanFont.request";
    const string Report = "Logs/RamadhanFont-report.txt";
    const string FontPath = "Assets/Resources/Fonts/Ramadhan Day Demo.ttf";
    const string TmpPath = "Assets/Resources/Fonts/Ramadhan Day SDF.asset";
    static Font font;
    static TMP_FontAsset tmp;
    static int count;
    static readonly List<string> lines = new List<string>();
    static RamadhanFontApply() { EditorApplication.delayCall += Run; }
    static void Run()
    {
        if (!File.Exists(Request)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += Run; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) { File.WriteAllText(Report, "WAITING_FOR_EDIT_MODE"); EditorApplication.update += WaitForEdit; return; }
        File.Delete(Request);
        try
        {
            font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null) throw new Exception("Font import not ready.");
            tmp = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpPath);
            if (tmp == null)
            {
                tmp = TMP_FontAsset.CreateFontAsset(font);
                tmp.name = "Ramadhan Day SDF";
                var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
                if (fallback != null) tmp.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
                AssetDatabase.CreateAsset(tmp, TmpPath);
                tmp.material.name = "Ramadhan Day SDF Material";
                AssetDatabase.AddObjectToAsset(tmp.material, tmp);
                foreach (var texture in tmp.atlasTextures) { texture.name = "Ramadhan Day Atlas"; AssetDatabase.AddObjectToAsset(texture, tmp); }
            }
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
                if (property != null) { property.objectReferenceValue = tmp; settings.ApplyModifiedProperties(); }
            }
            EditorUtility.SetDirty(tmp);
            AssetDatabase.SaveAssets();
            File.WriteAllText(Report, "SUCCESS\nText components updated: " + count + "\n" + string.Join("\n", lines));
            Debug.Log("Ramadhan Day applied to " + count + " text components.");
        }
        catch (Exception ex) { File.WriteAllText(Report, "ERROR\n" + ex); Debug.LogException(ex); }
    }
    static void WaitForEdit() { if (!EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.update -= WaitForEdit; EditorApplication.delayCall += Run; } }
    static void Apply(GameObject root)
    {
        foreach (var text in root.GetComponentsInChildren<Text>(true))
        {
            Undo.RecordObject(text, "Apply Ramadhan Day"); text.font = font; EditorUtility.SetDirty(text); count++;
        }
        foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            Undo.RecordObject(text, "Apply Ramadhan Day"); text.font = tmp; text.fontSharedMaterial = tmp.material; EditorUtility.SetDirty(text); count++;
        }
        foreach (var text in root.GetComponentsInChildren<TextMesh>(true))
        {
            Undo.RecordObject(text, "Apply Ramadhan Day"); text.font = font;
            var renderer = text.GetComponent<MeshRenderer>(); if(renderer != null) renderer.sharedMaterial = font.material;
            EditorUtility.SetDirty(text); count++;
        }
        foreach (var menu in root.GetComponentsInChildren<MainMenuController>(true)) { Undo.RecordObject(menu, "Apply Ramadhan Day"); menu.titleFont = font; EditorUtility.SetDirty(menu); }
    }
}
