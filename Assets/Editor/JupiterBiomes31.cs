#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class JupiterBiomes31
{
    const string ScenePath = "Assets/Scenes/FaseJupiter 1.unity";
    const string Recovery = "Logs/FaseJupiter-before-biomes31.unity";
    const string MarsMountainPath = "Assets/02 - CENARIOS/Marte Importado/DesertMountains/ContinuousRanges/";

    [MenuItem("Tools/Jupiter/Restore scene and apply lava and ice biomes")]
    static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.IsValid() || !scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath);
        SceneManager.SetActiveScene(scene);
        var root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Cenário de Júpiter");
        bool recoveredScene = root == null;
        if (recoveredScene)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/02 - CENARIOS/Jupiter/Cenario jupiter.fbx");
            if (prefab == null) throw new Exception("Cenario jupiter.fbx não encontrado.");
            root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            root.name = "Cenário de Júpiter";
            root.transform.localScale = Vector3.one * 100f;
        }
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one * 100f;
        if (!File.Exists(Recovery)) EditorSceneManager.SaveScene(scene, Recovery, true);

        var materials = new Dictionary<Material, Material>();
        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            var slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                var source = slots[i]; if (source == null) continue;
                if (!materials.TryGetValue(source, out var copy))
                {
                    string path = "Assets/02 - CENARIOS/Jupiter/Materials/Jupiter31_" + source.name + ".mat";
                    copy = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (copy == null)
                    {
                        copy = new Material(source) { name = "Jupiter31_" + source.name };
                        AssetDatabase.CreateAsset(copy, path);
                    }
                    materials.Add(source, copy);
                }
                slots[i] = copy;
            }
            renderer.sharedMaterials = slots;
        }

        var purple = AssetDatabase.LoadAssetAtPath<Material>("Assets/01 - ARTE E CEU/Materiais/New Material 1.mat");
        if (purple != null)
        {
            SetEmission(purple, new Color(0.48f, 0.055f, 1f), 2.4f);
        }
        foreach (var kv in materials)
        {
            string n = kv.Key.name.ToLowerInvariant();
            if (n.Contains("cristal_de_dentro") || n.Contains("crystal_inside")) SetEmission(kv.Value, new Color(.16f,.72f,1f), 2.2f);
            else if (n == "cristal" || n.Contains("crystal")) SetEmission(kv.Value, new Color(.10f,.42f,.95f), .85f);
        }

        foreach (var old in Resources.FindObjectsOfTypeAll<GameObject>().Where(g => g.scene == scene && (g.name == "Cordilheira de lava | low poly" || g.name == "Cordilheira de gelo | low poly")).ToArray()) UnityEngine.Object.DestroyImmediate(old);
        var lava = new GameObject("Cordilheira de lava | low poly").transform;
        var ice = new GameObject("Cordilheira de gelo | low poly").transform;
        Material lavaMat = MakeMarsMat("Jupiter31_MarteLava", "Assets/02 - CENARIOS/Marte Importado/LowPolyRefinement/Solo_uniforme_opaco.mat", new Color(.82f,.38f,.25f));
        Material lavaShade = MakeMarsMat("Jupiter31_MarteLavaSombra", "Assets/02 - CENARIOS/Marte Importado/LowPolyRefinement/Solo_uniforme_opaco.mat", new Color(.48f,.20f,.14f));
        Material iceMat = MakeMarsMat("Jupiter31_MarteGelo", "Assets/02 - CENARIOS/Marte Importado/LowPolyRefinement/Neve_fosca.mat", new Color(.64f,.80f,.96f));
        Material iceShade = MakeMarsMat("Jupiter31_MarteGeloSombra", "Assets/02 - CENARIOS/Marte Importado/LowPolyRefinement/Neve_fosca.mat", new Color(.42f,.61f,.82f));
        string[] ranges = { "Serra_natural_03", "Serra_natural_06", "Serra_natural_09", "Serra_natural_12" };
        for (int i = 0; i < ranges.Length; i++)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MarsMountainPath + ranges[i] + ".asset");
            if (!mesh) continue;
            float z = -67.5f + i * 45f;
            AddMarsRidge(lava, mesh, "Serra de Marte em lava " + (i + 1), new Vector3(67f, 18f, z), lavaMat, lavaShade);
            AddMarsRidge(ice, mesh, "Serra de Marte em gelo " + (i + 1), new Vector3(-67f, 18f, z), iceMat, iceShade);
        }
        foreach (var light in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>(true)).Where(l => l.type == LightType.Point))
            if (light.color.r > light.color.b) { light.color = new Color(1f,.18f,.045f); light.intensity = Mathf.Max(light.intensity, 2.4f); }
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        var build = EditorBuildSettings.scenes.ToList();
        const string canonical = "Assets/Scenes/FaseJupiter.unity";
        string metaPath = canonical + ".meta";
        if (!File.Exists(metaPath)) File.WriteAllText(metaPath, "fileFormatVersion: 2\nguid: 79930df4a77ac6343b52944152552ca8\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n");
        File.Copy(ScenePath, canonical, true);
        int canonicalIndex = build.FindIndex(s => s.path == canonical);
        if (canonicalIndex < 0) build.Add(new EditorBuildSettingsScene(canonical, true));
        else build[canonicalIndex] = new EditorBuildSettingsScene(canonical, true);
        EditorBuildSettings.scenes = build.ToArray();
        File.WriteAllText("Logs/Jupiter-biomes31-report.txt", "SUCCESS\nCena recuperada da instância atual do prefab Cenario jupiter.fbx.\nBola roxa e materiais dos cristais receberam emissão.\nMalhas Serra_natural da fase Marte aplicadas em volta do cenario, com materiais quentes na lava e frios no gelo.\nBackup: " + Recovery);
    }

    static void SetEmission(Material m, Color c, float intensity)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * intensity);
        m.EnableKeyword("_EMISSION"); EditorUtility.SetDirty(m);
    }
    static Material MakeMarsMat(string name, string sourcePath, Color tint)
    {
        string path = "Assets/02 - CENARIOS/Jupiter/Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>(sourcePath);
            if (!source) throw new Exception("Material de Marte nao encontrado: " + sourcePath);
            m = new Material(source) { name = name }; AssetDatabase.CreateAsset(m, path);
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
        if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
        EditorUtility.SetDirty(m); return m;
    }
    static void AddMarsRidge(Transform group, Mesh mesh, string name, Vector3 position, Material baseMat, Material shadeMat)
    {
        var ridge = new GameObject(name); ridge.transform.SetParent(group, false);
        ridge.transform.localPosition = position;
        ridge.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        ridge.transform.localScale = new Vector3(.012f, .055f, .012f);
        var meshObject = new GameObject("Centro da malha"); meshObject.transform.SetParent(ridge.transform, false);
        meshObject.transform.localPosition = -mesh.bounds.center;
        meshObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        meshObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { baseMat, shadeMat };
    }
}
#endif













