using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class LobbyRefreshVerify {
 const string Out="C:/Users/49958944898/Documents/Codex/2026-11-13/referenced-chatgpt-conversation-this-is-an/work/";
 static LobbyRefreshVerify(){EditorApplication.update+=Tick;}
 static void Tick(){
  if(SessionState.GetBool("LayoutVerifyRunning",false)){
   if(EditorApplication.isPlaying&&Time.timeSinceLevelLoad>3&&Time.frameCount>60&&!SessionState.GetBool("LayoutVerifyDone",false)){SessionState.SetBool("LayoutVerifyDone",true);try{Run();}catch(Exception e){File.WriteAllText(Out+"layout-runtime.txt",e.ToString());}SessionState.SetFloat("LayoutVerifyStop",(float)EditorApplication.timeSinceStartup+2);}
   if(SessionState.GetBool("LayoutVerifyDone",false)&&EditorApplication.timeSinceStartup>SessionState.GetFloat("LayoutVerifyStop",float.MaxValue)){SessionState.SetBool("LayoutVerifyRunning",false);SessionState.SetBool("LayoutVerifyDone",false);EditorApplication.isPlaying=false;}return;
  }
  if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Out+"layout-verify.request"))return;File.Delete(Out+"layout-verify.request");SessionState.SetBool("LayoutVerifyRunning",true);SessionState.SetBool("LayoutVerifyDone",false);EditorApplication.isPlaying=true;
 }
 static void Run(){
  var scene=SceneManager.GetActiveScene();var roots=scene.GetRootGameObjects();var player=roots.SelectMany(g=>g.GetComponentsInChildren<CharacterController>(true)).First(c=>c.CompareTag("Player"));var center=roots.First(g=>g.name=="Praça / medalhão solar de nascimento").transform.position;center.y=0;
  var report=new StringBuilder();bool grounded=player.isGrounded||player.GetComponent<StarterAssets.ThirdPersonController>().Grounded;report.AppendLine("Sol recuperado e apoiado="+grounded);if(!grounded)throw new Exception("Sol sem apoio.");
  var aura=player.GetComponent<ExternalSolarAura>();if(!aura||!aura.halo||!aura.halo.GetComponent<Renderer>().enabled)throw new Exception("Aura ausente.");report.AppendLine("Aura externa ativa; luz interna antiga desativada="+player.GetComponentsInChildren<Light>(true).Where(l=>l.name=="Sol / aura de luz suave").All(l=>!l.enabled));
  foreach(var cam in roots.SelectMany(g=>g.GetComponentsInChildren<SimpleFollowCamera>()))if(cam.target!=player.transform)throw new Exception("Câmera sem alvo.");
  var holder=roots.Single(g=>g.name=="Lobby / caminhos arredondados e energia");var particles=holder.GetComponentsInChildren<ParticleSystem>();report.AppendLine("Partículas ativas="+particles.Length+" contagens="+string.Join(",",particles.Select(p=>p.particleCount)));if(particles.Length!=6||particles.Any(p=>!p.isPlaying||p.particleCount==0))throw new Exception("Partículas dos portais ausentes.");
  var test=new GameObject("Teste temporário / caminhos");var body=test.AddComponent<CharacterController>();body.height=1.8f;body.radius=.28f;body.center=Vector3.up*.9f;body.stepOffset=.30f;int reached=0;
  try{foreach(string name in new[]{"Venus","Terra","Marte","Jupiter","Urano","Boss"}){
   var portal=roots.Single(g=>g.name=="Portal"+name);var dir=(portal.transform.position-center).normalized;float radius=Vector3.ProjectOnPlane(portal.transform.position-center,Vector3.up).magnitude;if(Mathf.Abs(radius-30)>.01f)throw new Exception("Portal desalinhado "+name);
   var dark=portal.transform.Find("pSphere1");if(dark&&dark.gameObject.activeInHierarchy)throw new Exception("Base preta ativa "+name);
   body.enabled=false;test.transform.position=center+dir*8+Vector3.up*.32f;body.enabled=true;Physics.SyncTransforms();for(int n=0;n<135;n++)body.Move(dir*.15f-Vector3.up*.04f);
   float distance=Vector3.ProjectOnPlane(test.transform.position-center,Vector3.up).magnitude;bool ok=distance>26.5f&&test.transform.position.y>-.5f;report.AppendLine(name+": acesso="+ok+" distância percorrida="+(distance-8).ToString("F2")+" altura="+test.transform.position.y.ToString("F2"));if(ok)reached++;
  }}finally{UnityEngine.Object.DestroyImmediate(test);}
  report.AppendLine("Entradas acessíveis="+reached+"/6");if(reached!=6)throw new Exception(report.ToString());
  foreach(var name in new[]{"Lobby/External Solar Aura","Lobby/Pale Earth Portal","Lobby/Solar Heat Particle"}){var shader=Shader.Find(name);if(!shader||!shader.isSupported||ShaderUtil.ShaderHasError(shader))throw new Exception("Falha no shader "+name);}
  ScreenCapture.CaptureScreenshot(Out+"layout-game.png");File.WriteAllText(Out+"layout-runtime.txt","SUCCESS\n"+report);
 }
}
