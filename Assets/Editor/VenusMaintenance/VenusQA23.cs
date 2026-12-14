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
public static class VenusQA23
{
    static IEnumerator routine; static readonly System.Text.StringBuilder report = new System.Text.StringBuilder();
    static VenusQA23() { EditorApplication.update += Tick; }
    [MenuItem("Tools/Venus 23/Testar revisao")]
    static void Begin() { if (EditorApplication.isPlayingOrWillChangePlaymode) return; EditorSceneManager.SaveOpenScenes(); SessionState.SetBool("VenusQA23", true); EditorSceneManager.OpenScene("Assets/Scenes/VenusInteriores/Venus_Fortaleza.unity"); EditorApplication.isPlaying = true; }
    static void Tick() { if (!SessionState.GetBool("VenusQA23", false) || !EditorApplication.isPlaying || Time.timeSinceLevelLoad < 4) return; try { routine ??= Test(); if (!routine.MoveNext()) Finish("PASSOU"); } catch (Exception e) { Finish("FALHOU: " + e); } }
    static void Finish(string text) { report.AppendLine(text); File.WriteAllText("VenusPolishBackups/Revision23/qa.txt", report.ToString()); Debug.Log("VENUS23 QA: " + text); SessionState.SetBool("VenusQA23", false); routine = null; EditorApplication.isPlaying = false; }
    static void Check(bool b, string text) { if (!b) throw new Exception(text); report.AppendLine("OK: " + text); }
    static void Stand(StarterAssets.ThirdPersonController player, Vector3 point, Vector3 face) { var cc = player.GetComponent<CharacterController>(); bool enabled = cc.enabled; cc.enabled = false; player.transform.position = point; player.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(face - point, Vector3.up)); cc.enabled = enabled; player.ResetInteractionLocomotion(); Physics.SyncTransforms(); }
    static IEnumerator Test()
    {
        var player = UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>(); Check(player, "Jogador encontrado"); VenusJourneyState.CollectTorch();
        var puzzles = UnityEngine.Object.FindObjectsByType<VenusSecretPassage>().OrderBy(p => p.transform.position.z).ToArray(); Check(puzzles.Length == 2, "Somente dois puzzles ativos"); Check(puzzles[0].order.SequenceEqual(new[] { 1, 0, 2 }) && puzzles[1].order.SequenceEqual(new[] { 0, 2, 1 }), "Ordens 2-1-3 e 1-3-2");
        var traps = UnityEngine.Object.FindObjectsByType<VenusMechanicalTrap>(); Check(traps.Count(t => t.kind == VenusMechanicalTrap.Kind.Pendulum) == 3, "Tres machados ativos"); Check(traps.Count(t => t.kind == VenusMechanicalTrap.Kind.Arrows) == 5, "Cinco mecanismos de flechas"); Check(traps.Count(t => t.kind == VenusMechanicalTrap.Kind.Spikes) == 5, "Cinco conjuntos de espinhos");
        foreach (var point in new[] { new Vector3(32, 2, 44), new Vector3(36, 2, 44), new Vector3(36, 2, 48), new Vector3(40, 2, 48) }) { Check(Physics.Raycast(point, Vector3.down, out var floor, 3, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(floor.point.y) < .03f, "Piso nivelado " + point); }
        for (int k = 0; k < 2; k++)
        {
            var p = puzzles[k]; int wrong = p.order[1]; Vector3 goal = p.heatSeals[wrong].position; Stand(player, new Vector3(goal.x, 0, goal.z) - p.transform.forward * .65f, goal); yield return null; yield return null; Check(p.TryHeatSeal(wrong), "Tentativa errada aceita para animacao"); float start = Time.time; while (Time.time < start + 2) yield return null; Check(p.Progress == 0 && !p.IsOpen, "Ordem errada reinicia puzzle " + k);
            for (int j = 0; j < 3; j++) { int index = p.order[j]; goal = p.heatSeals[index].position; Stand(player, new Vector3(goal.x, 0, goal.z) - p.transform.forward * .65f, goal); yield return null; yield return null; Check(p.TryHeatSeal(index), "Vela " + (index + 1) + " iniciou"); Check(!player.enabled, "Movimento bloqueado ao acender"); start = Time.time; while (Time.time < start + 1) yield return null; Check(p.burning[index].activeSelf, "Chama acendeu durante contato"); var rig = player.GetComponentInChildren<Animator>(); var hand = rig.GetBoneTransform(HumanBodyBones.RightHand); var torch = hand.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Wooden Torch - Quaternius - mao direita"); Check(torch, "Tocha equipada na mao direita"); Check(Vector3.Distance(torch.TransformPoint(VenusTorchContact23.GripLocal(torch.gameObject)), VenusTorchContact23.Palm(hand, rig)) < .025f, "Cabo encaixado na palma"); var flamePoint = torch.Find("Fogo - chamas"); Check(flamePoint && Vector3.Distance(flamePoint.position, goal) < .22f, "Chama da tocha encostou no pavio"); while (Time.time < start + 2) yield return null; Check(player.enabled, "Controle restaurado"); if (j < 2) Check(!p.IsOpen, "Parede aguarda sequencia completa"); }
            float fallStart = Time.time; while (Time.time < fallStart + 1.6f) yield return null; Check(p.IsOpen && !p.panel.gameObject.activeSelf, "Parede caiu e liberou passagem " + k);
        }
        var hud = PlayerStatusHUD.Instance; Check(hud, "Vida encontrada"); var images = hud.GetComponentsInChildren<UnityEngine.UI.Image>(true).Where(i => i.name == "Preenchimento").ToArray(); Check(images.Length == 1, "Uma unica barra de vida"); float before = hud.Health; hud.TakeDamage(25); yield return null; Check(hud.Health == before - 25, "Dano reduz a vida da barra unica"); hud.Heal(25);
        report.AppendLine("Testes concluidos sem salvar estado de jogo.");
    }
}
