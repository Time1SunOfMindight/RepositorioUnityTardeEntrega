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

public static class SolSurvey24
{
    [MenuItem("Tools/Sol 24/Inspecionar personagens")]
    public static void Run() { EditorSceneManager.SaveOpenScenes(); var setup = EditorSceneManager.GetSceneManagerSetup(); var b = new System.Text.StringBuilder(); try { foreach (var path in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }).Select(AssetDatabase.GUIDToAssetPath)) { var s = EditorSceneManager.OpenScene(path); foreach (var p in s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<StarterAssets.ThirdPersonController>(true))) { var a = p.GetComponent<Animator>(); b.AppendLine(s.name + " PLAYER " + p.name + " active=" + p.gameObject.activeInHierarchy + " scale=" + p.transform.localScale + " animator=" + (a ? a.avatar : null) + " controller=" + (a ? AssetDatabase.GetAssetPath(a.runtimeAnimatorController) : "none")); b.AppendLine("COMP " + string.Join(", ", p.GetComponents<Component>().Where(c => c).Select(c => c.GetType().Name + (c is Behaviour bh ? "=" + bh.enabled : "")))); foreach (Transform child in p.transform) b.AppendLine("CHILD " + child.name + " " + child.localPosition + " " + child.localScale + " skins=" + child.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length); foreach (var r in p.GetComponentsInChildren<SkinnedMeshRenderer>(true)) b.AppendLine("SKIN " + r.name + " active=" + r.gameObject.activeInHierarchy + " enabled=" + r.enabled + " mesh=" + AssetDatabase.GetAssetPath(r.sharedMesh) + " root=" + r.rootBone); var cc = p.GetComponent<CharacterController>(); if (cc) b.AppendLine("CAPSULE " + cc.height + " " + cc.radius + " " + cc.center); var feet = p.GetComponent<GroundedFeet>(); if (feet) b.AppendLine("FEET calibration=" + feet.calibrationOnly + " samples=" + (feet.leftSoleSamples == null ? 0 : feet.leftSoleSamples.Length)); } } Directory.CreateDirectory("VenusPolishBackups/Sol24"); File.WriteAllText("VenusPolishBackups/Sol24/survey.txt", b.ToString()); Debug.Log("SOL24 SURVEY OK"); } finally { EditorSceneManager.RestoreSceneManagerSetup(setup); } }
}
