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

[InitializeOnLoad]
public static class VenusFinalPass22QA
{
    const string Folder = "VenusPolishBackups/Final22/";
    const string Phase = "Final22.QA.Phase";
    static readonly string[] Prefs = { "VenusLaboratorioConcluido", "VenusPuzzle19.Laboratorio", "VenusLaboratoryNoteStored" };
    static double since;
    static VenusFinalPass22QA() { EditorApplication.update += Tick; }
    [MenuItem("Tools/Finalizacao/4 - Testar cutscenes e colisoes")]
    static void Begin()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        EditorSceneManager.SaveOpenScenes();
        foreach (string key in Prefs) { SessionState.SetBool("Final22.Has." + key, PlayerPrefs.HasKey(key)); SessionState.SetInt("Final22.Value." + key, PlayerPrefs.GetInt(key)); }
        EditorSceneManager.OpenScene("Assets/Scenes/VenusInteriores/Venus_Laboratorio.unity");
        SessionState.SetString(Phase, "boot"); SessionState.SetFloat("Final22.QATime", 0);
        File.WriteAllText(Folder + "qa-progress.txt", "Iniciando Play no laboratorio");
        EditorApplication.isPlaying = true;
    }
    static void Check(bool valid, string message) { if (!valid) throw new Exception(message); }
    static T First<T>() where T : Component => UnityEngine.Object.FindAnyObjectByType<T>();
    static void Tick()
    {
        string phase = SessionState.GetString(Phase, ""); if (phase == "") return;
        if (!EditorApplication.isPlaying) return;
        try
        {
            var p = First<StarterAssets.ThirdPersonController>(); var r = First<VenusLabRiddle>();
            if (!p || !r) return;
            if (phase == "boot")
            {
                if (Time.timeSinceLevelLoad < 4) return;
                r.solved = r.loggedIn = r.noteStored = r.credentialsFound = true; r.collected = r.leverPulled = r.keyInserting = false;
                Check(r.useWhiteKeyLock && r.reward && r.keySocket && r.insertedKeyVisual, "Referencias da chave branca ausentes");
                var cc = p.GetComponent<CharacterController>(); cc.enabled = false;
                Vector3 stand = r.keySocket.position - r.keySocket.forward * 1.1f; stand.y = p.transform.position.y; p.transform.position = stand; cc.enabled = true;
                r.containmentDoor.localPosition += Vector3.right * 3.1f; Physics.SyncTransforms();
                Check(!r.InsertLaboratoryKey(), "Fechadura aceitou jogador sem chave");
                typeof(VenusFortressChest).GetProperty("HasLaboratoryKey").SetValue(null, true);
                Check(r.InsertLaboratoryKey(), "Chave branca valida recusada");
                Check(VenusFinalPass22.Busy && !p.enabled, "Cutscene da chave nao bloqueou movimento imediatamente");
                since = EditorApplication.timeSinceStartup; SessionState.SetString(Phase, "key");
                File.WriteAllText(Folder + "qa-progress.txt", "Sem chave: bloqueado; com chave: cutscene e bloqueio iniciados");
            }
            else if (phase == "key")
            {
                double elapsed = EditorApplication.timeSinceStartup - since;
                if (elapsed < 1.1) return;
                if (elapsed < 1.7) { Check(!p.enabled && VenusFinalPass22.Busy, "Movimento liberado durante insercao"); ScreenCapture.CaptureScreenshot(Path.GetFullPath(Folder + "chave-cutscene.png")); }
                if (elapsed < 3.3) return;
                Check(r.collected && r.leverPulled && VenusFortressChest.LaboratoryKeyInserted, "Procedimento nao concluiu");
                Check(!VenusFinalPass22.Busy && p.enabled, "Controle nao restaurado apos chave");
                Check(Vector3.Distance(r.insertedKeyVisual.transform.position, r.keySocket.position) < .1f, "Chave terminou fora da fechadura");
                var door = First<VenusStructureDoor>(); Check(door, "Porta de teste ausente");
                p.StartCoroutine(door.PreviewEntrance());
                Check(!p.enabled, "Animacao de porta nao bloqueou jogador");
                since = EditorApplication.timeSinceStartup; SessionState.SetString(Phase, "door");
                File.WriteAllText(Folder + "qa-progress.txt", "Insercao completa e controle restaurado; testando porta");
            }
            else if (phase == "door" && EditorApplication.timeSinceStartup - since > 3)
            {
                Check(p.enabled, "Preview da porta nao restaurou controle");
                var boundaries = GameObject.Find("Limites invisiveis Final22"); Check(boundaries && boundaries.GetComponentsInChildren<BoxCollider>().Length == 5, "Limites incompletos");
                Check(boundaries.GetComponentsInChildren<Renderer>().Length == 0, "Limites estao visiveis");
                Finish("PASSOU: sem chave bloqueado; chave branca inserida; jogador bloqueado durante cutscene; controle restaurado; porta bloqueia e restaura; 5 limites fisicos invisiveis.");
            }
        }
        catch (Exception e) { Finish("FALHA: " + e); }
    }
    static void Finish(string result)
    {
        File.WriteAllText(Folder + "qa-result.txt", result); Debug.Log(result);
        foreach (string key in Prefs) { if (SessionState.GetBool("Final22.Has." + key, false)) PlayerPrefs.SetInt(key, SessionState.GetInt("Final22.Value." + key, 0)); else PlayerPrefs.DeleteKey(key); }
        PlayerPrefs.Save();
        SessionState.SetString(Phase, ""); EditorApplication.isPlaying = false;
    }
    [MenuItem("Tools/Finalizacao/5 - Refinar superficies e conferir cenas")]
    static void Surfaces()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Encerre Play.");
        if (!File.Exists(Folder + "visual.done")) throw new Exception("Aplique visual primeiro.");
        const string folder = "Assets/Resources/Venus/Final22";
        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/MineralColor.asset");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/MineralNormal.asset");
        if (!albedo)
        {
            albedo = new Texture2D(128, 128, TextureFormat.RGBA32, true) { name = "Mineral - variacao sutil", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            normal = new Texture2D(128, 128, TextureFormat.RGBA32, true, true) { name = "Mineral - microrelevo", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
            {
                float h = Height(x, y), dx = Height(x + 1, y) - Height(x - 1, y), dy = Height(x, y + 1) - Height(x, y - 1);
                float v = .91f + .15f * h; albedo.SetPixel(x, y, new Color(v, v * .995f, v * .98f, 1));
                Vector3 n = new Vector3(-dx * 2, -dy * 2, 1).normalized; normal.SetPixel(x, y, new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, n.x * .5f + .5f));
            }
            albedo.Apply(); normal.Apply(); AssetDatabase.CreateAsset(albedo, folder + "/MineralColor.asset"); AssetDatabase.CreateAsset(normal, folder + "/MineralNormal.asset");
        }
        var setup = EditorSceneManager.GetSceneManagerSetup(); var report = new System.Text.StringBuilder();
        try
        {
            foreach (string name in new[] { "FaseVenus", "Venus_Mina", "Venus_Laboratorio", "Venus_Fortaleza", "Venus_Usina", "Venus_TorreCentral" })
            {
                string path = "Assets/Scenes/" + (name == "FaseVenus" ? "" : "VenusInteriores/") + name + ".unity";
                var scene = EditorSceneManager.OpenScene(path); var renderers = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(true)).Where(r => r.gameObject.activeInHierarchy).ToArray(); int changed = 0;
                foreach (var m in renderers.SelectMany(r => r.sharedMaterials).Where(m => m && AssetDatabase.GetAssetPath(m).StartsWith(folder)).Distinct())
                {
                    string tag = m.name.ToLowerInvariant(); bool mineral = tag.Contains("pedra") || tag.Contains("rocha") || tag.Contains("concreto") || tag.Contains("basalto") || tag.Contains("cantaria");
                    if (!mineral || m.shader.name != "Universal Render Pipeline/Lit" || m.GetTexture("_BaseMap")) continue;
                    m.SetTexture("_BaseMap", albedo); m.SetTextureScale("_BaseMap", new Vector2(3, 3)); m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", .28f); m.EnableKeyword("_NORMALMAP"); EditorUtility.SetDirty(m); changed++;
                }
                var walls = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == "Limites invisiveis Final22");
                Check(walls && walls.GetComponentsInChildren<BoxCollider>().Length == 5, "Limites ausentes: " + name);
                if (name == "Venus_Mina") Check(GameObject.Find("Parede de fundo - saida da teia Final22")?.GetComponent<BoxCollider>(), "Parede da teia sem colisao");
                if (name == "Venus_Fortaleza") Check(scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<VenusMechanicalTrap>()).Any(t => t.kind == VenusMechanicalTrap.Kind.Arrows && t.moving.Length == 7), "Flechas extras ausentes");
                report.AppendLine(name + ": limites OK; " + changed + " materiais minerais refinados; " + renderers.Length + " renderers ativos.");
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets(); File.WriteAllText(Folder + "scene-validation.txt", report.ToString()); Debug.Log("FINAL22 CENAS OK: " + report);
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }
    static float Height(int x, int y)
    {
        float u = Mathf.Repeat(x / 128f, 1), v = Mathf.Repeat(y / 128f, 1);
        float a = Mathf.Lerp(Mathf.PerlinNoise(u * 9, v * 9), Mathf.PerlinNoise((u - 1) * 9, v * 9), u);
        float b = Mathf.Lerp(Mathf.PerlinNoise(u * 9, (v - 1) * 9), Mathf.PerlinNoise((u - 1) * 9, (v - 1) * 9), u);
        return Mathf.Lerp(a, b, v);
    }
}
