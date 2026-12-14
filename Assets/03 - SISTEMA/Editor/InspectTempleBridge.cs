using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class InspectTempleBridge
{
 const string Out="C:/Users/49958944898/Documents/Codex/2026-10-09/co/outputs/";
 const string Folder="Assets/02 - CENARIOS/Terra2/InspectTempleBridge";static double ready;
 [InitializeOnLoadMethod]static void Init(){ready=EditorApplication.timeSinceStartup+4;EditorApplication.update+=Poll;}
 static void Poll(){if(!File.Exists("Logs/InspectTempleBridge.request")){EditorApplication.update-=Poll;return;}if(Application.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isUpdating||EditorApplication.isCompiling||EditorApplication.timeSinceStartup<ready)return;EditorApplication.update-=Poll;File.Delete("Logs/InspectTempleBridge.request");try{Run();}catch(Exception e){File.WriteAllText(Out+"ponte-inspecao.txt",e.ToString());Debug.LogException(e);}}
 static Bounds BoundsOf(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 static Material Mat(string name,Color color){var path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.04f);EditorUtility.SetDirty(m);return m;}
 static void Preview(GameObject target,string filename,bool close){var bounds=BoundsOf(target);float span=Mathf.Max(bounds.size.x,bounds.size.z);var cam=new GameObject("Temporary hill preview").AddComponent<Camera>();cam.transform.position=bounds.center+(close?new Vector3(-span*.9f,span*.65f,-span*1.1f):new Vector3(-span*.15f,span,-span*.85f));cam.transform.LookAt(bounds.center);cam.fieldOfView=close?42:52;cam.farClipPlane=3000;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=close?new Color(.77f,.84f,.89f):new Color(.29f,.48f,.63f);var fog=RenderSettings.fog;RenderSettings.fog=false;var rt=new RenderTexture(1500,1000,24);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var img=new Texture2D(1500,1000,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,1500,1000),0,0);img.Apply();File.WriteAllBytes(Out+filename,img.EncodeToPNG());RenderTexture.active=null;cam.targetTexture=null;RenderSettings.fog=fog;UnityEngine.Object.DestroyImmediate(cam.gameObject);UnityEngine.Object.DestroyImmediate(img);UnityEngine.Object.DestroyImmediate(rt);}
 public static void Run(){
 var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/FaseTerra2.unity")throw new Exception("Abra FaseTerra2");EditorSceneManager.SaveScene(scene,Out+"FaseTerra2-antes-ponte-templo.unity",true);var old=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="Grama espalhada / ilha principal");if(old!=null)UnityEngine.Object.DestroyImmediate(old);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 var rows=new List<string>();foreach(var g in scene.GetRootGameObjects()){rows.Add("ROOT "+g.name+" "+g.transform.position);foreach(var r in g.GetComponentsInChildren<Renderer>()){var mf=r.GetComponent<MeshFilter>();if(g.name.StartsWith("Percurso")|| (mf&&AssetDatabase.GetAssetPath(mf.sharedMesh).ToLower().Contains("stairs")))rows.Add(r.name+" | pos="+r.transform.position+" | bounds="+r.bounds.center+" size="+r.bounds.size+" | mesh="+(mf?AssetDatabase.GetAssetPath(mf.sharedMesh):"")+" | mats="+string.Join(",",r.sharedMaterials.Select(m=>m?AssetDatabase.GetAssetPath(m):"null")));}}File.WriteAllLines(Out+"ponte-inspecao.txt",rows);
 }
}
