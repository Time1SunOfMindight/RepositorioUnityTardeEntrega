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

public static class VenusGeometryFinish23
{
    [MenuItem("Tools/Venus 23/Validar geometria final")]
    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return; EditorSceneManager.SaveOpenScenes(); var s = EditorSceneManager.OpenScene("Assets/Scenes/VenusInteriores/Venus_Fortaleza.unity"); var all = s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray(); var group = all.Single(t => t.name == "Reforcos de armadilhas 23"); var extra = group.GetComponentsInChildren<VenusMechanicalTrap>(); var axes = extra.Where(t => t.kind == VenusMechanicalTrap.Kind.Pendulum).OrderBy(t => t.transform.position.z).ToArray(); axes[0].transform.position = new Vector3(14, 0, 54); axes[1].transform.position = new Vector3(30, 0, 54); var spikes = extra.Where(t => t.kind == VenusMechanicalTrap.Kind.Spikes && t.transform.position.x > 0).OrderBy(t => t.transform.position.z).ToArray(); spikes[0].transform.position = new Vector3(14, 0, 28); spikes[1].transform.position = new Vector3(10, 0, 62);
        foreach (var label in all.Select(t => t.GetComponent<TextMesh>()).Where(t => t && t.name == "Numero da vela")) { label.characterSize = .04f; EditorUtility.SetDirty(label); }
        Physics.SyncTransforms(); var report = new System.Text.StringBuilder(); foreach (var trap in extra) { if (!Physics.Raycast(trap.transform.position + Vector3.up * .5f, Vector3.down, out var hit, 1, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y) > .04f) throw new Exception("Armadilha fora do piso: " + trap.name + " " + trap.transform.position); report.AppendLine("Piso OK: " + trap.kind + " " + trap.transform.position); }
        foreach (var puzzle in all.Select(t => t.GetComponent<VenusSecretPassage>()).Where(t => t && t.gameObject.activeInHierarchy)) foreach (var seal in puzzle.heatSeals) { var origin = seal.position - puzzle.transform.forward * .25f; if (!Physics.Raycast(origin, puzzle.transform.forward, out var hit, 2, ~0, QueryTriggerInteraction.Ignore)) throw new Exception("Parede atras da vela sem colisao"); report.AppendLine("Colisao atras da vela OK: " + hit.collider.name); }
        string path = "Assets/03 - SISTEMA/Scripts/Venus/VenusSecretPassage.cs"; string source = File.ReadAllText(path); source = source.Replace("Quaternion.Euler(0,0,18)", "Quaternion.Euler(35,0,0)"); source = source.Replace("panel.localPosition=closed+slide*fall*fall;", "panel.localPosition=closed+slide*fall*fall+Vector3.right*Mathf.Sin(opening*90)*.035f*(1-opening);"); File.WriteAllText(path, source); EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s); File.WriteAllText("VenusPolishBackups/Revision23/geometry-validation.txt", report.ToString()); Debug.Log("VENUS23 GEOMETRIA FINAL OK"); AssetDatabase.Refresh();
    }
}
