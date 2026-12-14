using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class LobbyGalaxyApply {
 const string Out="C:/Users/49958944898/Documents/Codex/2026-11-13/referenced-chatgpt-conversation-this-is-an/work/";
 const string Folder="Assets/01 - ARTE E CEU/Ceu";
 static double ready;
 static LobbyGalaxyApply(){ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Tick;}
 static void Tick(){
  if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<ready)return;
  if(!File.Exists(Out+"sky.request"))return;File.Delete(Out+"sky.request");
  try{Apply();}catch(Exception e){File.WriteAllText(Out+"sky-result.txt",e.ToString());Debug.LogException(e);}
 }
 static void Apply(){
  var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/Lobby.unity")throw new Exception("O Lobby precisa estar aberto.");
  if(!File.Exists(Out+"Lobby-before-galaxy.unity"))EditorSceneManager.SaveScene(scene,Out+"Lobby-before-galaxy.unity",true);
  var text=new StringBuilder();text.AppendLine("Sky anterior: "+AssetDatabase.GetAssetPath(RenderSettings.skybox));
  text.AppendLine("Luz direcional preservada: "+(RenderSettings.sun?RenderSettings.sun.intensity.ToString():"nenhuma"));
  var path=Folder+"/LobbyGalaxyPanorama.png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Default;importer.sRGBTexture=true;importer.mipmapEnabled=true;importer.wrapModeU=TextureWrapMode.Repeat;importer.wrapModeV=TextureWrapMode.Clamp;importer.maxTextureSize=4096;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
  var shader=Shader.Find("Lobby/Galaxy Sky");if(!shader||!shader.isSupported||ShaderUtil.ShaderHasError(shader))throw new Exception("Shader do céu não compilou.");
  string matPath=Folder+"/Ceu do Lobby - Galaxia.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,matPath);}else Undo.RecordObject(mat,"Céu galáctico");
  mat.SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>(path));mat.SetFloat("_Exposure",1.1f);mat.SetFloat("_Azimuth",0);mat.SetFloat("_ElevationOffset",50);EditorUtility.SetDirty(mat);
  RenderSettings.skybox=mat;
  RenderSettings.ambientMode=AmbientMode.Trilight;
  RenderSettings.ambientSkyColor=new Color(.52f,.60f,.78f);
  RenderSettings.ambientEquatorColor=new Color(.22f,.27f,.36f);
  RenderSettings.ambientGroundColor=new Color(.10f,.12f,.17f);
  RenderSettings.fogColor=new Color(.075f,.095f,.15f);RenderSettings.fogDensity=.0018f;
  var root=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="Lobby / emblemas, neblina e limites");
  if(root){var fog=root.GetComponentsInChildren<Renderer>().FirstOrDefault(r=>r.name=="Neblina / profundidade da floresta");if(fog){string fogPath="Assets/02 - CENARIOS/LobbyPolish/Neblina Galaxia.mat";var mist=AssetDatabase.LoadAssetAtPath<Material>(fogPath);if(!mist){mist=new Material(fog.sharedMaterial);AssetDatabase.CreateAsset(mist,fogPath);}mist.SetColor("_MistColor",new Color(.18f,.24f,.34f));Undo.RecordObject(fog,"Neblina noturna");fog.sharedMaterial=mist;EditorUtility.SetDirty(mist);}}
  foreach(var cam in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>(true))){Undo.RecordObject(cam,"Fundo galáctico");cam.clearFlags=CameraClearFlags.Skybox;var overrideSky=cam.GetComponent<Skybox>();if(overrideSky){Undo.RecordObject(overrideSky,"Céu da câmera");overrideSky.material=mat;}}
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  Preview(new Vector3(-117,6,370),new Vector3(-126,22,398),"sky-lobby.png",70);
  Preview(new Vector3(-118,7,352),new Vector3(-118,85,405),"sky-up.png",75);
  text.AppendLine("SUCCESS: céu galáctico atribuído ao Lobby; shader sem erros.");
  text.AppendLine("Medalhões: "+(root?root.GetComponentsInChildren<LobbyPlanetEmblem>().Length:0));
  text.AppendLine("Colliders: "+(root?root.GetComponentsInChildren<BoxCollider>().Length:0));
  File.WriteAllText(Out+"sky-result.txt",text.ToString());
  if(SceneView.lastActiveSceneView){SceneView.lastActiveSceneView.LookAt(new Vector3(-118,15,390),Quaternion.Euler(-23,0,0),38);SceneView.lastActiveSceneView.Repaint();}
 }
 static void Preview(Vector3 p,Vector3 target,string file,float fov){
  var g=new GameObject("Prévia temporária / galáxia");var cam=g.AddComponent<Camera>();cam.transform.position=p;cam.transform.LookAt(target);cam.fieldOfView=fov;cam.farClipPlane=1500;cam.nearClipPlane=.1f;cam.clearFlags=CameraClearFlags.Skybox;
  var data=g.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();data.requiresDepthTexture=true;data.renderPostProcessing=true;
  var rt=new RenderTexture(1500,1000,24);var previous=RenderTexture.active;
  try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var image=new Texture2D(1500,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1500,1000),0,0);image.Apply();File.WriteAllBytes(Out+file,image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);}
  finally{RenderTexture.active=previous;cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(g);}
 }
}
