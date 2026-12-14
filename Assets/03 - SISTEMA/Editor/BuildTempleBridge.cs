using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class BuildTempleBridge
{
 const string Out="C:/Users/49958944898/Documents/Codex/2026-10-09/co/outputs/";
 const string Folder="Assets/02 - CENARIOS/Terra2/BuildTempleBridge";static double ready;
 [InitializeOnLoadMethod]static void Init(){ready=EditorApplication.timeSinceStartup+4;EditorApplication.update+=Poll;}
 static void Poll(){if(!File.Exists("Logs/BuildTempleBridge.request")){EditorApplication.update-=Poll;return;}if(Application.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isUpdating||EditorApplication.isCompiling||EditorApplication.timeSinceStartup<ready)return;EditorApplication.update-=Poll;File.Delete("Logs/BuildTempleBridge.request");try{Run();}catch(Exception e){File.WriteAllText(Out+"verificacao-ponte-final.txt",e.ToString());Debug.LogException(e);}}
 static Bounds BoundsOf(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 static Material Mat(string name,Color color){var path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.04f);EditorUtility.SetDirty(m);return m;}
 static void Preview(GameObject target,string filename,bool close){var bounds=BoundsOf(target);float span=Mathf.Max(bounds.size.x,bounds.size.z);var cam=new GameObject("Temporary hill preview").AddComponent<Camera>();cam.transform.position=bounds.center+(close?new Vector3(-span*.9f,span*.65f,-span*1.1f):new Vector3(-span*.15f,span,-span*.85f));cam.transform.LookAt(bounds.center);cam.fieldOfView=close?42:52;cam.farClipPlane=3000;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=close?new Color(.77f,.84f,.89f):new Color(.29f,.48f,.63f);var fog=RenderSettings.fog;RenderSettings.fog=false;var rt=new RenderTexture(1500,1000,24);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var img=new Texture2D(1500,1000,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,1500,1000),0,0);img.Apply();File.WriteAllBytes(Out+filename,img.EncodeToPNG());RenderTexture.active=null;cam.targetTexture=null;RenderSettings.fog=fog;UnityEngine.Object.DestroyImmediate(cam.gameObject);UnityEngine.Object.DestroyImmediate(img);UnityEngine.Object.DestroyImmediate(rt);}
 public static void Run(){
 var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/FaseTerra2.unity")throw new Exception("Cena incorreta");EditorSceneManager.SaveScene(scene,Out+"FaseTerra2-antes-da-ponte-final.unity",true);var old=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="Ponte final / acesso ao templo");if(old!=null)UnityEngine.Object.DestroyImmediate(old);var root=new GameObject("Ponte final / acesso ao templo");var wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/02 - CENARIOS/Terra2/ScenarioPolish/Material-17.mat");var rail=AssetDatabase.LoadAssetAtPath<Material>("Assets/02 - CENARIOS/Terra2/ScenarioPolish/Material-15.mat");var post=AssetDatabase.LoadAssetAtPath<Material>("Assets/02 - CENARIOS/Terra2/ScenarioPolish/Material-16.mat");
 Vector3 start=new Vector3(15.5f,7f,-32.2f),end=new Vector3(-10.7f,8.89148f,-32.2f);Vector3 direction=(end-start).normalized,right=Vector3.Cross(Vector3.up,direction).normalized;float length=Vector3.Distance(start,end),width=4.8f;var rotation=Quaternion.LookRotation(direction,Vector3.up);
 GameObject Box(string name,Vector3 point,Vector3 scale,Material mat,Quaternion rot){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(root.transform,false);g.transform.position=point;g.transform.rotation=rot;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=mat;g.isStatic=true;return g;}
 int n=Mathf.CeilToInt(length/1.1f);for(int i=0;i<n;i++){var p=Vector3.Lerp(start,end,(i+.5f)/n);Box("Tablado "+(i+1),p-Vector3.up*.16f,new Vector3(width,.32f,length/n+.035f),wood,rotation);}for(int side=-1;side<=1;side+=2){Vector3 a=start+right*side*(width*.5f-.12f),b=end+right*side*(width*.5f-.12f);Box("Corrimao "+side,(a+b)*.5f+Vector3.up*.9f,new Vector3(.16f,.22f,length),rail,rotation);int steps=Mathf.CeilToInt(length/3);for(int j=0;j<=steps;j++)Box("Poste "+side+" / "+j,Vector3.Lerp(a,b,j/(float)steps)+Vector3.up*.52f,new Vector3(.26f,1.15f,.26f),post,Quaternion.identity);}
 var route=scene.GetRootGameObjects().First(g=>g.name.StartsWith("Percurso"));int cleared=0;foreach(var r in route.GetComponentsInChildren<Renderer>().Where(r=>r.name=="Arena-4 / borda")){var b=r.bounds;if(b.min.x<16&&b.max.x>12&&b.min.z<-29.5f&&b.max.z>-34.9f){r.gameObject.SetActive(false);cleared++;}}
 Physics.SyncTransforms();var colliders=root.GetComponentsInChildren<BoxCollider>();for(int i=0;i<=n;i++){var p=Vector3.Lerp(start,end,i/(float)n);if(!colliders.Any(c=>c.Raycast(new Ray(p+Vector3.up*2,Vector3.down),out var hit,4)))throw new Exception("Falha no piso da ponte");}
 EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Preview(root,"ponte-final-templo.png",true);File.WriteAllText(Out+"verificacao-ponte-final.txt","SUCCESS\nPonte de "+length.ToString("F1")+"m por "+width+"m.\nPiso continuo com colisao verificado em "+(n+1)+" pontos.\nCorrimaos e postes; abertura na arena: "+cleared+".\nCena salva.");
 }
}

