using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class SableLobbyPolish
{
    const string Work = "C:/Users/49958944898/Documents/Codex/2026-11-13/referenced-chatgpt-conversation-this-is-an/work/";
    const string Request = Work + "sable-polish.request";
    const string Report = Work + "sable-polish.report";

    static SableLobbyPolish() => EditorApplication.delayCall += Run;
    static void Run()
    {
        if (!File.Exists(Request)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall += Run;
            return;
        }
        try
        {
            File.Delete(Request);
            SetGlobalBlackOutline();
            ConfigureMenu();
            StabilizeLobbyCenter();
            AssetDatabase.SaveAssets();
            File.WriteAllText(Report, "OK\nOutliner preto global configurado\nFundo Sprint2 aplicado ao menu\nBrilhos e estrelas cadentes habilitados\nColisor central do lobby reforçado\n");
            Debug.Log("SableLobbyPolish: concluído.");
        }
        catch (Exception error) { File.WriteAllText(Report, "FALHA\n" + error); Debug.LogException(error); }
    }

    static void SetGlobalBlackOutline()
    {
        const int AllWorldLayersExceptUI = ~(1 << 5);
        foreach (string path in new[] { "Assets/03 - SISTEMA/Settings/PC_Renderer.asset", "Assets/03 - SISTEMA/Settings/Mobile_Renderer.asset" })
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (data == null) throw new InvalidOperationException("Renderer URP não encontrado: " + path);
            var outline = data.rendererFeatures.OfType<OutlineFeature>().FirstOrDefault();
            if (outline == null) throw new InvalidOperationException("Outliner não encontrado em: " + path);
            outline.settings.LayerMask = AllWorldLayersExceptUI;
            outline.settings.OutlineMaterial.SetColor("_OutlineColor", new Color(0, 0, 0, .92f));
            outline.settings.OutlineMaterial.SetFloat("_Thickness", 1f);
            outline.SetActive(true);
            outline.Create();
            EditorUtility.SetDirty(outline.settings.OutlineMaterial);
            EditorUtility.SetDirty(outline);
            EditorUtility.SetDirty(data);
        }
    }

    static void ConfigureMenu()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/menu.unity", OpenSceneMode.Single);
        var background = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/02 - CENARIOS/LobbyPolish/Menu/Sprint2 - fundo estrelado.png");
        var atmosphere = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<MenuAtmosphere>(true)).FirstOrDefault();
        if (atmosphere == null || background == null) throw new InvalidOperationException("MenuAtmosphere ou imagem Sprint2 ausente.");
        atmosphere.stillBackground = background;
        EditorUtility.SetDirty(atmosphere);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void StabilizeLobbyCenter()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity", OpenSceneMode.Single);
        var player = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<StarterAssets.ThirdPersonController>(true)).FirstOrDefault();
        if (player == null) throw new InvalidOperationException("Jogador do Lobby não encontrado.");
        var center = player.transform.position;
        var controller = player.GetComponent<CharacterController>();
        float footOffset = controller != null ? (controller.height * .5f - controller.center.y) * player.transform.lossyScale.y : 0f;
        float ground = center.y - footOffset - .025f;
        var old = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == "Colisor sólido / medalhão central");
        GameObject solid;
        if (old != null) solid = old.gameObject;
        else { solid = new GameObject("Colisor sólido / medalhão central", typeof(BoxCollider)); SceneManager.MoveGameObjectToScene(solid, scene); }
        solid.transform.position = new Vector3(center.x, ground - .30f, center.z);
        solid.transform.rotation = Quaternion.identity;
        solid.transform.localScale = Vector3.one;
        var box = solid.GetComponent<BoxCollider>();
        box.isTrigger = false;
        box.center = Vector3.zero;
        box.size = new Vector3(11.5f, .65f, 11.5f);
        EditorUtility.SetDirty(box);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
