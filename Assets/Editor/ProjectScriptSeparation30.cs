using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEditor;
[InitializeOnLoad]
public static class ProjectScriptSeparation30
{
	const string B = "VenusPolishBackups/Nov30/";
	static ProjectScriptSeparation30() { if (File.Exists(B + "separate.request")) EditorApplication.delayCall += Run; }
	static void Run()
	{
		if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(B + "separated.txt")) return;
		string path = "Assets/VenusFinalPass22.cs", source = File.ReadAllText(path).Replace("\r\n", "\n");
		Directory.CreateDirectory(B); File.WriteAllText(B + "master-before-separation.cs.txt", source);
		string header = source.Substring(0, source.IndexOf("[DefaultExecutionOrder"));
		Directory.CreateDirectory("Assets/Editor/VenusMaintenance"); Directory.CreateDirectory("Assets/Scripts/Venus"); Directory.CreateDirectory("Assets/Scripts/Lobby"); Directory.CreateDirectory("Assets/Scripts/UI");
		var report = new StringBuilder();
		foreach (Match block in Regex.Matches(source, @"(?ms)^#if UNITY_EDITOR\n(.*?)^#endif"))
		{
			string body = block.Groups[1].Value; var name = Regex.Match(body, @"public\s+(?:static\s+)?class\s+(\w+)"); if (!name.Success) continue;
			string target = "Assets/Editor/VenusMaintenance/" + name.Groups[1].Value + ".cs"; if (File.Exists(target)) throw new Exception(target + " already exists"); File.WriteAllText(target, header + body); report.AppendLine(target);
		}
		string runtime = Regex.Replace(source, @"(?ms)^#if UNITY_EDITOR\n.*?^#endif", ""); runtime = runtime.Substring(runtime.IndexOf("[DefaultExecutionOrder"));
		var classes = Regex.Matches(runtime, @"(?m)^(?:\[[^\r\n]+\]\s*)?public\s+(?:(?:static|sealed)\s+)?class\s+(\w+)"); if (classes.Count < 12) throw new Exception("Incomplete split " + classes.Count);
		string main = null;
		for (int i = 0; i < classes.Count; i++)
		{
			string name = classes[i].Groups[1].Value; int end = i + 1 < classes.Count ? classes[i + 1].Index : runtime.Length; string body = runtime.Substring(classes[i].Index, end - classes[i].Index).Trim();
			string folder = name.Contains("Lobby") || name.Contains("Stair") ? "Lobby" : name.Contains("Eclipse") || name.Contains("GoldFinish") || name.Contains("VisualUnification") ? "UI" : "Venus";
			if (name == "SolStairMotion55") { body = body.Replace("void LateUpdate() { var delta", "void LateUpdate() { return; var delta"); int a = body.IndexOf("public static float SpeedMultiplier("), z = body.IndexOf("    float Evaluate(", a); body = body.Substring(0, a) + "public static float SpeedMultiplier(Transform actor, Vector2 input) => 1f;\n" + body.Substring(z); }
			if (name == "VenusFinalPass22") { main = header + body + "\n"; continue; }
			string target = "Assets/Scripts/" + folder + "/" + name + ".cs"; if (File.Exists(target)) throw new Exception(target + " already exists"); File.WriteAllText(target, header + body + "\n"); report.AppendLine(target);
		}
		if (main == null) throw new Exception("Missing main script"); File.WriteAllText(path, main); File.WriteAllText(B + "separated.txt", report.ToString()); AssetDatabase.Refresh();
	}
}
