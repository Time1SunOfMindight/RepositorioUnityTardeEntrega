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


public static class BuildRetry60
{
    [UnityEditor.MenuItem("Tools/Build/Retomar build validada")]
    static void Run() { const string b = "VenusPolishBackups/Lobby55/"; if (!File.Exists(b + "gameplay.verified.txt") || !File.Exists(b + "cinematic.verified.txt")) { Debug.Log("Execute as verificações de gameplay e cinemática antes de retomar a build."); return; } if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode || System.IO.File.Exists(b + "retry60.started.txt")) return; System.IO.File.WriteAllText(b + "retry60.started.txt", DateTime.Now.ToString("O")); if (System.IO.File.Exists(b + "build.report.txt")) System.IO.File.Move(b + "build.report.txt", b + "build.failed-first.txt"); UnityEditor.SessionState.SetBool("Build59.running", false); typeof(ReleaseBuild59).GetMethod("Run", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null); }
}
