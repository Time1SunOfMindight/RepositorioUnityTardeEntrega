using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class LobbyFinalPolish
{
    const string Work = "C:/Users/49958944898/Documents/Codex/2026-11-13/referenced-chatgpt-conversation-this-is-an/work/";
    const string Request = Work + "final-polish.request";
    const string Report = Work + "final-polish.report";
    const string Outliner = "Assets/03 - SISTEMA/Outliner/";
    const int OutlineLayer = 8;

    static LobbyFinalPolish() => EditorApplication.delayCall += RunWhenReady;

    static void RunWhenReady()
    {
        if (!File.Exists(Request)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall += RunWhenReady;
            return;
        }
        try
        {
            File.Delete(Request);
            InstallOutliner();
            FixMenuIcon();
            FixLobby();
            AssetDatabase.SaveAssets();
            File.WriteAllText(Report, "OK\nAura antiga removida\nEmblema Boss alinhado\nTerra opaca azul-esverdeada\nÍcone do Sol removido das configurações\nOutliner URP instalado e aplicado ao personagem\n");
            Debug.Log("LobbyFinalPolish: concluído.");
        }
        catch (Exception exception)
        {
            File.WriteAllText(Report, "FALHA\n" + exception);
            Debug.LogException(exception);
        }
    }

    static void InstallOutliner()
    {
        var silhouette = CreateMaterial("Mat_Silhouette.mat", "Hidden/OutlineSilhouette");
        var hardOutline = CreateMaterial("Mat_HardOutline.mat", "Custom/HardOutline");
        hardOutline.SetColor("_OutlineColor", new Color(1f, .79f, .34f, 1f));
        hardOutline.SetFloat("_Thickness", 1.15f);
        EditorUtility.SetDirty(hardOutline);

        ConfigureRenderer("Assets/03 - SISTEMA/Settings/PC_Renderer.asset", silhouette, hardOutline);
        ConfigureRenderer("Assets/03 - SISTEMA/Settings/Mobile_Renderer.asset", silhouette, hardOutline);
    }

    static Material CreateMaterial(string name, string shaderName)
    {
        string path = Outliner + name;
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        var shader = Shader.Find(shaderName);
        if (shader == null) throw new InvalidOperationException("Shader do contorno não encontrado: " + shaderName);
        material = new Material(shader) { name = Path.GetFileNameWithoutExtension(name) };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static void ConfigureRenderer(string path, Material silhouette, Material hardOutline)
    {
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
        if (renderer == null) throw new InvalidOperationException("Renderer URP não encontrado: " + path);
        var feature = renderer.rendererFeatures.OfType<OutlineFeature>().FirstOrDefault();
        if (feature == null)
        {
            feature = ScriptableObject.CreateInstance<OutlineFeature>();
            feature.name = "Outliner do personagem";
            AssetDatabase.AddObjectToAsset(feature, renderer);
            renderer.rendererFeatures.Add(feature);
        }
        feature.settings.LayerMask = 1 << OutlineLayer;
        feature.settings.SilhouetteMaterial = silhouette;
        feature.settings.OutlineMaterial = hardOutline;
        feature.SetActive(true);
        feature.Create();
        EditorUtility.SetDirty(feature);
        EditorUtility.SetDirty(renderer);
    }

    static void FixMenuIcon()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/menu.unity", OpenSceneMode.Single);
        foreach (var transform in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).Where(t => t.name == "Sol dourado").ToArray())
            UnityEngine.Object.DestroyImmediate(transform.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void FixLobby()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity", OpenSceneMode.Single);
        var all = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        var player = all.Select(t => t.gameObject).FirstOrDefault(g => g.GetComponent<ExternalSolarAura>() != null);
        if (player != null)
        {
            foreach (var t in player.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Contorno /", StringComparison.Ordinal) || t.name.StartsWith("Aura externa", StringComparison.Ordinal)).ToArray())
                UnityEngine.Object.DestroyImmediate(t.gameObject);
            UnityEngine.Object.DestroyImmediate(player.GetComponent<ExternalSolarAura>());
            foreach (var t in player.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = OutlineLayer;
        }

        CopyEmblemLayout(Find(all, "Emblema / Marte"), Find(all, "Emblema / Boss"));
        FixEarthPortal(Find(all, "PortalTerra"));
        foreach (var camera in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Camera>(true)))
        {
            var data = camera.GetComponent<UniversalAdditionalCameraData>();
            if (data != null) data.renderPostProcessing = true;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static Transform Find(Transform[] all, string name) => all.FirstOrDefault(t => t.name == name);

    static void CopyEmblemLayout(Transform source, Transform destination)
    {
        if (source == null || destination == null) throw new InvalidOperationException("Emblema de Marte ou Boss não encontrado.");
        foreach (string part in new[] { "Medalhão de pedra", "Aro de bronze", "Filete dourado", "Planeta" })
        {
            var from = source.Find(part); var to = destination.Find(part);
            if (from == null || to == null) throw new InvalidOperationException("Parte ausente no emblema: " + part);
            to.localPosition = from.localPosition;
            to.localRotation = from.localRotation;
            to.localScale = from.localScale;
        }
    }

    static void FixEarthPortal(Transform portal)
    {
        var disc = portal == null ? null : portal.Find("parte de dentro do portal/pDisc2");
        var renderer = disc == null ? null : disc.GetComponent<Renderer>();
        if (renderer == null) throw new InvalidOperationException("Núcleo do portal da Terra não encontrado.");
        const string materialPath = "Assets/02 - CENARIOS/LobbyPolish/Refresh/Terra azul-esverdeada opaca.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            var original = renderer.sharedMaterial;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            material = new Material(shader) { name = "Terra azul-esverdeada opaca" };
            var texture = original != null ? (original.GetTexture("_BaseMap") ?? original.mainTexture) : null;
            if (texture != null) material.SetTexture("_BaseMap", texture);
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.SetColor("_BaseColor", new Color(.14f, .66f, .60f, 1f));
        material.SetColor("_EmissionColor", new Color(.018f, .23f, .20f, 1f));
        material.EnableKeyword("_EMISSION");
        material.SetFloat("_Surface", 0f);
        material.SetFloat("_ZWrite", 1f);
        renderer.sharedMaterial = material;
        var scroll = disc.GetComponent<SoTextura>();
        if (scroll != null) scroll.enabled = true;
        EditorUtility.SetDirty(material);
        EditorUtility.SetDirty(renderer);
    }
}
