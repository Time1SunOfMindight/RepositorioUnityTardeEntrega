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

public static class VenusGeometry23
{
    [MenuItem("Tools/Venus 23/Detalhar geometria")] public static void Run() { var b = new System.Text.StringBuilder(); EditorSceneManager.SaveOpenScenes(); var setup = EditorSceneManager.GetSceneManagerSetup(); try { foreach (string n in new[] { "FaseVenus", "Venus_Fortaleza" }) { var s = EditorSceneManager.OpenScene("Assets/Scenes/" + (n == "FaseVenus" ? "" : "VenusInteriores/") + n + ".unity"); var all = s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray(); foreach (var t in all) { if (!t.gameObject.activeInHierarchy) continue; var r = t.GetComponent<MeshRenderer>(); if (n == "Venus_Fortaleza" && r && r.bounds.min.x < 39 && r.bounds.max.x > 29 && r.bounds.min.z < 51 && r.bounds.max.z > 41) b.AppendLine(t.name + " pos=" + t.position + " scale=" + t.lossyScale + " bounds=" + r.bounds + " collider=" + t.GetComponent<Collider>()); var d = t.GetComponent<VenusStructureDoor>(); if (d && d.destinationScene == "Venus_Usina") b.AppendLine("GATE " + d.liftGate.name + " forward=" + d.liftGate.forward + " up=" + d.liftGate.up + " parent=" + d.liftGate.parent + " doorforward=" + d.transform.forward); } } File.WriteAllText("VenusPolishBackups/Revision23/geometry.txt", b.ToString()); Debug.Log("VENUS23 GEOMETRY OK"); } finally { EditorSceneManager.RestoreSceneManagerSetup(setup); } }
}
