using System;using System.IO;using System.Reflection;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;
public static class VenusTorchCaveQA19{
 const string W="C:/Users/49958944898/Documents/Codex/2026-11-19/new-chat/work/";static int stage;static double due;
 static VenusTorchCaveQA19(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
 static void Changed(PlayModeStateChange s){if(!SessionState.GetBool("TorchCaveQA19",false))return;if(s==PlayModeStateChange.EnteredPlayMode){stage=1;due=EditorApplication.timeSinceStartup+5;}if(s==PlayModeStateChange.EnteredEditMode){SessionState.SetBool("TorchCaveQA19",false);EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString("TorchCaveQA19Previous",""));}}
 static void Tick(){
 if(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&File.Exists(W+"torch-cave19.request")){File.Delete(W+"torch-cave19.request");var old=EditorSceneManager.playModeStartScene;SessionState.SetString("TorchCaveQA19Previous",old?AssetDatabase.GetAssetPath(old):"");SessionState.SetBool("TorchCaveQA19",true);EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/VenusInteriores/Venus_Mina.unity");EditorApplication.isPlaying=true;return;}
 if(!SessionState.GetBool("TorchCaveQA19",false)||!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<due)return;
 try{if(stage==1){VenusJourneyState.CollectTorch();stage=2;due=EditorApplication.timeSinceStartup+1.5;return;}if(stage!=2)return;
 var actor=UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();var manager=UnityEngine.Object.FindAnyObjectByType<VenusJourneyState>();var prop=(GameObject)typeof(VenusJourneyState).GetField("carried",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(manager);var hand=actor.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
 if(!prop||prop.transform.parent!=hand||Vector3.Distance(prop.transform.position,hand.position)>.08f)throw new Exception("Tocha não acompanha a mão direita na renderização da Mina");
 typeof(VenusCoreQA19).GetMethod("Shot",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{"torch-cave-confirmed19"});File.WriteAllText(W+"torch-cave19.done","PASS: tocha na mão direita, distância da palma="+Vector3.Distance(prop.transform.position,hand.position));stage=3;EditorApplication.isPlaying=false;
 }catch(Exception e){File.WriteAllText(W+"torch-cave19.error",e.ToString());stage=3;EditorApplication.isPlaying=false;}}
}
