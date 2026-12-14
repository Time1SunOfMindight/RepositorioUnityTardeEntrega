using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class CopyLobbyPortal
{
 const string Out="C:/Users/49958944898/Documents/Codex/2026-10-09/co/outputs/";
 const string Folder="Assets/02 - CENARIOS/Terra2/CopyLobbyPortal";static double ready;
 [InitializeOnLoadMethod]static void Init(){ready=EditorApplication.timeSinceStartup+4;EditorApplication.update+=Poll;}
 static void Poll(){if(!File.Exists("Logs/CopyLobbyPortal.request")){EditorApplication.update-=Poll;return;}if(Application.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isUpdating||EditorApplication.isCompiling||EditorApplication.timeSinceStartup<ready)return;EditorApplication.update-=Poll;File.Delete("Logs/CopyLobbyPortal.request");try{Run();}catch(Exception e){File.WriteAllText(Out+"verificacao-portal-lobby.txt",e.ToString());Debug.LogException(e);}}
 static Bounds BoundsOf(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 static Material Mat(string name,Color color){var path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.04f);EditorUtility.SetDirty(m);return m;}
 static void Preview(GameObject target,string filename,bool close){var bounds=BoundsOf(target);float span=Mathf.Max(bounds.size.x,bounds.size.z);var cam=new GameObject("Temporary hill preview").AddComponent<Camera>();cam.transform.position=bounds.center+(close?new Vector3(span*1.4f,span*.35f,span*.5f):new Vector3(-span*.15f,span,-span*.85f));cam.transform.LookAt(bounds.center);cam.fieldOfView=close?42:52;cam.farClipPlane=3000;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=close?new Color(.77f,.84f,.89f):new Color(.29f,.48f,.63f);var fog=RenderSettings.fog;RenderSettings.fog=false;var rt=new RenderTexture(1500,1000,24);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var img=new Texture2D(1500,1000,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,1500,1000),0,0);img.Apply();File.WriteAllBytes(Out+filename,img.EncodeToPNG());RenderTexture.active=null;cam.targetTexture=null;RenderSettings.fog=fog;UnityEngine.Object.DestroyImmediate(cam.gameObject);UnityEngine.Object.DestroyImmediate(img);UnityEngine.Object.DestroyImmediate(rt);}
 public static void Run(){
 var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/FaseTerra2.unity")throw new Exception("Cena incorreta");EditorSceneManager.SaveScene(scene,Out+"FaseTerra2-antes-portal-do-lobby.unity",true);var p=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Portal>(true)).First(p=>p.nomeDaCena=="Lobby");var old=p.transform.Find("Visual / portal do Lobby");if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);var lobby=EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity",OpenSceneMode.Additive);GameObject visual=null;
 try{var source=lobby.GetRootGameObjects().First(g=>g.name=="PortalTerra");var frame=source.transform.Find("group7_pasted__pPlatonic1");var inside=source.transform.Find("parte de dentro do portal");if(frame==null||inside==null)throw new Exception("Visual de origem incompleto");var b=BoundsOf(frame.gameObject);visual=new GameObject("Visual / portal do Lobby");SceneManager.MoveGameObjectToScene(visual,scene);visual.transform.position=b.center;
 foreach(var t in new[]{frame,inside}){var clone=UnityEngine.Object.Instantiate(t.gameObject);SceneManager.MoveGameObjectToScene(clone,scene);clone.transform.position=t.position;clone.transform.rotation=t.rotation;clone.transform.localScale=t.lossyScale;clone.transform.SetParent(visual.transform,true);foreach(var portal in clone.GetComponentsInChildren<Portal>(true))UnityEngine.Object.DestroyImmediate(portal);foreach(var collider in clone.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(collider);foreach(var rb in clone.GetComponentsInChildren<Rigidbody>(true))UnityEngine.Object.DestroyImmediate(rb);}
 visual.transform.rotation=Quaternion.Euler(0,90,0);visual.transform.localScale=Vector3.one*.55f;visual.transform.position=new Vector3(p.transform.position.x+2.2f,14.48f+b.size.y*.55f*.5f,p.transform.position.z);visual.transform.SetParent(p.transform,true);
 }finally{EditorSceneManager.CloseScene(lobby,true);SceneManager.SetActiveScene(scene);}
 var renderer=p.GetComponent<Renderer>();if(renderer!=null)renderer.enabled=false;p.nomeDaCena="Lobby";p.cenaLoading="Loading";EditorUtility.SetDirty(p);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Preview(visual,"portal-do-lobby-no-templo.png",true);File.WriteAllText(Out+"verificacao-portal-lobby.txt","SUCCESS\nMoldura e efeitos copiados de PortalTerra da cena Lobby.\nTamanho ajustado a porta do templo.\nCube visual oculto; Loading -> Lobby e trigger externo preservados.\nCena salva.");
 }
}

