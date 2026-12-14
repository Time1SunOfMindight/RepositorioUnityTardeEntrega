using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class VenusMayaColors
{
    [MenuItem("Tools/Venus/Aplicar cores dos materiais Maya")]
    public static void Apply()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.name != "FaseVenus") throw new InvalidOperationException("Abra FaseVenus.");
        var root = scene.GetRootGameObjects().Single(g => g.name == "Torres atualizadas");
        const string folder = "Assets/02 - CENARIOS/Venus/TorresAtualizadas/MateriaisMaya";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/02 - CENARIOS/Venus/TorresAtualizadas", "MateriaisMaya");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) throw new InvalidOperationException("Shader URP Lit indisponivel.");
        int changed = 0;
        foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
        {
            bool central = renderer.transform.IsChildOf(root.transform.Find("Torre central - novo modelo"));
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (!materials[i]) continue;
                string sourceName = materials[i].name.Replace(" (Instance)", "");
                string key = (central ? "Central_" : "Venus_") + sourceName;
                string path = folder + "/" + key + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!material) { material = new Material(shader); material.name = key; AssetDatabase.CreateAsset(material, path); }
                Undo.RecordObject(material, "Aplicar cores Maya");
                material.shader = shader;
                bool red = !central && sourceName.Contains("lambert1");
                // Values read from the supplied Maya scene. Texture-driven black
                // values remain a plain base until the missing PNGs are supplied.
                Color linearColor = red ? new Color(.755952358f, 0f, 0f, 1f) : Color.black;
                material.SetColor("_BaseColor", linearColor.gamma);
                material.SetFloat("_Metallic", 0f);
                material.SetFloat("_Smoothness", 0f);
                material.SetTexture("_BaseMap", null);
                if (red)
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", new Color(.178571433f, .178571433f, .178571433f));
                }
                else { material.DisableKeyword("_EMISSION"); material.SetColor("_EmissionColor", Color.black); }
                EditorUtility.SetDirty(material);
                materials[i] = material;
                changed++;
            }
            Undo.RecordObject(renderer, "Aplicar cores Maya");
            renderer.sharedMaterials = materials;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = root;
        Debug.Log("Cores Maya aplicadas: " + changed + " materiais na cena. Cores de mapas ausentes aguardam os PNGs originais.");
    }
}
