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

public static class VenusRevision23
{
    [MenuItem("Tools/Venus 23/Inspecionar")]
    public static void Survey()
    {
        EditorSceneManager.SaveOpenScenes(); var setup = EditorSceneManager.GetSceneManagerSetup(); var b = new System.Text.StringBuilder();
        try
        {
            foreach (var path in new[] { "Assets/Scenes/FaseVenus.unity", "Assets/Scenes/VenusInteriores/Venus_Fortaleza.unity" })
            {
                var s = EditorSceneManager.OpenScene(path); b.AppendLine(path); var all = s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
                foreach (var t in all)
                {
                    var secret = t.GetComponent<VenusSecretPassage>(); var door = t.GetComponent<VenusStructureDoor>(); var trap = t.GetComponent<VenusMechanicalTrap>(); if (secret) { b.AppendLine("PUZZLE " + t.name + " active=" + t.gameObject.activeInHierarchy + " pos=" + t.position + " panel=" + secret.panel.position + " parent=" + t.parent); foreach (var h in secret.heatSeals) b.AppendLine("SEAL " + h.name + " " + h.position); }
                    if (door) b.AppendLine("DOOR " + t.name + " dest=" + door.destinationScene + " pos=" + t.position + " rotation=" + t.eulerAngles + " gate=" + (door.liftGate ? door.liftGate.position.ToString() : "null") + " walk=" + (door.walkingEntrance ? door.walkingEntrance.position.ToString() : "null"));
                    if (trap && t.gameObject.activeInHierarchy) b.AppendLine("TRAP " + t.name + " " + trap.kind + " pos=" + t.position);
                    if (s.name == "Venus_Fortaleza" && t.gameObject.activeInHierarchy && (t.name.ToLower().Contains("piso") || t.name.ToLower().Contains("floor") || t.name.ToLower().Contains("chao"))) { var r = t.GetComponent<Renderer>(); if (r) b.AppendLine("FLOOR " + t.name + " pos=" + t.position + " bounds=" + r.bounds); }
                }
            }
            Directory.CreateDirectory("VenusPolishBackups/Revision23"); File.WriteAllText("VenusPolishBackups/Revision23/survey.txt", b.ToString()); Debug.Log("VENUS23 SURVEY OK");
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }
}
