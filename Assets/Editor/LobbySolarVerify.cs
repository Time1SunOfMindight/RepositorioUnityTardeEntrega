using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class LobbySolarVerify {
 const string Out="C:/Users/49958944898/Documents/Codex/2026-11-13/referenced-chatgpt-conversation-this-is-an/work/";
 static LobbySolarVerify(){EditorApplication.update+=Tick;}
 static void Tick(){
  if(SessionState.GetBool("SolarVerifyRunning",false)){
   if(EditorApplication.isPlaying&&Time.timeSinceLevelLoad>3 && Time.frameCount>60&&!SessionState.GetBool("SolarVerifyDone",false)){
    SessionState.SetBool("SolarVerifyDone",true);try{Verify();}catch(Exception e){File.WriteAllText(Out+"solar-runtime.txt",e.ToString());}
    SessionState.SetFloat("SolarVerifyStop",(float)EditorApplication.timeSinceStartup+2);
   }
   if(SessionState.GetBool("SolarVerifyDone",false)&&EditorApplication.timeSinceStartup>SessionState.GetFloat("SolarVerifyStop",float.MaxValue)){SessionState.SetBool("SolarVerifyRunning",false);SessionState.SetBool("SolarVerifyDone",false);EditorApplication.isPlaying=false;}
   return;
  }
  if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Out+"solar-verify.request"))return;
  File.Delete(Out+"solar-verify.request");SessionState.SetBool("SolarVerifyRunning",true);SessionState.SetBool("SolarVerifyDone",false);EditorApplication.isPlaying=true;
 }
 static void Verify(){
  var scene=SceneManager.GetActiveScene();var roots=scene.GetRootGameObjects();var root=roots.Single(g=>g.name=="Praça / medalhão solar de nascimento");var player=roots.First(g=>g.CompareTag("Player"));var center=root.transform.position;
  var report=new StringBuilder();var offset=player.transform.position-center;float planar=new Vector2(offset.x,offset.z).magnitude;
  report.AppendLine("Jogador sobre o medalhão: distância="+planar.ToString("F2")+" altura="+offset.y.ToString("F2"));if(planar>1||offset.y<-.2f||offset.y>1)throw new Exception("Posição de nascimento inválida: "+player.transform.position);
  var cc=player.GetComponent<CharacterController>();bool supported=cc.isGrounded || player.GetComponent<StarterAssets.ThirdPersonController>().Grounded;report.AppendLine("Jogador no chão: "+supported);if(!supported)throw new Exception("Jogador sem apoio após acomodação.");report.AppendLine("controller enabled="+cc.enabled+" velocity="+cc.velocity+" scale="+Time.timeScale+" position="+player.transform.position);foreach(var component in player.GetComponents<Behaviour>())report.AppendLine(component.GetType().Name+" enabled="+component.enabled);File.WriteAllText(Out+"solar-runtime-diagnostics.txt",report.ToString());
  var ps=root.GetComponentInChildren<ParticleSystem>();report.AppendLine("Brasas ativas: "+ps.particleCount);if(!ps.isPlaying||ps.particleCount==0)throw new Exception("Partículas paradas.");
  var lamp=root.GetComponentInChildren<Light>();report.AppendLine("Luz do medalhão="+lamp.intensity+" alcance="+lamp.range);var sol=player.GetComponentsInChildren<Light>().First(l=>l.name=="Sol / aura de luz suave");report.AppendLine("Luz do Sol="+sol.intensity+" alcance="+sol.range);if(sol.intensity>=lamp.intensity)throw new Exception("Luz do personagem forte demais.");
  var test=new GameObject("Teste temporário / caminhar pelo medalhão");var body=test.AddComponent<CharacterController>();body.height=1.8f;body.radius=.28f;body.center=Vector3.up*.9f;body.stepOffset=.30f;int exits=0;
  try{for(int n=0;n<8;n++){float a=n*Mathf.PI/4;var dir=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));body.enabled=false;test.transform.position=center+Vector3.up*.2f;body.enabled=true;Physics.SyncTransforms();for(int j=0;j<100;j++)body.Move(dir*.06f-Vector3.up*.025f);float dist=Vector3.ProjectOnPlane(test.transform.position-center,Vector3.up).magnitude;if(dist>4.85f&&test.transform.position.y>-1)exits++;}}finally{UnityEngine.Object.DestroyImmediate(test);}
  report.AppendLine("Saídas da plataforma livres: "+exits+"/8");if(exits<6)throw new Exception("Saídas obstruídas: "+report);
  ScreenCapture.CaptureScreenshot(Out+"solar-runtime-game.png");File.WriteAllText(Out+"solar-runtime.txt","SUCCESS\n"+report);
 }
}


