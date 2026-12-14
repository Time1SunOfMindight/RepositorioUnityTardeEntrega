#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad]
public static class VenusDeployment21
{
    const string W = "C:/Users/49958944898/Documents/Codex/2026-11-19/new-chat/work/";
    static VenusDeployment21() { EditorApplication.update += Apply; }
    static void Apply() { if (!File.Exists(W + "install-21.request") || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return; File.Delete(W + "install-21.request"); try { var rows = File.ReadAllLines(W + "venus-install21.manifest"); foreach (var row in rows) { var item = row.Split('|'); if (item.Length != 2 || !item[0].StartsWith("Assets/") || !item[0].EndsWith(".cs") || item[0].Contains("..")) throw new Exception("Invalid manifest"); } foreach (var row in rows) { var item = row.Split('|'); Directory.CreateDirectory(Path.GetDirectoryName(item[0])); Directory.CreateDirectory("VenusPolishBackups/Gameplay21/Scripts"); string backup = "VenusPolishBackups/Gameplay21/Scripts/" + Path.GetFileName(item[0]); if (File.Exists(item[0]) && !File.Exists(backup)) File.Copy(item[0], backup); File.WriteAllText(item[0], Encoding.UTF8.GetString(Convert.FromBase64String(item[1])), new UTF8Encoding(false)); } File.WriteAllText(W + "install-21.done", "Applied"); AssetDatabase.Refresh(); } catch (Exception e) { File.WriteAllText(W + "install-21.error", e.ToString()); Debug.LogException(e); } }
}
#endif
