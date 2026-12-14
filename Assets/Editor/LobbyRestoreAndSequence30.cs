using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class LobbyRestoreAndSequence30
{
	const string B = "VenusPolishBackups/Nov30/";
	static LobbyRestoreAndSequence30() { EditorApplication.delayCall += Apply; }
	static Material OriginalMaterial(string destination)
	{
		string path;
		switch (destination)
		{
			case "FaseVenus": path = "Assets/04 - PACOTES/G-spot_Lab/Magic Energy Seamless Textures Free Pack/Textures/MagicEnergy_Orange_02/Materials/TexturaVenus.mat"; break;
			case "FaseTerra2": path = "Assets/02 - CENARIOS/LobbyPolish/Refresh/Terra azul-esverdeada opaca.mat"; break;
			case "FaseMarte": path = "Assets/04 - PACOTES/G-spot_Lab/Magic Energy Seamless Textures Free Pack/Textures/MagicEnergy_Dark_01/Materials/MarteTextura.mat"; break;
			case "FaseJupiter": path = "Assets/04 - PACOTES/G-spot_Lab/Magic Energy Seamless Textures Free Pack/Textures/MagicEnergy_Dark_01/Materials/3557558a-81f8-4f6f-b155-fd13600bd3db.mat"; break;
			case "FaseUrano": path = "Assets/04 - PACOTES/G-spot_Lab/Magic Energy Seamless Textures Free Pack/Textures/MagicEnergy_Dark_01/Materials/e9a7be33-414c-4f17-b596-f36b99baca55.mat"; break;
			default: path = "Assets/04 - PACOTES/G-spot_Lab/Magic Energy Seamless Textures Free Pack/Textures/MagicEnergy_Dark_01/Materials/MagicEnergy_Dark_01_Displacement.mat"; break;
		}
		var material = AssetDatabase.LoadAssetAtPath<Material>(path);
		if (!material) throw new Exception("Original material missing: " + path);
		return material;
	}
	static void Apply()
	{
		if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(B + "restored-and-reordered.txt")) return;
		var mesh = AssetDatabase.LoadAllAssetsAtPath("Assets/02 - CENARIOS/Objetos/parte de dentro do portal.mb").OfType<Mesh>().Single(m => m.vertexCount == 46);
		var scene = SceneManager.GetSceneByPath("Assets/Scenes/Lobby.unity"); bool close = !scene.isLoaded;
		if (close) scene = EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity", OpenSceneMode.Additive);
		int restored = 0;
		try
		{
			foreach (var portal in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Portal>(true)))
			{
				var renderer = portal.GetComponent<MeshRenderer>(); var filter = portal.GetComponent<MeshFilter>();
				if (!renderer || !filter || !renderer.sharedMaterial || renderer.sharedMaterial.shader.name != "Lobby/Continuous Portal Energy") continue;
				renderer.sharedMaterial = OriginalMaterial(portal.nomeDaCena); filter.sharedMesh = mesh; restored++;
			}
			if (restored != 6) throw new Exception("Expected 6 portals, got " + restored);
			EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
		}
		finally { if (close) EditorSceneManager.CloseScene(scene, true); }
		string path = "Assets/03 - SISTEMA/Scripts/LobbyOpening.cs";
		string source = File.ReadAllText(path).Replace("\r\n", "\n");
		File.WriteAllText(B + "LobbyOpening-before-order.cs.txt", source);
		source = source.Replace("        yield return Shot(9f,center", "        if(!skip)yield return WalkFromForest(center);\n        if(animator){animator.SetFloat(\"Speed\",0f);animator.SetFloat(\"MotionSpeed\",1f);}\n        yield return Shot(9f,center");
		source = source.Replace("Mathf.Max(.1f,36-(Time.unscaledTime-introStart55))", "Mathf.Max(.1f,59.3f-(Time.unscaledTime-introStart55))");
		source = source.Replace("        if(!skip)yield return WalkFromForest(center);\n        while", "        while");
		source = source.Replace("float duration = Mathf.Max(.1f,59.3f-(Time.unscaledTime-introStart55));", "float duration = 24f;");
		File.WriteAllText(path, source);
		path = "Assets/Scripts/Venus/VenusPatch30.cs"; source = File.ReadAllText(path);
		File.WriteAllText(B + "VenusPatch30-before-physical-colliders.cs.txt", source);
		source = source.Replace("foreach (var c in seq.GetComponentsInChildren<Collider>()) c.enabled = false;", "foreach (var c in seq.leverPivot.GetComponentsInChildren<Collider>()) c.enabled = false;");
		source = source.Replace("foreach (var c in seq.core.GetComponentsInChildren<Collider>()) c.enabled = false;", "");
		File.WriteAllText(path, source);
		File.WriteAllText(B + "restored-and-reordered.txt", "Original materials and original mesh restored on " + restored + " portals.\nLobby: walk 0-24s, scenery 24-53s, central arrival 53-59.3s, fade to 60s.\nStatic colliders preserved.");
		AssetDatabase.Refresh();
	}
}
