#if UNITY_EDITOR
using System;using System.IO;using System.Reflection;using UnityEngine;using UnityEngine.InputSystem;using UnityEditor;
[InitializeOnLoad] public static class JumpKeyboardMonitorNov3 {
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/jump-keyboard-check/";
 static JumpKeyboardMonitorNov3(){EditorApplication.update+=Tick;}
 static void Tick(){if(!File.Exists(W+"pending")||EditorApplication.isCompiling||EditorApplication.isUpdating)return;if(!EditorApplication.isPlaying){if(!EditorApplication.isPlayingOrWillChangePlaymode)EditorApplication.isPlaying=true;return;}File.Delete(W+"pending");new GameObject("Temporary jump input check").AddComponent<JumpKeyboardMonitorRunner>();}
}
[DefaultExecutionOrder(15000)] public sealed class JumpKeyboardMonitorRunner:MonoBehaviour {
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/jump-keyboard-check/";
 StarterAssets.ThirdPersonController p;StarterAssets.StarterAssetsInputs inputs;PlayerInput pi;FieldInfo velocity;string previous;float until,next;
 void Start(){p=UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();if(!p){Destroy(gameObject);return;}inputs=p.GetComponent<StarterAssets.StarterAssetsInputs>();pi=p.GetComponent<PlayerInput>();velocity=typeof(StarterAssets.ThirdPersonController).GetField("_verticalVelocity",BindingFlags.Instance|BindingFlags.NonPublic);until=Time.realtimeSinceStartup+240;File.WriteAllText(W+"events.txt","time focus W Shift Space SpaceDown jumpAction grounded vertical position controllerEnabled\n");}
 void LateUpdate(){if(velocity==null) { Start(); } if(!p||Time.realtimeSinceStartup>until){Destroy(gameObject);return;}var k=Keyboard.current;if(k==null)return;string state=$"{Application.isFocused} {k.wKey.isPressed} {k.leftShiftKey.isPressed||k.rightShiftKey.isPressed} {k.spaceKey.isPressed} {k.spaceKey.wasPressedThisFrame} {pi?.actions.FindAction("Jump",false)?.ReadValue<float>()} {p.Grounded} {p.enabled}";if(state!=previous||Time.realtimeSinceStartup>next){previous=state;next=Time.realtimeSinceStartup+.3f;File.AppendAllText(W+"events.txt",$"{Time.realtimeSinceStartup:F2} {state} v={velocity.GetValue(p)} pos={p.transform.position:F3}\n");}}
}
#endif

