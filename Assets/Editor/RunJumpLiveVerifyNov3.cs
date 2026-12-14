#if UNITY_EDITOR
using System.IO;using System.Collections;using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;using UnityEditor;
[InitializeOnLoad]public static class RunJumpLiveVerifyNov3{
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/run-jump-live-sprint/";
 static RunJumpLiveVerifyNov3(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
 static void Tick(){if(!File.Exists(W+"pending")||EditorApplication.isCompiling||EditorApplication.isUpdating)return;if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}if(EditorApplication.isPlayingOrWillChangePlaymode)return;File.Delete(W+"pending");File.WriteAllText(W+"running","once");EditorApplication.isPlaying=true;}
 static void Changed(PlayModeStateChange s){if(s!=PlayModeStateChange.EnteredPlayMode||!File.Exists(W+"running"))return;File.Delete(W+"running");new GameObject("Temporary jump verification").AddComponent<RunJumpLiveVerificationRunner>();}
}
public sealed class RunJumpLiveVerificationRunner:MonoBehaviour{
 IEnumerator Start(){const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/run-jump-live-sprint/";yield return new WaitForSeconds(.5f);
 var p=Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();var initial=p.transform.position;
 for(int i=0;i<25;i++){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.W,Key.LeftShift));yield return null;}
 float before=p.transform.position.y,peak=before;int jumpFrames=0;var a=p.GetComponent<Animator>();
 for(int i=0;i<100;i++){InputSystem.QueueStateEvent(Keyboard.current,i<4?new KeyboardState(Key.W,Key.LeftShift,Key.Space):new KeyboardState(Key.W,Key.LeftShift));yield return null;peak=Mathf.Max(peak,p.transform.position.y);if(a.GetBool("Jump"))jumpFrames++;}
 bool passed=peak-before>.65f&&jumpFrames>=3;
 File.WriteAllText(W+"done",(passed?"PASSOU":"FALHOU")+": Shift + W + Espaco; altura do salto="+(peak-before).ToString("F2")+"m; quadros com animacao de salto="+jumpFrames+"; deslocamento horizontal="+Vector3.Distance(new Vector3(initial.x,p.transform.position.y,initial.z),p.transform.position).ToString("F2")+"m.");
 InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());yield return null;EditorApplication.isPlaying=false;
 }
}
#endif


