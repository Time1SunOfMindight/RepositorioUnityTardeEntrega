using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class LobbyPhotoMedallions {
 const string Out="C:/Users/49958944898/Documents/Codex/2026-11-13/referenced-chatgpt-conversation-this-is-an/work/";
 static double ready;
 static LobbyPhotoMedallions(){ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Tick;}
 static void Tick(){if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.timeSinceStartup<ready)return;if(File.Exists(Out+"photos-apply.request")){File.Delete(Out+"photos-apply.request");try{Apply();}catch(Exception e){File.WriteAllText(Out+"photos-result.txt",e.ToString());Debug.LogException(e);}return;}if(!File.Exists(Out+"photos-inspect.request"))return;File.Delete(Out+"photos-inspect.request");try{Inspect();}catch(Exception e){File.WriteAllText(Out+"photos-inspect.txt",e.ToString());}}
 const string Folder="Assets/02 - CENARIOS/LobbyPolish";
 struct Photo {public string name,path;public float x,y,rx,ry;public Photo(string n,string p,float cx,float cy,float ax,float ay){name=n;path=p;x=cx;y=cy;rx=ax;ry=ay;}}
 static readonly Photo[] Photos={
  new Photo("Terra",Folder+"/Foto Terra.jpg",512,511.5f,454,452),
  new Photo("Venus",Folder+"/Foto Venus.png",597,344.5f,274,274),
  new Photo("Jupiter",Folder+"/Foto Jupiter.png",276.5f,272,247,247),
  new Photo("Urano",Folder+"/Foto Urano.png",320,322,292,291),
  new Photo("Marte","",625.5f,627,528,527)
 };
 static float Brightness(Texture2D texture,Vector4 crop,float gain){double sum=0;int count=0;for(int y=0;y<70;y++)for(int x=0;x<70;x++){float u=(x+.5f)/70,v=(y+.5f)/70;if((u-.5f)*(u-.5f)+(v-.5f)*(v-.5f)>.23f)continue;var c=texture.GetPixelBilinear(u*crop.x+crop.z,v*crop.y+crop.w).linear;c.r=Mathf.LinearToGammaSpace(Mathf.Clamp01(c.r*gain/(1+c.r*(gain-1))));c.g=Mathf.LinearToGammaSpace(Mathf.Clamp01(c.g*gain/(1+c.g*(gain-1))));c.b=Mathf.LinearToGammaSpace(Mathf.Clamp01(c.b*gain/(1+c.b*(gain-1))));sum+=c.r*.2126+c.g*.7152+c.b*.0722;count++;}return (float)(sum/count);}
 static void Apply(){
  var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/Lobby.unity")throw new Exception("Abra o Lobby.");
  var shader=Shader.Find("Lobby/Planet Photograph");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Shader das fotos ausente ou com erro.");
  var badges=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<LobbyPlanetEmblem>(true)).ToArray();var mars=badges.Single(m=>m.name=="Emblema / Marte");
  var marsPhoto=mars.transform.Find("Planeta").GetComponent<Renderer>().sharedMaterial;string marsPath=AssetDatabase.GetAssetPath(marsPhoto.mainTexture);
  if(!File.Exists(Out+"Lobby-before-photo-medallions.unity"))EditorSceneManager.SaveScene(scene,Out+"Lobby-before-photo-medallions.unity",true);
  Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Medalhões fotográficos / referência Marte");
  var sheet=new Texture2D(512*5,512,TextureFormat.RGB24,false);var report=new StringBuilder();int index=0;
  foreach(var photo in Photos){
   var badge=badges.Single(m=>m.name=="Emblema / "+photo.name);
   if(badge!=mars){Undo.RecordObject(badge.transform,"Escala do emblema");badge.transform.localScale=mars.transform.localScale;foreach(Transform original in mars.transform){var child=badge.transform.Find(original.name);if(!child)continue;Undo.RecordObject(child,"Encaixe do medalhão");child.localPosition=original.localPosition;child.localRotation=original.localRotation;child.localScale=original.localScale;}}
   string path=photo.name=="Marte"?marsPath:photo.path;var importer=(TextureImporter)AssetImporter.GetAtPath(path);if(!importer)throw new Exception("Foto ausente: "+path);
   importer.sRGBTexture=true;importer.mipmapEnabled=true;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Trilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.anisoLevel=8;importer.SaveAndReimport();
   var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);tex.LoadImage(File.ReadAllBytes(path));
   float rx=photo.rx*.985f,ry=photo.ry*.985f;var crop=new Vector4(2*rx/tex.width,2*ry/tex.height,(photo.x-rx)/tex.width,(tex.height-photo.y-ry)/tex.height);
   float lo=.1f,hi=8;for(int n=0;n<23;n++){float gain=(lo+hi)*.5f;if(Brightness(tex,crop,gain)<.43f)lo=gain;else hi=gain;}float exposure=(lo+hi)*.5f;float average=Brightness(tex,crop,exposure);
   int badEdge=0;for(int n=0;n<360;n++){float angle=n*Mathf.Deg2Rad;float u=.5f+.499f*Mathf.Cos(angle),v=.5f+.499f*Mathf.Sin(angle);var pixel=tex.GetPixelBilinear(u*crop.x+crop.z,v*crop.y+crop.w);if(pixel.a<.9f||Mathf.Max(pixel.r,pixel.g,pixel.b)<.035f)badEdge++;}
   UnityEngine.Object.DestroyImmediate(tex);if(badEdge>3)throw new Exception(photo.name+" apresenta fundo no círculo: "+badEdge);
   var matPath=Folder+"/Fotografia "+photo.name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,matPath);}else Undo.RecordObject(mat,"Enquadrar fotografia");
   mat.SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>(path));mat.SetVector("_PhotoCrop",crop);mat.SetFloat("_Exposure",exposure);EditorUtility.SetDirty(mat);
   var renderer=badge.transform.Find("Planeta").GetComponent<Renderer>();Undo.RecordObject(renderer,"Fotografia do planeta");renderer.sharedMaterial=mat;
   PreviewPortal(badge,photo.name);var pixels=PreviewBadge(badge,photo.name);sheet.SetPixels(index*512,0,512,512,pixels);index++;
   report.AppendLine(photo.name+": brilho="+average.ToString("F4")+" exposição="+exposure.ToString("F3")+" bordas com fundo="+badEdge+" crop="+crop+" foto="+path);
  }
  sheet.Apply();File.WriteAllBytes(Out+"medalhoes-fotograficos.png",sheet.EncodeToPNG());UnityEngine.Object.DestroyImmediate(sheet);
  foreach(var badge in badges.Where(b=>b.name!="Emblema / Boss"))foreach(Transform original in mars.transform){var child=badge.transform.Find(original.name);if(child.localPosition!=original.localPosition||child.localScale!=original.localScale||child.localRotation!=original.localRotation)throw new Exception("Encaixe divergente "+badge.name);}
  if(ShaderUtil.ShaderHasError(shader))throw new Exception("Erro ao renderizar shader.");
  Undo.CollapseUndoOperations(group);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);SceneView.RepaintAll();File.WriteAllText(Out+"photos-result.txt","SUCCESS\n"+report);
 }
 static void PreviewPortal(LobbyPlanetEmblem badge,string name){
  var g=new GameObject("Prévia temporária / portal");var cam=g.AddComponent<Camera>();var target=badge.transform.Find("Planeta").position-Vector3.up*1.6f;cam.transform.position=target-badge.transform.forward*13-Vector3.up;cam.transform.LookAt(target);cam.fieldOfView=49;cam.clearFlags=CameraClearFlags.Skybox;cam.nearClipPlane=.1f;cam.farClipPlane=1500;
  var data=g.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();data.requiresDepthTexture=true;data.renderPostProcessing=true;
  var rt=new RenderTexture(1000,1000,24);var previous=RenderTexture.active;
  try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var image=new Texture2D(1000,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1000,1000),0,0);image.Apply();File.WriteAllBytes(Out+"portal-foto-"+name+".png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);}
  finally{RenderTexture.active=previous;cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(g);}
 }
 static Color[] PreviewBadge(LobbyPlanetEmblem badge,string name){
  var all=badge.GetComponentsInChildren<Transform>(true);var layers=all.Select(t=>t.gameObject.layer).ToArray();for(int n=0;n<all.Length;n++)all[n].gameObject.layer=31;
  var g=new GameObject("Prévia temporária / medalhão");var cam=g.AddComponent<Camera>();var target=badge.transform.Find("Planeta").position;cam.transform.position=target-badge.transform.forward*5;cam.transform.rotation=Quaternion.LookRotation(badge.transform.forward);cam.orthographic=true;cam.orthographicSize=.95f;cam.cullingMask=1<<31;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.07f,.08f,.10f);cam.nearClipPlane=.1f;cam.farClipPlane=10;
  var rt=new RenderTexture(512,512,24);var previous=RenderTexture.active;
  try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var image=new Texture2D(512,512,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,512,512),0,0);image.Apply();File.WriteAllBytes(Out+"medalhao-"+name+".png",image.EncodeToPNG());var pixels=image.GetPixels();UnityEngine.Object.DestroyImmediate(image);return pixels;}
  finally{for(int n=0;n<all.Length;n++)all[n].gameObject.layer=layers[n];RenderTexture.active=previous;cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(g);}
 }
 static void Inspect(){var s=SceneManager.GetActiveScene();var b=new StringBuilder();b.AppendLine(s.path+" dirty="+s.isDirty);foreach(var marker in s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<LobbyPlanetEmblem>(true))){b.AppendLine("EMBLEM "+marker.name+" target="+marker.portal?.name+" dest="+marker.destination);foreach(var t in marker.GetComponentsInChildren<Transform>(true)){b.AppendLine(t.name+" localpos="+t.localPosition.ToString("F5")+" worldpos="+t.position.ToString("F5")+" scale="+t.localScale.ToString("F5")+" rotation="+t.eulerAngles);var r=t.GetComponent<Renderer>();if(r){b.AppendLine("bounds="+r.bounds+" mat="+AssetDatabase.GetAssetPath(r.sharedMaterial)+" shader="+r.sharedMaterial?.shader.name);foreach(var m in r.sharedMaterials)if(m){b.AppendLine(" texture="+AssetDatabase.GetAssetPath(m.mainTexture)+" UVscale="+m.mainTextureScale+" UVoffset="+m.mainTextureOffset+" color="+m.color);}}}}File.WriteAllText(Out+"photos-inspect.txt",b.ToString());}
}


