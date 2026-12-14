using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class SolarOutlineApply {
 const string Out="C:/Users/49958944898/Documents/Codex/2026-11-13/referenced-chatgpt-conversation-this-is-an/work/";
 static double ready;
 static SolarOutlineApply(){ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Tick;}
 static void Tick(){if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<ready||!File.Exists(Out+"outline.request"))return;File.Delete(Out+"outline.request");try{Run();}catch(Exception e){File.WriteAllText(Out+"outline-result.txt",e.ToString());Debug.LogException(e);}}
 static void Run(){var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/Lobby.unity")throw new Exception("Abra o Lobby.");var player=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ExternalSolarAura>(true)).Single();EditorSceneManager.SaveScene(scene,Out+"Lobby-before-thin-outline.unity",true);
  var shader=Shader.Find("Lobby/Thin Solar Body Outline");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Shader não compilou.");string path="Assets/02 - CENARIOS/LobbyPolish/Contorno fino do Sol.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);}mat.SetColor("_OutlineColor",new Color(1.7f,1.08f,.20f));mat.SetFloat("_OutlinePixels",1.4f);EditorUtility.SetDirty(mat);Undo.RecordObject(player,"Contorno fino do Sol");player.outlineMaterial=mat;player.RebuildOutline();if(player.outlines.Length<1)throw new Exception("Corpo não encontrado.");
  var p=player.transform.position;Preview(p+new Vector3(2,1.5f,-4.5f),p+Vector3.up);
  if(player.halo&&player.halo.gameObject.activeSelf)throw new Exception("Halo antigo ativo.");if(ShaderUtil.ShaderHasError(shader))throw new Exception("Erro ao renderizar.");AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Out+"outline-result.txt","SUCCESS\nHalo grande ocultado.\nContorno de 1.4 pixels em "+player.outlines.Length+" partes do corpo; ossos de animação compartilhados.\n");SceneView.RepaintAll();
 }
 static void Preview(Vector3 pos,Vector3 target){var g=new GameObject("Prévia temporária / contorno solar");var cam=g.AddComponent<Camera>();cam.transform.position=pos;cam.transform.LookAt(target);cam.fieldOfView=42;cam.farClipPlane=1500;cam.clearFlags=CameraClearFlags.Skybox;var data=g.AddComponent<UniversalAdditionalCameraData>();data.requiresDepthTexture=true;data.renderPostProcessing=true;var rt=new RenderTexture(1200,1100,24);var previous=RenderTexture.active;try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var img=new Texture2D(1200,1100,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,1200,1100),0,0);img.Apply();File.WriteAllBytes(Out+"thin-solar-outline.png",img.EncodeToPNG());UnityEngine.Object.DestroyImmediate(img);}finally{RenderTexture.active=previous;cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(g);}}
}
