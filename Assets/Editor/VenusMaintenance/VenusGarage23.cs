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
public static class VenusGarage23
{
    const string P = "VenusPolishBackups/Revision23/"; static IEnumerator routine; static double since; static bool entered;
    static VenusGarage23() { EditorApplication.update += Tick; }
    static T[] All<T>(Scene s) where T : Component => s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();
    [MenuItem("Tools/Venus 23/Concluir entrada e acabamento")]
    static void Finish()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return; EditorSceneManager.SaveOpenScenes(); var setup = EditorSceneManager.GetSceneManagerSetup(); try
        {
            var hub = EditorSceneManager.OpenScene("Assets/Scenes/FaseVenus.unity"); var d = All<VenusStructureDoor>(hub).Single(x => x.destinationScene == "Venus_Usina"); var normal = Vector3.ProjectOnPlane(d.liftGate.forward, Vector3.up).normalized; float sign = Mathf.Sign(Vector3.Dot(d.transform.position - d.liftGate.position, normal)); var outside = normal * (sign == 0 ? 1 : sign); Vector3 center = d.liftGate.position; center.y = 5;
            if (d.passageVolume is BoxCollider box) { box.transform.SetPositionAndRotation(center + outside * 1.45f + Vector3.up * 1.2f, d.liftGate.rotation); box.center = Vector3.zero; Vector3 sc = box.transform.lossyScale; box.size = new Vector3(5.5f / Mathf.Abs(sc.x), 2.4f / Mathf.Abs(sc.y), 2.6f / Mathf.Abs(sc.z)); box.isTrigger = true; d.autoEnter = true; EditorUtility.SetDirty(box); }
            d.walkingEntrance.position = center - outside * 2.6f; EditorUtility.SetDirty(d); EditorSceneManager.MarkSceneDirty(hub); EditorSceneManager.SaveScene(hub);
            var fortress = EditorSceneManager.OpenScene("Assets/Scenes/VenusInteriores/Venus_Fortaleza.unity"); int colliders = 0; foreach (var puzzle in All<VenusSecretPassage>(fortress).Where(p => p.gameObject.activeInHierarchy))
            {
                foreach (var target in puzzle.heatSeals) { var frame = puzzle.transform.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("Selo termico") && Vector3.Distance(t.position, target.position) < .5f); if (frame) frame.SetParent(puzzle.panel, true); target.SetParent(puzzle.panel, true); }
                foreach (var c in puzzle.panel.GetComponentsInChildren<Collider>(true)) { c.enabled = true; c.isTrigger = false; colliders++; }
            }
            EditorSceneManager.MarkSceneDirty(fortress); EditorSceneManager.SaveScene(fortress); File.WriteAllText(P + "finish.txt", "Interacao da garagem centralizada no vao real; caminho alinha e cruza o portao; " + colliders + " colliders solidos nas paredes dos puzzles; casticais acompanham a queda.");
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }
    [MenuItem("Tools/Venus 23/Testar garagem")]
    static void Begin() { if (EditorApplication.isPlayingOrWillChangePlaymode) return; EditorSceneManager.SaveOpenScenes(); SessionState.SetBool("VenusGarageQA23", true); EditorSceneManager.OpenScene("Assets/Scenes/FaseVenus.unity"); EditorApplication.isPlaying = true; }
    static void Tick() { if (!SessionState.GetBool("VenusGarageQA23", false) || !EditorApplication.isPlaying || Time.timeSinceLevelLoad < 4) return; try { routine ??= Test(); if (!routine.MoveNext()) End("PASSOU: personagem alinhou ao vao, entrou na garagem antes da transicao, ficou bloqueado durante animacao e recuperou controle no preview."); } catch (Exception e) { End("FALHOU: " + e); } }
    static void End(string text) { File.WriteAllText(P + "garage-qa.txt", text); Debug.Log("VENUS23 GARAGEM " + text); SessionState.SetBool("VenusGarageQA23", false); routine = null; EditorApplication.isPlaying = false; }
    static IEnumerator Test()
    {
        var player = UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>(); var d = UnityEngine.Object.FindObjectsByType<VenusStructureDoor>().Single(x => x.destinationScene == "Venus_Usina"); var normal = Vector3.ProjectOnPlane(d.liftGate.forward, Vector3.up).normalized; Vector3 center = d.liftGate.position; center.y = 5; float sign = Mathf.Sign(Vector3.Dot(d.transform.position - center, normal)); var outside = normal * (sign == 0 ? 1 : sign); var cc = player.GetComponent<CharacterController>(); cc.enabled = false; player.transform.SetPositionAndRotation(center + outside * 2, Quaternion.LookRotation(-outside)); cc.enabled = true; player.ResetInteractionLocomotion(); yield return null; yield return null;
        if (!d.passageVolume.bounds.Contains(player.transform.position + Vector3.up * .9f)) throw new Exception("Area de interacao fora do portao");
        player.StartCoroutine(d.PreviewEntrance()); if (player.enabled) throw new Exception("Movimento nao bloqueado"); since = EditorApplication.timeSinceStartup; entered = false;
        while (EditorApplication.timeSinceStartup - since < 8) { float depth = Vector3.Dot(player.transform.position - center, outside); if (depth < -.8f) { entered = true; float lateral = Mathf.Abs(Vector3.Dot(player.transform.position - center, Vector3.Cross(Vector3.up, outside))); if (lateral > .08f) throw new Exception("Trajeto saiu do centro do portao"); } yield return null; }
        if (!entered) throw new Exception("Personagem nao entrou na garagem"); if (!player.enabled) throw new Exception("Controle nao restaurado");
    }
}
