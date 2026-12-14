#if UNITY_EDITOR
using System;using System.IO;using System.Collections;using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;using UnityEditor;
[InitializeOnLoad]public static class VenusStonePlayQA{
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/mine-stone/";
 static VenusStonePlayQA(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
 static void Tick(){if(!File.Exists(W+"play.pending")||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;File.Move(W+"play.pending",W+"play.running");EditorApplication.isPlaying=true;}
 static void Changed(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredPlayMode&&File.Exists(W+"play.running")&&!File.Exists(W+"play.done")){var g=new GameObject("Temporary play QA");g.AddComponent<VenusStonePlayRunner>();}}
}
public sealed class VenusStonePlayRunner:MonoBehaviour{
 IEnumerator Start(){
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/mine-stone/";
 yield return new WaitForSeconds(.7f);
 var p=UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();var pose=UnityEngine.Object.FindAnyObjectByType<VenusMinePushPose>();var cc=p.GetComponent<CharacterController>();cc.enabled=false;p.transform.SetPositionAndRotation(new Vector3(14,.16f,17.95f),Quaternion.identity);cc.enabled=true;
 var escape=UnityEngine.Object.FindAnyObjectByType<VenusMineEscape>();escape.exitOpened=true;typeof(VenusMineEscape).GetField("openedAt",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(escape,Time.time-2);
 var start=pose.transform.position;
 for(int i=0;i<40;i++){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.E,Key.W));yield return null;}
 yield return new WaitForEndOfFrame();
 var g=new GameObject("Preview camera");var cam=g.AddComponent<Camera>();cam.transform.position=p.transform.position+new Vector3(2.5f,2.4f,.25f);cam.transform.LookAt(p.transform.position+new Vector3(0,1,1.25f));cam.nearClipPlane=.05f;
 var rt=new RenderTexture(1200,800,24);cam.targetTexture=rt;var old=RenderTexture.active;cam.Render();RenderTexture.active=rt;var tex=new Texture2D(1200,800,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1200,800),0,0);tex.Apply();File.WriteAllBytes(W+"pedra-play.png",tex.EncodeToPNG());RenderTexture.active=old;
 File.WriteAllText(W+"play.done","Dragging="+pose.drag.IsDragging+" movement="+(pose.transform.position-start)+" player="+p.transform.position);
 InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());yield return null;EditorApplication.isPlaying=false;
 }
}
#endif

