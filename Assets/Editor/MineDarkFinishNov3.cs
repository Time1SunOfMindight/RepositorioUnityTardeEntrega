#if UNITY_EDITOR
using System;using System.IO;using System.Collections;using System.Reflection;using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;using UnityEditor;using UnityEditor.SceneManagement;
[InitializeOnLoad]public static class MineDarkFinishNov3{
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/mine-darkness/";
 static MineDarkFinishNov3(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
 static void Tick(){if(!File.Exists(W+"finish.pending")||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;File.Delete(W+"finish.pending");RenderSettings.ambientLight=new Color(.14f,.15f,.17f);var light=new GameObject("Luz de servico - entrada");light.transform.position=new Vector3(-27,2.8f,-28);var l=light.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.73f,.43f);l.intensity=1.15f;l.range=7;l.shadows=LightShadows.None;var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(W+"jump.running","once");EditorApplication.isPlaying=true;}
 static void Changed(PlayModeStateChange state){if(state!=PlayModeStateChange.EnteredPlayMode||!File.Exists(W+"jump.running"))return;File.Delete(W+"jump.running");new GameObject("Temporary final jump test").AddComponent<MineFinalJumpRunner>();}
}
public sealed class MineFinalJumpRunner:MonoBehaviour{
 IEnumerator Start(){const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/mine-darkness/";yield return new WaitForSeconds(.5f);var p=UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();var cc=p.GetComponent<CharacterController>();cc.enabled=false;p.transform.SetPositionAndRotation(new Vector3(14,2.12f,24.7f),Quaternion.identity);cc.enabled=true;
 var f=Camera.main.GetComponent<SimpleFollowCamera>();typeof(SimpleFollowCamera).GetField("yaw",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(f,0f);typeof(SimpleFollowCamera).GetField("orbitReady",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(f,false);
 // Give the controller time to settle, then accelerate and jump from the first platform.
 for(int i=0;i<12;i++){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());yield return null;}
 var input=p.GetComponent<StarterAssets.StarterAssetsInputs>();input.MoveInput(Vector2.up);input.SprintInput(true);input.SprintInput(false);
 float stop=Time.time+3;while(p.transform.position.z<25.8f&&Time.time<stop){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.W));yield return null;}
 InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.W,Key.Space));yield return null;
 stop=Time.time+1.5f;bool landed=false;while(Time.time<stop){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.W));yield return null;if(p.transform.position.z>29.05f&&p.Grounded&&p.transform.position.y>2){landed=true;break;}}
 File.WriteAllText(W+"jump.done",(landed?"PASSOU":"FALHOU")+": salto final com corrida, posicao="+p.transform.position);
 InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());yield return null;EditorApplication.isPlaying=false;
 }
}
#endif
