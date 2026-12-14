using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class IslandTrees
{
 const string Output="C:/Users/49958944898/Documents/Codex/2026-10-09/co/outputs/";
 static double ready; [InitializeOnLoadMethod]static void Init(){ready=EditorApplication.timeSinceStartup+5;EditorApplication.update+=Poll;} static void Poll(){if(!File.Exists("Logs/IslandTrees.request")){EditorApplication.update-=Poll;return;}if(Application.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<ready)return;EditorApplication.update-=Poll;File.Delete("Logs/IslandTrees.request");try{Run();}catch(Exception e){File.WriteAllText(Output+"verificacao-arvores-ilhas.txt",e.ToString());Debug.LogException(e);}}
 static Bounds BoundsOf(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 public static void Run()
 {
  var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/FaseTerra2.unity")throw new Exception("Cena incorreta");
  if(!File.Exists(Output+"FaseTerra2-antes-arvores-nas-ilhas.unity"))EditorSceneManager.SaveScene(scene,Output+"FaseTerra2-antes-arvores-nas-ilhas.unity",true);
  var roots=scene.GetRootGameObjects();var original=roots.FirstOrDefault(g=>g.name=="Backup desativado / arvores anteriores");if(original!=null){original.SetActive(true);original.name="Bosque de outono / árvores do Lobby";}
  foreach(var wrong in roots.Where(g=>g.name=="Bosque / Low Poly Tree Pack"))UnityEngine.Object.DestroyImmediate(wrong);
  var islands=roots.First(g=>g.name=="Ilhas ao redor do mundo / Mountain");var paths=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/04 - PACOTES/BrokenVector/LowPolyTreePack/Prefabs"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.Contains("Tree Type3 ")||p.Contains("Tree Type4 ")||p.Contains("Tree Type1 ")).OrderBy(p=>p).ToArray();
  var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/02 - CENARIOS/Terra2/TreeReplacement/LowPolyTreePack-Normal-URP.mat");if(paths.Length==0||mat==null)throw new Exception("Pacote indisponivel");
  Physics.SyncTransforms();var random=new System.Random(5786612);int total=0;var report=new System.Text.StringBuilder();
  foreach(Transform island in islands.transform)
  {
   var previous=island.Find("Arvores / Low Poly Tree Pack");if(previous!=null)UnityEngine.Object.DestroyImmediate(previous.gameObject);
   var colliders=island.GetComponentsInChildren<MeshCollider>();var bounds=BoundsOf(island.gameObject);var group=new GameObject("Arvores / Low Poly Tree Pack");group.transform.SetParent(island,false);var planted=new List<Vector3>();
   for(int attempt=0;attempt<1500&&planted.Count<10;attempt++)
   {
    float x=Mathf.Lerp(bounds.min.x,bounds.max.x,(float)random.NextDouble());float z=Mathf.Lerp(bounds.min.z,bounds.max.z,(float)random.NextDouble());var ray=new Ray(new Vector3(x,bounds.max.y+10,z),Vector3.down);RaycastHit best=default;bool found=false;
    foreach(var collider in colliders)if(collider.Raycast(ray,out var h,bounds.size.y+30)&&(!found||h.point.y>best.point.y)){best=h;found=true;}
    if(!found||best.point.y<1.2f||best.normal.y<.72f||best.point.y>bounds.min.y+bounds.size.y*.63f||planted.Any(p=>Vector3.Distance(p,best.point)<4.2f))continue;
    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(paths[total%paths.Length]);var tree=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);tree.transform.SetParent(group.transform,true);tree.transform.rotation=Quaternion.Euler(0,random.Next(360),0)*prefab.transform.rotation;var b=BoundsOf(tree);float height=4+(float)random.NextDouble()*3;tree.transform.localScale*=height/Mathf.Max(.001f,b.size.y);b=BoundsOf(tree);tree.transform.position+=new Vector3(best.point.x-b.center.x,best.point.y-b.min.y,best.point.z-b.center.z);tree.name="Arvore da ilha "+(planted.Count+1)+" / "+prefab.name;
    foreach(var r in tree.GetComponentsInChildren<Renderer>()){r.sharedMaterials=Enumerable.Repeat(mat,r.sharedMaterials.Length).ToArray();r.gameObject.isStatic=true;}foreach(var c in tree.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);
    var trunk=new GameObject("Tronco / colisao");trunk.transform.position=best.point+Vector3.up;trunk.transform.SetParent(tree.transform,true);var cc=trunk.AddComponent<CapsuleCollider>();cc.height=2;cc.radius=.25f;
    if(Mathf.Abs(BoundsOf(tree).min.y-best.point.y)>.01f)throw new Exception("Arvore sem apoio");planted.Add(best.point);total++;
   }
   if(planted.Count<3)throw new Exception("Poucos pontos de apoio em "+island.name+": "+planted.Count);report.AppendLine(island.name+": "+planted.Count+" arvores sobre a superficie.");
  }
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();var world=BoundsOf(islands);float span=Mathf.Max(world.size.x,world.size.z);var cam=new GameObject("Temporary island trees preview").AddComponent<Camera>();cam.transform.position=world.center+new Vector3(-span*.15f,span,-span*.85f);cam.transform.LookAt(world.center);cam.fieldOfView=52;cam.farClipPlane=3000;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.29f,.48f,.63f);
  var fog=RenderSettings.fog;RenderSettings.fog=false;var rt=new RenderTexture(1500,1000,24);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var img=new Texture2D(1500,1000,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,1500,1000),0,0);img.Apply();File.WriteAllBytes(Output+"arvores-nas-ilhas.png",img.EncodeToPNG());RenderTexture.active=null;cam.targetTexture=null;RenderSettings.fog=fog;UnityEngine.Object.DestroyImmediate(cam.gameObject);UnityEngine.Object.DestroyImmediate(img);UnityEngine.Object.DestroyImmediate(rt);
  File.WriteAllText(Output+"verificacao-arvores-ilhas.txt","SUCCESS\nArvores originais do mapa principal restauradas.\n"+total+" arvores Broken Vector nas 12 ilhas.\nApoio no solo verificado; materiais URP; cena salva.\n"+report);
 }
}


