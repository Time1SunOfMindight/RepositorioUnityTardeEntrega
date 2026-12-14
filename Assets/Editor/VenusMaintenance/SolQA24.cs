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
public static class SolQA24
{
    static IEnumerator run; static readonly System.Text.StringBuilder log = new System.Text.StringBuilder();
    static SolQA24() { EditorApplication.update += Tick; }
    static T[] All<T>(Scene s) where T : Component => s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();
    static void Check(bool value, string text) { if (!value) throw new Exception(text); log.AppendLine("OK: " + text); }
    [MenuItem("Tools/Sol 24/Validar todas as fases")]
    static void Validate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return; EditorSceneManager.SaveOpenScenes(); var setup = EditorSceneManager.GetSceneManagerSetup(); var b = new System.Text.StringBuilder(); try
        {
            var v = EditorSceneManager.OpenScene("Assets/Scenes/FaseVenus.unity"); var reference = All<StarterAssets.ThirdPersonController>(v).Single(p => p.gameObject.activeInHierarchy); var animator = reference.GetComponent<Animator>(); var avatar = animator.avatar; var controller = animator.runtimeAnimatorController; var meshes = reference.transform.Find("Sol_Modelagem").GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(r => r.sharedMesh).ToArray();
            foreach (var path in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }).Select(AssetDatabase.GUIDToAssetPath)) { var scene = EditorSceneManager.OpenScene(path); foreach (var p in All<MonoBehaviour>(scene).Where(c => c && (c.GetType().Name == "ThirdPersonController" || c.GetType().Name == "SolPortableController")).Select(c => c.gameObject).Distinct()) { var a = p.GetComponent<Animator>(); if (a.avatar != avatar || a.runtimeAnimatorController != controller || a.applyRootMotion) throw new Exception("Animacao diferente em " + scene.name); if (p.transform.localScale != Vector3.one) throw new Exception("Escala diferente em " + scene.name); if (p.GetComponents<GroundedFeet>().Any(f => f.enabled)) throw new Exception("IK antigo ativo em " + scene.name); var skins = p.transform.Find("Sol_Modelagem").GetComponentsInChildren<SkinnedMeshRenderer>(true); if (!skins.Select(r => r.sharedMesh).SequenceEqual(meshes) || skins.Any(r => r.bones.Any(bone => !bone || !bone.IsChildOf(p.transform)))) throw new Exception("Malha ou esqueleto diferente em " + scene.name); var cloth = p.GetComponent<SkirtLegClearance>(); if (!cloth || !cloth.skirt || !cloth.skirt.transform.IsChildOf(p.transform)) throw new Exception("Roupa sem referencia em " + scene.name); b.AppendLine(scene.name + ": modelo, escala, avatar, controller, esqueleto e roupa OK"); } }
            File.WriteAllText("VenusPolishBackups/Sol24/scenes-qa.txt", b.ToString()); Debug.Log("SOL24 FASES OK");
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }
    [MenuItem("Tools/Sol 24/Testar menu e abertura")]
    static void Begin() { if (EditorApplication.isPlayingOrWillChangePlaymode) return; EditorSceneManager.SaveOpenScenes(); SessionState.SetBool("SolQA24", true); EditorSceneManager.OpenScene("Assets/Scenes/menu.unity"); EditorApplication.isPlaying = true; }
    static void Tick() { if (!SessionState.GetBool("SolQA24", false) || !EditorApplication.isPlaying || Time.timeSinceLevelLoad < 1) return; try { run ??= Test(); if (!run.MoveNext()) Finish("PASSOU"); } catch (Exception e) { Finish("FALHOU: " + e); } }
    static void Finish(string result) { log.AppendLine(result); File.WriteAllText("VenusPolishBackups/Sol24/play-qa.txt", log.ToString()); Debug.Log("SOL24 PLAY " + result); SessionState.SetBool("SolQA24", false); run = null; EditorApplication.isPlaying = false; }
    static IEnumerator Test()
    {
        var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuController>(); Check(menu, "Menu inicial encontrado"); Check(menu.atmosphere.screen.texture && menu.atmosphere.screen.texture.width == 1600 && menu.atmosphere.screen.texture.height == 800, "Arte original do eclipse no menu"); Check(!menu.mainPanel.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t => t.text == "SUN OF MIDNIGHT"), "Titulo da imagem sem texto duplicado"); menu.settingsButton.onClick.Invoke(); yield return null; Check(menu.settingsPanel.activeSelf && !menu.mainPanel.activeSelf, "Configuracoes abrem"); menu.backButton.onClick.Invoke(); yield return null; Check(menu.mainPanel.activeSelf && !menu.settingsPanel.activeSelf, "Voltar restaura menu"); Check(menu.startButton.interactable, "Botao Iniciar ativo");
        float before = Time.realtimeSinceStartup; menu.startButton.onClick.Invoke(); while (SceneManager.GetActiveScene().name != "Lobby" && Time.realtimeSinceStartup - before < 12) yield return null; Check(SceneManager.GetActiveScene().name == "Lobby", "Iniciar abre Lobby"); while (!LobbyOpening.IsActive && Time.realtimeSinceStartup - before < 15) yield return null; Check(LobbyOpening.IsActive, "Abertura do lobby iniciou"); int walked = 0; float minimumHip = 100, maximumGroundError = 0; while (LobbyOpening.IsActive && Time.realtimeSinceStartup - before < 60) { var p = UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>(); if (p) { var a = p.GetComponent<Animator>(); if (a && a.GetFloat("Speed") > .5f && !p.enabled) { walked++; var hip = a.GetBoneTransform(HumanBodyBones.Hips); if (hip) minimumHip = Mathf.Min(minimumHip, hip.position.y - p.transform.position.y); float terrain = Terrain.activeTerrain ? Terrain.activeTerrain.SampleHeight(p.transform.position) + Terrain.activeTerrain.transform.position.y : p.transform.position.y; float support = SolLobbyWalk24.Support(p.transform.position, p.transform, terrain, p.transform.position.y + .1f); maximumGroundError = Mathf.Max(maximumGroundError, Mathf.Abs(p.transform.position.y - support)); } } yield return null; }
        Check(!LobbyOpening.IsActive, "Cutscene concluiu"); Check(walked > 30, "Caminhada normal executada na abertura"); Check(minimumHip > .55f, "Quadril permaneceu erguido durante caminhada"); Check(maximumGroundError < .16f, "Personagem acompanhou terreno e plataforma central"); var player = UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>(); Check(player && player.enabled && player.GetComponent<CharacterController>().enabled, "Controle do jogador restaurado"); log.AppendLine("Amostras de caminhada: " + walked + "; menor altura do quadril: " + minimumHip + "; erro maximo do apoio: " + maximumGroundError);
    }
}
