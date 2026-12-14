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

[UnityEditor.InitializeOnLoad]
public static class ReleaseBuild59
{
    const string B = "VenusPolishBackups/Lobby55/"; static ReleaseBuild59() { UnityEditor.EditorApplication.delayCall += Run; }
    static void Run()
    {
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode || System.IO.File.Exists(B + "build.report.txt") || UnityEditor.SessionState.GetBool("Build59.running", false)) return; if (!System.IO.File.Exists(B + "gameplay.verified.txt") || !System.IO.File.Exists(B + "cinematic.verified.txt")) return; var validation = System.IO.File.ReadAllText(B + "gameplay.verified.txt") + System.IO.File.ReadAllText(B + "cinematic.verified.txt"); if (validation.Contains("=False")) throw new Exception("Validacao pendente antes da build"); string p = "Assets/VenusFinalPass22.cs", s = System.IO.File.ReadAllText(p); if (!System.IO.File.Exists(B + "cleanup.done")) { System.IO.File.WriteAllText(B + "master-before-cleanup.txt", s); foreach (string name in new[] { "LobbySurvey55", "LobbyInstall55", "LobbyFix56", "LobbyQA57", "GameplayQA58" }) { int at = s.IndexOf("public static class " + name); if (at < 0) continue; int a = s.LastIndexOf("\n#if UNITY_EDITOR", at), end = s.IndexOf("\n#endif", at); if (a < 0 || end < 0) throw new Exception("Bloco temporario nao localizado: " + name); s = s.Remove(a, end + "\n#endif".Length - a); } System.IO.File.WriteAllText(p, s); System.IO.File.WriteAllText(B + "cleanup.done", "Testes temporarios removidos. Legendas e movimento preservados."); UnityEditor.AssetDatabase.Refresh(); return; }
        UnityEditor.SessionState.SetBool("Build59.running", true); string folder = System.IO.Path.GetFullPath("jogo/Build_2026-11-27_Windows64"); System.IO.Directory.CreateDirectory(folder); System.IO.File.WriteAllText(B + "build.started.txt", DateTime.Now.ToString("O") + " " + folder); string product = UnityEditor.PlayerSettings.productName; try { UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes(); UnityEditor.PlayerSettings.productName = "Sun of Midnight"; UnityEditor.AssetDatabase.SaveAssets(); var options = new UnityEditor.BuildPlayerOptions { scenes = UnityEditor.EditorBuildSettings.scenes.Where(scene => scene.enabled && System.IO.File.Exists(scene.path)).Select(scene => scene.path).ToArray(), locationPathName = System.IO.Path.Combine(folder, "SunOfMidnight.exe"), target = UnityEditor.BuildTarget.StandaloneWindows64, options = UnityEditor.BuildOptions.CompressWithLz4HC }; var report = UnityEditor.BuildPipeline.BuildPlayer(options); var text = new System.Text.StringBuilder(); text.AppendLine("Resultado: " + report.summary.result); text.AppendLine("Executavel: " + options.locationPathName); text.AppendLine("Cenas: " + options.scenes.Length); text.AppendLine("Tamanho: " + report.summary.totalSize + " bytes"); text.AppendLine("Tempo: " + report.summary.totalTime); text.AppendLine("Erros: " + report.summary.totalErrors); foreach (var step in report.steps) foreach (var message in step.messages) if (message.type == LogType.Error || message.type == LogType.Exception) text.AppendLine(message.content); System.IO.File.WriteAllText(B + "build.report.txt", text.ToString()); if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded) System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "LEIA-ME.txt"), "Abra SunOfMidnight.exe. Mantenha a pasta SunOfMidnight_Data e as DLLs junto do executavel.\nAbertura do lobby: 60 segundos, com legendas. Espaco/Esc para pular.\nWASD: movimento. E: interagir. B: inventario. Esc: menu.\n"); } catch (Exception ex) { System.IO.File.WriteAllText(B + "build.report.txt", ex.ToString()); Debug.LogException(ex); } finally { UnityEditor.PlayerSettings.productName = product; UnityEditor.SessionState.SetBool("Build59.running", false); UnityEditor.AssetDatabase.SaveAssets(); }
    }
}
