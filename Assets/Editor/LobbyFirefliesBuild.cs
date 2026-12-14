using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class LobbyFirefliesBuild {
 const string Out="C:/Users/49958944898/Documents/Codex/2026-11-13/referenced-chatgpt-conversation-this-is-an/work/";
 static double ready;
 static LobbyFirefliesBuild(){ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Tick;}
 static void Tick(){
  if(SessionState.GetBool("FirefliesVerify",false)){
   if(EditorApplication.isPlaying&&Time.timeSinceLevelLoad>3&&Time.frameCount>60&&!SessionState.GetBool("FirefliesDone",false)){
    SessionState.SetBool("FirefliesDone",true);try{var scene=SceneManager.GetActiveScene();var flies=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<LobbyFireflies>()).Single();if(flies.swarm.particleCount!=180||flies.glowLights.Count(l=>l&&l.enabled)!=6)throw new Exception("Enxame ou luzes incompletos.");var values=new ParticleSystem.Particle[180];flies.swarm.GetParticles(values);var before=values[40].position;var intensity=flies.glowLights[0].intensity;flies.Advance(Time.time+1);flies.swarm.GetParticles(values);if(Vector3.Distance(before,values[40].position)<.01f)throw new Exception("Vagalumes sem movimento.");if(Mathf.Abs(intensity-flies.glowLights[0].intensity)<.001f)throw new Exception("Luzes sem cintilação.");File.WriteAllText(Out+"fireflies-runtime.txt","SUCCESS\n180 vagalumes ativos; movimento e cintilação confirmados.\n6 luzes locais suaves; sem sombras em tempo real.");}catch(Exception e){File.WriteAllText(Out+"fireflies-runtime.txt",e.ToString());}SessionState.SetFloat("FirefliesStop",(float)EditorApplication.timeSinceStartup+1);
   }
   if(SessionState.GetBool("FirefliesDone",false)&&EditorApplication.timeSinceStartup>SessionState.GetFloat("FirefliesStop",float.MaxValue)){SessionState.SetBool("FirefliesVerify",false);SessionState.SetBool("FirefliesDone",false);EditorApplication.isPlaying=false;}return;
  }
  if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<ready||!File.Exists(Out+"fireflies.request"))return;
  File.Delete(Out+"fireflies.request");try{Build();SessionState.SetBool("FirefliesVerify",true);SessionState.SetBool("FirefliesDone",false);EditorApplication.isPlaying=true;}catch(Exception e){File.WriteAllText(Out+"fireflies-result.txt",e.ToString());Debug.LogException(e);}
 }
 static void Build(){
  var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/Lobby.unity")throw new Exception("Abra o Lobby.");if(scene.GetRootGameObjects().Any(g=>g.GetComponent<LobbyFireflies>()))throw new Exception("Vagalumes já aplicados.");
  EditorSceneManager.SaveScene(scene,Out+"Lobby-before-fireflies.unity",true);
  var center=scene.GetRootGameObjects().First(g=>g.name=="Praça / medalhão solar de nascimento").transform.position;center.y=0;
  var root=new GameObject("Lobby / vagalumes e pequenos pontos de luz");root.transform.position=center;Undo.RegisterCreatedObjectUndo(root,"Vagalumes do Lobby");
  var go=new GameObject("Enxame / brilho dourado",typeof(ParticleSystem));go.transform.SetParent(root.transform,false);var ps=go.GetComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=ps.main;main.loop=true;main.duration=10;main.startLifetime=10000;main.startSpeed=0;main.maxParticles=180;main.simulationSpace=ParticleSystemSimulationSpace.World;var emission=ps.emission;emission.enabled=false;var shape=ps.shape;shape.enabled=false;
  var material=new Material(Shader.Find("Lobby/Solar Heat Particle"));AssetDatabase.CreateAsset(material,"Assets/02 - CENARIOS/LobbyPolish/Vagalumes dourados.mat");var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;ps.Play();
  var lights=new Light[6];for(int n=0;n<6;n++){var g=new GameObject("Luz suave do vagalume "+n,typeof(Light));g.transform.SetParent(root.transform,false);var l=g.GetComponent<Light>();l.type=LightType.Point;l.color=new Color(.90f,1,.35f);l.range=3.8f;l.intensity=.4f;l.shadows=LightShadows.None;lights[n]=l;}
  var flies=root.AddComponent<LobbyFireflies>();flies.swarm=ps;flies.glowLights=lights;flies.Advance(7.5f);
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  Preview(center+new Vector3(4,2.5f,-10),center+new Vector3(-12,1.3f,16),"fireflies-lobby.png");
  File.WriteAllText(Out+"fireflies-result.txt","SUCCESS\n180 vagalumes distribuídos pelo Lobby.\nMovimento individual suave e brilho pulsante.\n6 pequenas luzes amarelo-esverdeadas, alcance de 3.8m.");
 }
 static void Preview(Vector3 pos,Vector3 target,string name){var g=new GameObject("Prévia temporária / vagalumes");var cam=g.AddComponent<Camera>();cam.transform.position=pos;cam.transform.LookAt(target);cam.fieldOfView=62;cam.farClipPlane=1500;cam.clearFlags=CameraClearFlags.Skybox;var data=g.AddComponent<UniversalAdditionalCameraData>();data.requiresDepthTexture=true;data.renderPostProcessing=true;var rt=new RenderTexture(1500,1000,24);var previous=RenderTexture.active;try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var image=new Texture2D(1500,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1500,1000),0,0);image.Apply();File.WriteAllBytes(Out+name,image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);}finally{RenderTexture.active=previous;cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(g);}}
}
