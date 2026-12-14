using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class LobbyStyleGrass
{
 const string Out="C:/Users/49958944898/Documents/Codex/2026-10-09/co/outputs/";
 const string Folder="Assets/02 - CENARIOS/Terra2/LobbyStyleGrass";static double ready;
 [InitializeOnLoadMethod]static void Init(){ready=EditorApplication.timeSinceStartup+4;EditorApplication.update+=Poll;}
 static void Poll(){if(!File.Exists("Logs/LobbyStyleGrass.request")){EditorApplication.update-=Poll;return;}if(Application.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isUpdating||EditorApplication.isCompiling||EditorApplication.timeSinceStartup<ready)return;EditorApplication.update-=Poll;File.Delete("Logs/LobbyStyleGrass.request");try{Run();}catch(Exception e){File.WriteAllText(Out+"verificacao-grama-alta.txt",e.ToString());Debug.LogException(e);}}
 static Bounds BoundsOf(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 static Material Mat(string name,Color color){var path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.04f);EditorUtility.SetDirty(m);return m;}
 static void Preview(GameObject target,string filename,bool close){var bounds=BoundsOf(target);float span=Mathf.Max(bounds.size.x,bounds.size.z);var cam=new GameObject("Temporary hill preview").AddComponent<Camera>();cam.transform.position=bounds.center+(close?new Vector3(-span*.9f,span*.65f,-span*1.1f):new Vector3(-span*.15f,span,-span*.85f));cam.transform.LookAt(bounds.center);cam.fieldOfView=close?42:52;cam.farClipPlane=3000;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=close?new Color(.77f,.84f,.89f):new Color(.29f,.48f,.63f);var fog=RenderSettings.fog;RenderSettings.fog=false;var rt=new RenderTexture(1500,1000,24);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var img=new Texture2D(1500,1000,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,1500,1000),0,0);img.Apply();File.WriteAllBytes(Out+filename,img.EncodeToPNG());RenderTexture.active=null;cam.targetTexture=null;RenderSettings.fog=fog;UnityEngine.Object.DestroyImmediate(cam.gameObject);UnityEngine.Object.DestroyImmediate(img);UnityEngine.Object.DestroyImmediate(rt);}
 public static void Run(){
 var previousActive=SceneManager.GetActiveScene();var scene=SceneManager.GetSceneByPath("Assets/Scenes/FaseTerra2.unity");bool opened=!scene.isLoaded;if(opened)scene=EditorSceneManager.OpenScene("Assets/Scenes/FaseTerra2.unity",OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);EditorSceneManager.SaveScene(scene,Out+"FaseTerra2-antes-grama-alta.unity",true);
 var old=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="Grama espalhada / ilha principal");if(old!=null)UnityEngine.Object.DestroyImmediate(old);
 var grounds=scene.GetRootGameObjects().Where(g=>g.name.StartsWith("Chao de preenchimento / base das plataformas")).SelectMany(g=>g.GetComponentsInChildren<MeshCollider>()).Where(c=>c.enabled&&c.gameObject.activeInHierarchy).ToArray();if(grounds.Length==0)throw new Exception("Chao principal ausente");
 var bounds=grounds[0].bounds;foreach(var c in grounds)bounds.Encapsulate(c.bounds);
 var obstacles=scene.GetRootGameObjects().Where(g=>!g.name.StartsWith("Chao de preenchimento")&&!g.name.StartsWith("Oceano")&&!g.name.StartsWith("Ilhas de floresta")).SelectMany(g=>g.GetComponentsInChildren<Renderer>()).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).Select(r=>r.bounds).ToArray();
 var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/02 - CENARIOS/Objetos/Grama.mb");if(prefab==null)throw new Exception("Grama ausente");var root=new GameObject("Grama espalhada / ilha principal");var rand=new System.Random(830271);Physics.SyncTransforms();int count=0;var occupied=new List<Vector3>();
 for(int attempt=0;attempt<100000&&count<6500;attempt++){
 float x=Mathf.Lerp(bounds.min.x,bounds.max.x,(float)rand.NextDouble()),z=Mathf.Lerp(bounds.min.z,bounds.max.z,(float)rand.NextDouble());float noise=Mathf.PerlinNoise(x*.075f+13,z*.075f+27);if(rand.NextDouble()>Mathf.Lerp(.65f,1f,noise))continue;
 var ray=new Ray(new Vector3(x,bounds.max.y+50,z),Vector3.down);RaycastHit best=new RaycastHit();bool found=false;foreach(var c in grounds){if(c.Raycast(ray,out var hit,200)&&hit.normal.y>.88f&&(!found||hit.point.y>best.point.y)){best=hit;found=true;}}if(!found)continue;
 var p=best.point;if(obstacles.Any(b=>p.x>b.min.x-.9f&&p.x<b.max.x+.9f&&p.z>b.min.z-.9f&&p.z<b.max.z+.9f&&b.max.y>p.y+.15f&&b.min.y<p.y+2f))continue;
 if(occupied.Any(q=>(q-p).sqrMagnitude<.32f))continue;
 bool edge=false;foreach(var offset in new[]{Vector3.left,Vector3.right,Vector3.forward,Vector3.back}){var check=new Ray(p+offset*.9f+Vector3.up*2,Vector3.down);if(!grounds.Any(c=>c.Raycast(check,out var h,3)&&Mathf.Abs(h.point.y-p.y)<.15f)){edge=true;break;}}if(edge)continue;
 var grass=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);grass.transform.SetParent(root.transform,true);grass.transform.rotation=Quaternion.Euler(0,rand.Next(360),0)*prefab.transform.rotation;var bnd=BoundsOf(grass);grass.transform.localScale*=(1.1f+(float)rand.NextDouble()*.5f)/Mathf.Max(.001f,bnd.size.y);bnd=BoundsOf(grass);grass.transform.position+=new Vector3(p.x-bnd.center.x,p.y-bnd.min.y-.015f,p.z-bnd.center.z);foreach(var r in grass.GetComponentsInChildren<Renderer>())r.gameObject.isStatic=true;grass.name="Tufo de grama "+(++count);occupied.Add(p);
 }
 if(count<100)throw new Exception("Pouca area de chao livre: "+count);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Preview(root,"grama-alta-ilha-principal.png",false);File.WriteAllText(Out+"verificacao-grama-alta.txt","SUCCESS\n"+count+" tufos da grama existente no chao principal.\nBordas, pontes, plataformas e ilhas externas excluidas.\nCena salva.");if(opened)EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(previousActive);
 }
}
