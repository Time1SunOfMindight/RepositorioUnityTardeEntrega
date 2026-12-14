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

public static class SolApply24
{
    const string B = "VenusPolishBackups/Sol24/";
    static T[] All<T>(Scene s) where T : Component => s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();
    static void Backup(string path) { Directory.CreateDirectory(B); string d = B + path.Replace('/', '_'); if (!File.Exists(d)) File.Copy(path, d); }
    static void Patch(string path, string old, string replacement) { string text = File.ReadAllText(path); if (text.Contains(replacement)) return; if (!text.Contains(old)) throw new Exception("Trecho nao localizado: " + path); Backup(path); File.WriteAllText(path, text.Replace(old, replacement)); }
    [MenuItem("Tools/Sol 24/Inspecionar Marte")]
    static void Mars() { EditorSceneManager.SaveOpenScenes(); var setup = EditorSceneManager.GetSceneManagerSetup(); try { var s = EditorSceneManager.OpenScene("Assets/Scenes/FaseMarte.unity"); var b = new System.Text.StringBuilder(); foreach (var p in All<MonoBehaviour>(s).Where(c => c && c.GetType().Name == "SolPortableController")) { b.AppendLine(p.name + " " + p.transform.localScale); foreach (Transform t in p.transform) b.AppendLine("CHILD " + t.name + " skins=" + t.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length); b.AppendLine(string.Join(",", p.GetComponents<Component>().Where(c => c).Select(c => c.GetType().Name))); var a = p.GetComponent<Animator>(); b.AppendLine("Avatar=" + a.avatar + " controller=" + AssetDatabase.GetAssetPath(a.runtimeAnimatorController)); } File.WriteAllText(B + "mars.txt", b.ToString()); } finally { EditorSceneManager.RestoreSceneManagerSetup(setup); } }
    [MenuItem("Tools/Sol 24/Aplicar personagem e menu")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Encerre Play"); EditorSceneManager.SaveOpenScenes(); var setup = EditorSceneManager.GetSceneManagerSetup(); var report = new System.Text.StringBuilder(); try
        {
            var sourceScene = EditorSceneManager.OpenScene("Assets/Scenes/FaseVenus.unity"); var source = All<StarterAssets.ThirdPersonController>(sourceScene).Single(p => p.gameObject.activeInHierarchy); var reference = UnityEngine.Object.Instantiate(source.gameObject); reference.name = "Referencia temporaria Sol24"; reference.SetActive(false); var previewScene = EditorSceneManager.NewPreviewScene(); SceneManager.MoveGameObjectToScene(reference, previewScene); reference.hideFlags = HideFlags.HideAndDontSave; var refAnimator = reference.GetComponent<Animator>(); var refVisual = reference.transform.Find("Sol_Modelagem"); var refCC = reference.GetComponent<CharacterController>(); var refSkirt = reference.GetComponent<SkirtLegClearance>(); if (!refVisual) throw new Exception("Modelo de Venus nao encontrado");
            try
            {
                foreach (var path in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }).Select(AssetDatabase.GUIDToAssetPath))
                {
                    var s = EditorSceneManager.OpenScene(path); var players = All<MonoBehaviour>(s).Where(c => c && (c.GetType().Name == "ThirdPersonController" || c.GetType().Name == "SolPortableController")).Select(c => c.gameObject).Distinct().ToArray(); if (players.Length == 0) continue; Backup(path);
                    foreach (var p in players)
                    {
                        var old = p.transform.Find("Sol_Modelagem"); if (!old) throw new Exception("Modelo ausente em " + s.name + " " + p.name); var oldRefs = new Dictionary<UnityEngine.Object, string>(); foreach (var t in old.GetComponentsInChildren<Transform>(true)) { string rel = AnimationUtility.CalculateTransformPath(t, old); oldRefs[t] = rel; oldRefs[t.gameObject] = rel; foreach (var c in t.GetComponents<Component>().Where(c => c)) oldRefs[c] = rel; }
                        var copy = UnityEngine.Object.Instantiate(refVisual.gameObject, p.transform, false); copy.name = "Sol_Modelagem"; copy.SetActive(refVisual.gameObject.activeSelf); copy.transform.localPosition = refVisual.localPosition; copy.transform.localRotation = refVisual.localRotation; copy.transform.localScale = refVisual.localScale;
                        foreach (var component in p.GetComponentsInChildren<Component>(true).Where(c => c && !c.transform.IsChildOf(old) && !c.transform.IsChildOf(copy.transform))) { var so = new SerializedObject(component); var it = so.GetIterator(); bool changed = false; while (it.Next(true)) { if (it.propertyType != SerializedPropertyType.ObjectReference || !it.objectReferenceValue || !oldRefs.TryGetValue(it.objectReferenceValue, out string rel)) continue; var target = string.IsNullOrEmpty(rel) ? copy.transform : copy.transform.Find(rel); if (!target) continue; var obj = it.objectReferenceValue; it.objectReferenceValue = obj is GameObject ? target.gameObject : obj is Transform ? target : target.GetComponent(obj.GetType()); changed = true; } if (changed) so.ApplyModifiedPropertiesWithoutUndo(); }
                        UnityEngine.Object.DestroyImmediate(old.gameObject); var a = p.GetComponent<Animator>(); p.transform.localScale = reference.transform.localScale; EditorUtility.CopySerialized(refAnimator, a); a.applyRootMotion = false; var cc = p.GetComponent<CharacterController>(); if (cc && refCC) { cc.height = refCC.height; cc.center = refCC.center; cc.radius = refCC.radius; cc.stepOffset = refCC.stepOffset; cc.slopeLimit = refCC.slopeLimit; cc.skinWidth = refCC.skinWidth; }
                        foreach (var feet in p.GetComponents<GroundedFeet>()) feet.enabled = false;
                        var skirt = p.GetComponent<SkirtLegClearance>(); if (refSkirt) { if (!skirt) skirt = p.AddComponent<SkirtLegClearance>(); EditorUtility.CopySerialized(refSkirt, skirt); string skirtPath = AnimationUtility.CalculateTransformPath(refSkirt.skirt.transform, refVisual); skirt.skirt = copy.transform.Find(skirtPath).GetComponent<SkinnedMeshRenderer>(); skirt.enabled = refSkirt.enabled; }
                        EditorUtility.SetDirty(p); EditorUtility.SetDirty(a); report.AppendLine(s.name + ": modelo, avatar, controller e roupa iguais a Venus");
                    }
                    EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(reference); EditorSceneManager.ClosePreviewScene(previewScene); }
            string lobby = "Assets/03 - SISTEMA/Scripts/LobbyOpening.cs"; Patch(lobby, "position.y = ground + feetOffset + .015f;", "ground = SolLobbyWalk24.Support(position,player.transform,ground,spawnPosition.y); position.y = ground + feetOffset + .015f;");
            const string imagePath = "Assets/Resources/MenuEclipse24.jpg"; if (!File.Exists(imagePath)) File.Copy(@"C:\Users\49958944898\Downloads\WhatsApp Image 2026-11-24 at 15.24.49.jpeg", imagePath); AssetDatabase.ImportAsset(imagePath); var importer = (TextureImporter)AssetImporter.GetAtPath(imagePath); importer.textureType = TextureImporterType.Default; importer.maxTextureSize = 2048; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.mipmapEnabled = false; importer.SaveAndReimport();
            string menuPath = "Assets/03 - SISTEMA/Scripts/Menu/MainMenuController.cs"; Patch(menuPath, "Sync(); ShowSettings(false);", "Sync(); ShowSettings(false); EclipseMenu24.Layout(this);"); Patch(menuPath, "if (show) Sync();", "if (show) Sync(); EclipseMenu24.Layout(this);");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/menu.unity"); Backup(scene.path); var menu = All<MainMenuController>(scene).Single(); menu.atmosphere.stillBackground = AssetDatabase.LoadAssetAtPath<Texture2D>(imagePath); menu.atmosphere.screen.texture = menu.atmosphere.stillBackground; EclipseMenu24.Layout(menu); EditorUtility.SetDirty(menu.atmosphere); EditorUtility.SetDirty(menu); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); File.WriteAllText(B + "applied.txt", report.ToString() + "Menu com arte original do eclipse; lobby apoiado na plataforma."); Debug.Log("SOL24 APLICADO");
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); AssetDatabase.Refresh(); }
    }
}
