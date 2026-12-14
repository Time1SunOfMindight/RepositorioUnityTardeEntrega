using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using StarterAssets;

[InitializeOnLoad]
public static class Terra2ScenarioVerify
{
 const string Report="Logs/Terra2ScenarioPolish-report.txt";
 const string Output="C:/Users/49958944898/Documents/Codex/2026-10-07/preciso-que-voc-aumente-um-pouco/outputs";
 static double ready;static int stage;
 static ThirdPersonController player;static CharacterController cc;
 static bool oldEnabled;static Vector3 saved;static Quaternion rotation;
 static Terra2ScenarioVerify(){ready=EditorApplication.timeSinceStartup+2;EditorApplication.update+=Poll;EditorApplication.playModeStateChanged+=OnPlay;}
 static void Poll(){
  if(!File.Exists("Logs/Terra2ScenarioVerify.request")){EditorApplication.update-=Poll;return;}
  if(EditorApplication.timeSinceStartup<ready||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
  EditorApplication.update-=Poll;File.Delete("Logs/Terra2ScenarioVerify.request");
  try{
   var roots=SceneManager.GetActiveScene().GetRootGameObjects();var scenery=roots.First(g=>g.name.StartsWith("Cenario terra"));var renderers=scenery.GetComponentsInChildren<MeshRenderer>();var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);
   bool fog=RenderSettings.fog;try{RenderSettings.fog=false;Capture("cenario-low-poly.png",b.center+new Vector3(-b.size.x*.48f,b.size.x*.52f,-b.size.z*.65f),b.center,55);}finally{RenderSettings.fog=fog;}
   Capture("agua-low-poly.png",new Vector3(-16,9,8),new Vector3(-7,1,16),57);
   SessionState.SetBool("Terra2.PolishCollisionTest",true);EditorApplication.isPlaying=true;
  }catch(Exception e){File.AppendAllText(Report,"VERIFY FAILURE "+e);Debug.LogException(e);}
 }
 static void Capture(string file,Vector3 from,Vector3 to,float fov){
  var camera=new GameObject("Temporary low poly preview").AddComponent<Camera>();camera.transform.position=from;camera.transform.LookAt(to);camera.farClipPlane=1000;camera.fieldOfView=fov;
  var rt=new RenderTexture(1600,1000,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1600,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,1000),0,0);image.Apply();File.WriteAllBytes(Output+"/"+file,image.EncodeToPNG());RenderTexture.active=null;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(camera.gameObject);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(rt);
 }
 static void OnPlay(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Terra2.PolishCollisionTest",false)){stage=0;ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Test;}}
 static void Place(Vector3 p){cc.enabled=false;player.transform.position=p;cc.enabled=true;}
 static void Test(){
  if(!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<ready)return;
  try{
   if(stage==0){
    player=UnityEngine.Object.FindAnyObjectByType<ThirdPersonController>();cc=player.GetComponent<CharacterController>();oldEnabled=player.enabled;player.enabled=false;saved=player.transform.position;rotation=player.transform.rotation;
    var border=SceneManager.GetActiveScene().GetRootGameObjects().First(g=>g.name=="Bordas invisíveis / cenário ampliado");var walls=border.GetComponentsInChildren<BoxCollider>();
    var center=Vector3.zero;foreach(var wall in walls)center+=wall.bounds.center;center/=walls.Length;
    foreach(var wall in walls){var inward=center-wall.bounds.center;inward.y=0;inward.Normalize();var origin=wall.bounds.center+inward*3;origin.y=8;Place(origin);cc.Move(-inward*6);float traveled=Vector3.Distance(origin,player.transform.position);if(traveled>3.2f)throw new Exception("Personagem atravessou a barreira "+wall.name+"; movimento="+traveled);File.AppendAllText(Report,"Personagem bloqueado: "+wall.name+" ("+traveled.ToString("F2")+"m).\n");}
    var water=UnityEngine.Object.FindAnyObjectByType<Terra2Water>();var filter=water.GetComponent<MeshFilter>();var mesh=filter.sharedMesh;var v=mesh.vertices;var t=mesh.triangles;Vector3 river=Vector3.zero;bool found=false;
    for(int i=0;i<t.Length;i+=3){var point=filter.transform.TransformPoint((v[t[i]]+v[t[i+1]]+v[t[i+2]])/3);if(!Physics.Raycast(point+Vector3.up*.3f,Vector3.down,.6f,1,QueryTriggerInteraction.Ignore)){river=point;found=true;break;}}
    if(!found)throw new Exception("Nenhum ponto livre do rio para testar.");Place(river-Vector3.up*.1f);stage=1;ready=EditorApplication.timeSinceStartup+1;
   }else{
    var safe=player.GetComponent<Terra2Safety>();bool returned=Vector3.Distance(player.transform.position,safe.spawn)<1;if(!returned)throw new Exception("Queda no rio sem retorno ao checkpoint.");File.AppendAllText(Report,"Queda no rio: retorno ao checkpoint confirmado.\nVerificação física final: SUCCESS.\n");Finish();
   }
  }catch(Exception e){File.AppendAllText(Report,"VERIFY FAILURE "+e);Debug.LogException(e);Finish();}
 }
 static void Finish(){if(player!=null){Place(saved);player.transform.rotation=rotation;player.enabled=oldEnabled;}SessionState.SetBool("Terra2.PolishCollisionTest",false);EditorApplication.update-=Test;EditorApplication.isPlaying=false;}
}
