#if UNITY_EDITOR
using System.IO;using System.Collections;using System.Reflection;using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;using UnityEditor;
[InitializeOnLoad]public static class MineSpikePlayVerifyNov3{
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/mine-spike-final/";
 static MineSpikePlayVerifyNov3(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
 static void Tick(){if(!File.Exists(W+"test.pending")||!File.Exists(W+"done")||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;File.Delete(W+"test.pending");File.WriteAllText(W+"test.running","once");EditorApplication.isPlaying=true;}
 static void Changed(PlayModeStateChange s){if(s!=PlayModeStateChange.EnteredPlayMode||!File.Exists(W+"test.running"))return;File.Delete(W+"test.running");new GameObject("Temporary spike verification").AddComponent<MineSpikePlayRunner>();}
}
public sealed class MineSpikePlayRunner:MonoBehaviour{
 IEnumerator Start(){const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/mine-spike-final/";DontDestroyOnLoad(gameObject);yield return new WaitForSeconds(.5f);var p=Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();var cc=p.GetComponent<CharacterController>();cc.enabled=false;p.transform.SetPositionAndRotation(new Vector3(14,2.12f,23.7f),Quaternion.identity);cc.enabled=true;
 var f=Camera.main.GetComponent<SimpleFollowCamera>();typeof(SimpleFollowCamera).GetField("yaw",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(f,0f);typeof(SimpleFollowCamera).GetField("orbitReady",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(f,false);
 for(int i=0;i<12;i++){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());yield return null;}
 var input=p.GetComponent<StarterAssets.StarterAssetsInputs>();input.MoveInput(Vector2.up);input.SprintInput(true);input.SprintInput(false);float stop=Time.time+3;
 while(p.transform.position.z<26.05f&&Time.time<stop){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.W));yield return null;}
 InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.W,Key.Space));yield return null;stop=Time.time+1.5f;bool jumped=false;while(p&&Time.time<stop){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.W));yield return null;if(p.transform.position.z>28.9f&&p.Grounded&&p.transform.position.y>2){jumped=true;break;}}
 InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());yield return null;
 if(p){cc=p.GetComponent<CharacterController>();cc.enabled=false;p.transform.position=new Vector3(14,.25f,27.6f);cc.enabled=true;Physics.SyncTransforms();}
 yield return new WaitForSecondsRealtime(.25f);var hazard=Object.FindAnyObjectByType<VenusMineSpikes>();bool died=hazard&&hazard.IsDying;
 yield return new WaitForSecondsRealtime(1.7f);var next=Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();bool restarted=next&&next.enabled&&Vector3.Distance(next.transform.position,new Vector3(-28,0,-28.6f))<4;
 File.WriteAllText(W+"play.done",$"Salto valido={jumped}; morte ao cair={died}; reinicio da Mina={restarted}");InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());yield return null;EditorApplication.isPlaying=false;
 }
}
#endif
