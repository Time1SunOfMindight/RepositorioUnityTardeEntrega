using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using StarterAssets;
using UnityEngine.InputSystem;
[InitializeOnLoad]
public static class Terra2MovementAudit{
 static double ready;static int stage;static Vector3 start;static string report;
 static Terra2MovementAudit(){ready=EditorApplication.timeSinceStartup+2;EditorApplication.update+=Poll;EditorApplication.playModeStateChanged+=State;}
 static void Poll(){if(!File.Exists("Logs/MovementAudit.request")){EditorApplication.update-=Poll;return;}if(EditorApplication.timeSinceStartup<ready||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;EditorApplication.update-=Poll;File.Delete("Logs/MovementAudit.request");SessionState.SetBool("MovementAudit",true);EditorApplication.isPlaying=true;}
 static void State(PlayModeStateChange s){if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("MovementAudit",false)){stage=0;ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Test;}}
 static void Test(){if(!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<ready)return;try{var all=UnityEngine.Object.FindObjectsByType<ThirdPersonController>();var p=all.First();var input=p.GetComponent<StarterAssetsInputs>();var pi=p.GetComponent<PlayerInput>();if(stage==0){report="Players="+all.Length+" player="+p.name+" enabled="+p.enabled+" active="+p.gameObject.activeInHierarchy+" timeScale="+Time.timeScale+" CC="+p.GetComponent<CharacterController>().enabled+"\n";report+="PlayerInput enabled="+(pi!=null&&pi.enabled)+" inputActive="+(pi!=null&&pi.inputIsActive)+" map="+(pi!=null&&pi.currentActionMap!=null?pi.currentActionMap.name:"none")+" devices="+(pi!=null?string.Join(",",pi.devices.Select(d=>d.displayName)):"none")+"\n";report+="Cameras="+string.Join(",",UnityEngine.Object.FindObjectsByType<SimpleFollowCamera>().Select(c=>c.name+" target="+(c.target!=null?c.target.name:"null")))+"\n";start=p.transform.position;input.MoveInput(Vector2.up);stage=1;ready=EditorApplication.timeSinceStartup+.8;}else{input.MoveInput(Vector2.zero);report+="Displacement="+Vector3.Distance(start,p.transform.position)+" grounded="+p.Grounded+"\n";var cc=p.GetComponent<CharacterController>();cc.enabled=false;p.transform.position=start;cc.enabled=true;File.WriteAllText("Logs/MovementAudit-report.txt",report);SessionState.SetBool("MovementAudit",false);EditorApplication.update-=Test;EditorApplication.isPlaying=false;}}catch(Exception e){File.WriteAllText("Logs/MovementAudit-report.txt",e.ToString());SessionState.SetBool("MovementAudit",false);EditorApplication.update-=Test;EditorApplication.isPlaying=false;}}
}
