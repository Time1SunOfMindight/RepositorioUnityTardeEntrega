using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;

// Rebuild the validated project with the original graphics threading mode.
[InitializeOnLoad]
public static class BuildStability30
{
	const string B = "VenusPolishBackups/Nov30/Interaction/";
	static BuildStability30() { EditorApplication.delayCall += Run; }
	static void Run()
	{
		if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(B + "graphics-retry-started.txt") || !File.Exists(B + "verified-final.txt")) return;
		if (File.ReadAllText(B + "verified-final.txt").Contains("=False")) return;
		File.WriteAllText(B + "graphics-retry-started.txt", DateTime.Now.ToString("O"));
		PlayerSettings.graphicsJobs = true;
		AssetDatabase.SaveAssets();
		try
		{
			var options = new BuildPlayerOptions
			{
				scenes = EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).Select(s => s.path).ToArray(),
				target = BuildTarget.StandaloneWindows64,
				locationPathName = Path.GetFullPath("jogo/My project.exe"),
				options = BuildOptions.CompressWithLz4HC
			};
			var report = BuildPipeline.BuildPlayer(options);
			File.WriteAllText(B + "graphics-retry-result.txt", report.summary.result + "\nErrors=" + report.summary.totalErrors + "\nDuration=" + report.summary.totalTime + "\nExecutable=" + options.locationPathName);
		}
		catch (Exception error) { File.WriteAllText(B + "graphics-retry-result.txt", error.ToString()); Debug.LogException(error); }
	}
}
