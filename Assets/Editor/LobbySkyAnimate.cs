using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class LobbySkyAnimate {
 const string Out="C:/Users/49958944898/Documents/Codex/2026-11-13/referenced-chatgpt-conversation-this-is-an/work/";
 static double ready;
 static LobbySkyAnimate(){ready=EditorApplication.timeSinceStartup+4;EditorApplication.update+=Tick;}
 static void Tick(){if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.timeSinceStartup<ready||!File.Exists(Out+"animate.request"))return;File.Delete(Out+"animate.request");try{Apply();}catch(Exception e){File.WriteAllText(Out+"animate-result.txt",e.ToString());Debug.LogException(e);}}
 static float Hash(float a,float b){float n=Mathf.Sin(a*127.1f+b*311.7f)*43758.5453f;return n-Mathf.Floor(n);}
 static void Apply(){
  var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/Lobby.unity")throw new Exception("Abra o Lobby.");
  var mat=RenderSettings.skybox;if(!mat||mat.shader.name!="Lobby/Galaxy Sky")throw new Exception("Céu galáctico não encontrado.");
  if(!File.Exists(Out+"Lobby-before-sky-animation.unity"))EditorSceneManager.SaveScene(scene,Out+"Lobby-before-sky-animation.unity",true);
  Undo.RecordObject(mat,"Animação do céu");mat.SetFloat("_TwinkleStrength",.42f);mat.SetFloat("_DriftSpeed",.025f);mat.SetFloat("_MeteorInterval",14);mat.SetFloat("_PreviewTime",-1);EditorUtility.SetDirty(mat);
  var test=new Material(mat);var original=RenderSettings.skybox;RenderSettings.skybox=test;
  var report=new StringBuilder();
  try{
   var a=Render(test,0,new Vector3(0,.8f,1),"sky-animation-before.png");var b=Render(test,8,new Vector3(0,.8f,1),"sky-animation-after.png");int changed=Difference(a,b);report.AppendLine("Pixels alterados por movimento e cintilação: "+changed);if(changed<100)throw new Exception("Céu estático.");
   test.SetFloat("_TwinkleStrength",0);test.SetFloat("_DriftSpeed",0);
   int slot=0;while(Hash(slot,731)<.2f&&slot<20)slot++;
   float seed=Hash(slot,731),delay=2+Hash(slot,19)*5,life=1+Hash(slot,43)*.45f,age=life*.45f;
   float side=seed>.55f?1:-1;float lon=(Hash(slot,59)-.5f)*2.7f+side*(.28f+seed*.15f)*age;float lat=.70f+Hash(slot,83)*.55f-.30f*age;
   var dir=new Vector3(Mathf.Sin(lon)*Mathf.Cos(lat),Mathf.Sin(lat),Mathf.Cos(lon)*Mathf.Cos(lat));
   var noMeteor=Render(test,slot*14+delay-.2f,dir,"sky-meteor-before.png");var meteor=Render(test,slot*14+delay+age,dir,"sky-meteor.png");int streak=Difference(noMeteor,meteor);report.AppendLine("Pixels da estrela cadente: "+streak);if(streak<10)throw new Exception("Estrela cadente não detectada.");
   if(ShaderUtil.ShaderHasError(mat.shader)||!mat.shader.isSupported)throw new Exception("Falha no shader.");
   report.AppendLine("Shader compilado e suportado. Prévia restaurada para tempo automático.");
  }finally{RenderSettings.skybox=original;UnityEngine.Object.DestroyImmediate(test);}
  AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);SceneView.RepaintAll();File.WriteAllText(Out+"animate-result.txt","SUCCESS\n"+report);
 }
 static int Difference(Color32[] a,Color32[] b){int count=0;for(int i=0;i<a.Length;i++)if(Mathf.Abs(a[i].r-b[i].r)+Mathf.Abs(a[i].g-b[i].g)+Mathf.Abs(a[i].b-b[i].b)>12)count++;return count;}
 static Color32[] Render(Material mat,float time,Vector3 direction,string file){
  mat.SetFloat("_PreviewTime",time);var go=new GameObject("Prévia temporária / céu animado");var camera=go.AddComponent<Camera>();camera.transform.rotation=Quaternion.LookRotation(direction);camera.clearFlags=CameraClearFlags.Skybox;camera.cullingMask=0;camera.fieldOfView=80;var rt=new RenderTexture(1200,800,24);var previous=RenderTexture.active;
  try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var img=new Texture2D(1200,800,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,1200,800),0,0);img.Apply();var data=img.GetPixels32();File.WriteAllBytes(Out+file,img.EncodeToPNG());UnityEngine.Object.DestroyImmediate(img);return data;}
  finally{RenderTexture.active=previous;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(go);}
 }
}
