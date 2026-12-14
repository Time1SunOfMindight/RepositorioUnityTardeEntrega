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

public static class VenusFinalPass22Repair
{
    [MenuItem("Tools/Finalizacao/7 - Conferir fechamento do castelo")]
    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        const string b = "VenusPolishBackups/Final22/", o = "Assets/Editor/Final22Original.unity", c = "Assets/Editor/Final22Checkpoint.unity";
        EditorSceneManager.SaveOpenScenes(); var setup = EditorSceneManager.GetSceneManagerSetup(); File.Copy(b + "Gameplay/Venus_Fortaleza.unity", o, true); AssetDatabase.ImportAsset(o); var original = EditorSceneManager.OpenPreviewScene(o);
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/VenusInteriores/Venus_Fortaleza.unity"); Repair(scene, original); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            File.Copy(b + "AntesDoVisual/Venus_Fortaleza.unity", c, true); AssetDatabase.ImportAsset(c); var snapshot = EditorSceneManager.OpenScene(c); Repair(snapshot, original); EditorSceneManager.MarkSceneDirty(snapshot); EditorSceneManager.SaveScene(snapshot); File.Copy(c, b + "AntesDoVisual/Venus_Fortaleza.unity", true);
            foreach (string n in new[] { "FaseVenus", "Venus_Mina", "Venus_Laboratorio", "Venus_Fortaleza", "Venus_Usina", "Venus_TorreCentral" }) { var s = EditorSceneManager.OpenScene("Assets/Scenes/" + (n == "FaseVenus" ? "" : "VenusInteriores/") + n + ".unity"); var light = s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>(true)).FirstOrDefault(l => l.type == LightType.Directional && l.gameObject.activeInHierarchy); if (light) { light.enabled = true; EditorUtility.SetDirty(light); EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s); } }
            File.WriteAllText(b + "castle-repair.txt", "Ala leste antiga retirada; sala principal preservada; parede leste fechada; checkpoint visual sincronizado."); Debug.Log("FINAL22 CASTELO OK: ala antiga retirada e sala principal preservada.");
        }
        finally { EditorSceneManager.ClosePreviewScene(original); EditorSceneManager.RestoreSceneManagerSetup(setup); AssetDatabase.DeleteAsset(o); AssetDatabase.DeleteAsset(c); }
    }
    static void Repair(Scene s, Scene original)
    {
        var d = s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).First(t => t.name == "Fortaleza - Dungeon Gridness"); var old = original.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).First(t => t.name == "Fortaleza - Dungeon Gridness"); if (d.childCount != old.childCount) throw new Exception("Hierarquia alterada."); for (int i = 0; i < d.childCount; i++) d.GetChild(i).gameObject.SetActive(old.GetChild(i).gameObject.activeSelf);
        var annex = d.Find("Fortaleza - ala da chave"); if (annex) annex.gameObject.SetActive(false); foreach (Transform t in d) if (t.position.x > 20 && t.position.z < 15) t.gameObject.SetActive(false); var previous = s.GetRootGameObjects().FirstOrDefault(g => g.name == "Fechamento da ala inicial direita Final22"); if (previous) previous.SetActive(false);
        if (s.GetRootGameObjects().Any(g => g.name == "Parede leste definitiva Final22")) return; var group = new GameObject("Parede leste definitiva Final22").transform; SceneManager.MoveGameObjectToScene(group.gameObject, s); var source = d.GetComponentsInChildren<Transform>(true).First(t => t.name == "Wall_Chiseled - Gridness" && Mathf.Abs(t.position.z - 1) < .2f);
        for (int z = -15; z <= 17; z += 4) { var wall = d.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Wall_Chiseled - Gridness" && Mathf.Abs(t.position.x - 20) < .2f && Mathf.Abs(t.position.z - z) < .2f); if (wall) { wall.gameObject.SetActive(true); continue; } var go = UnityEngine.Object.Instantiate(source.gameObject, group); go.name = "Cantaria leste - fechamento"; go.SetActive(true); go.transform.SetPositionAndRotation(new Vector3(20, 0, z), Quaternion.Euler(0, 270, 0)); }
    }
}
