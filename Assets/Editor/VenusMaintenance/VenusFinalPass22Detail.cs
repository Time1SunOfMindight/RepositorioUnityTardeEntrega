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

public static class VenusFinalPass22Detail
{
    const string Folder = "Assets/Resources/Venus/Final22";
    [MenuItem("Tools/Finalizacao/6 - Concluir acabamento e revisar imagens")]
    static void Detail()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Encerre Play.");
        var sourceMaterials = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Resources/Venus", "Assets/02 - CENARIOS/Venus" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.StartsWith(Folder)).Select(AssetDatabase.LoadAssetAtPath<Material>).Where(m => m && m.HasProperty("_BaseColor")).ToArray();
        var normals = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/MineralNormal.asset"); int refined = 0;
        foreach (var path in AssetDatabase.FindAssets("t:Material", new[] { Folder }).Select(AssetDatabase.GUIDToAssetPath))
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m || m.shader.name != "Universal Render Pipeline/Lit") continue;
            var original = sourceMaterials.FirstOrDefault(o => o.shader == m.shader && o.GetColor("_BaseColor") == m.GetColor("_BaseColor") && o.GetTexture("_BaseMap") == m.GetTexture("_BaseMap"));
            if (!original) continue; m.name = original.name + " - Final22";
            string n = original.name.ToLowerInvariant(); bool mineral = n.Contains("rocha") || n.Contains("pedra") || n.Contains("concreto") || n.Contains("basalto") || n.Contains("cantaria");
            if (mineral && !m.GetTexture("_BumpMap")) { m.SetTexture("_BumpMap", normals); m.SetFloat("_BumpScale", .28f); m.EnableKeyword("_NORMALMAP"); refined++; }
            EditorUtility.SetDirty(m);
        }
        const string shaderPath = Folder + "/GroundFinal22.shader";
        string shader = File.ReadAllText("Assets/Resources/Venus/TriangularGround.shader");
        shader = shader.Replace("Venus/TriangularGround", "Venus/GroundFinal22");
        shader = shader.Replace("float shade=.42+.58*saturate(dot(facetNormal,light.direction))*light.shadowAttenuation;return half4(_BaseColor.rgb*variation*shade,1);", "float grain=lerp(.96,1.04,hash(floor(i.w.xz*18))); float3 direct=light.color*saturate(dot(facetNormal,light.direction))*light.shadowAttenuation; float3 illumination=SampleSH(facetNormal)*.7+direct*.8+float3(.09,.075,.06); return half4(_BaseColor.rgb*variation*grain*illumination,1);");
        File.WriteAllText(shaderPath, shader); AssetDatabase.ImportAsset(shaderPath);
        var groundShader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath); if (!groundShader) throw new Exception("Shader do solo ausente.");
        var setup = EditorSceneManager.GetSceneManagerSetup(); var groundMaterials = new Dictionary<Material, Material>();
        try
        {
            foreach (string name in new[] { "FaseVenus", "Venus_Mina", "Venus_Laboratorio", "Venus_Fortaleza", "Venus_Usina", "Venus_TorreCentral" })
            {
                var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + (name == "FaseVenus" ? "" : "VenusInteriores/") + name + ".unity");
                var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
                if (name == "FaseVenus") foreach (var r in all.Select(t => t.GetComponent<MeshRenderer>()).Where(r => r))
                {
                    var mapped = r.sharedMaterials.Select(m => {
                        if (!m || m.shader.name != "Venus/TriangularGround") return m;
                        if (!groundMaterials.TryGetValue(m, out var clone)) { clone = new Material(m); clone.shader = groundShader; clone.SetFloat("_FacetSize", 1.7f); AssetDatabase.CreateAsset(clone, AssetDatabase.GenerateUniqueAssetPath(Folder + "/Solo_" + groundMaterials.Count + ".mat")); clone.name = m.name + " - Final22"; groundMaterials[m] = clone; EditorUtility.SetDirty(clone); }
                        return clone;
                    }).ToArray(); r.sharedMaterials = mapped; EditorUtility.SetDirty(r);
                }
                if (name == "Venus_Laboratorio")
                {
                    var p = all.Select(t => t.GetComponent<VenusLabRiddle>()).First(p => p); var holder = p.insertedKeyVisual.transform;
                    if (!all.Any(t => t.name == "Encaixe fisico da chave Final22"))
                    {
                        var orient = new GameObject("Encaixe fisico da chave Final22").transform; orient.SetParent(holder, false);
                        var children = new List<Transform>(); foreach (Transform child in holder) if (child != orient) children.Add(child); foreach (var child in children) child.SetParent(orient, true);
                        orient.rotation = Quaternion.FromToRotation(Vector3.right, p.keySocket.forward);
                        orient.position -= p.keySocket.forward * .22f;
                    }
                }
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
                var camera = all.Select(t => t.GetComponent<Camera>()).FirstOrDefault(c => c);
                if (camera) Capture(scene, camera.transform.position, camera.transform.position + camera.transform.forward * 8, name + "-final");
                if (name == "Venus_Fortaleza") { Capture(scene, new Vector3(0, 2, -10), new Vector3(9, 1.8f, -3), "castelo-direita-final"); Capture(scene, new Vector3(30, 2.2f, 35), new Vector3(30, 1.3f, 42), "flechas-final"); }
                if (name == "Venus_Mina") Capture(scene, new Vector3(14, 3.6f, 30.7f), new Vector3(14, 3.4f, 34.35f), "parede-teia-final");
            }
            AssetDatabase.SaveAssets(); File.WriteAllText("VenusPolishBackups/Final22/detail-validation.txt", refined + " materiais com microrelevo; solo com iluminacao real e granulado; chave alinhada ao rasgo; imagens das seis cenas."); Debug.Log("FINAL22 ACABAMENTO OK: " + refined + " superficies com microrelevo.");
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }
    static void Capture(Scene s, Vector3 eye, Vector3 focus, string name)
    {
        var go = new GameObject("Revisao temporaria Final22"); SceneManager.MoveGameObjectToScene(go, s); var c = go.AddComponent<Camera>(); c.enabled = false; c.farClipPlane = 6000; c.nearClipPlane = .05f; c.fieldOfView = 60; c.transform.position = eye; c.transform.LookAt(focus); go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
        var rt = RenderTexture.GetTemporary(1280, 720, 24); var old = RenderTexture.active;
        try { c.targetTexture = rt; c.Render(); RenderTexture.active = rt; var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); t.Apply(); File.WriteAllBytes("VenusPolishBackups/Final22/" + name + ".png", t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t); }
        finally { RenderTexture.active = old; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.DestroyImmediate(go); }
    }
}
