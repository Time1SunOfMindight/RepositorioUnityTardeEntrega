using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class ReplaceTrees
{
 const string Pack="Assets/04 - PACOTES/BrokenVector/LowPolyTreePack";
 const string Folder="Assets/02 - CENARIOS/Terra2/TreeReplacement";
 const string Output="C:/Users/49958944898/Documents/Codex/2026-10-09/co/outputs/";
 [InitializeOnLoadMethod]static void Init(){EditorApplication.delayCall+=()=>{if(!File.Exists("Logs/ReplaceTrees.request"))return;File.Delete("Logs/ReplaceTrees.request");try{Run();}catch(Exception e){File.WriteAllText(Output+"verificacao-arvores.txt",e.ToString());Debug.LogException(e);}};}
 static Bounds BoundsOf(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();if(rs.Length==0)throw new Exception("Arvore sem renderer: "+g.name);var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 public static void Run()
 {
  var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/FaseTerra2.unity")throw new Exception("Abra FaseTerra2");
  var original=scene.GetRootGameObjects().First(g=>g.name.StartsWith("Bosque de outono /"));var trees=original.transform.Cast<Transform>().Where(t=>t.GetComponentsInChildren<Renderer>().Length>0).ToArray();if(trees.Length==0)throw new Exception("Bosque sem arvores");
  var paths=AssetDatabase.FindAssets("t:Prefab",new[]{Pack+"/Prefabs"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.Contains("Tree Type3 ")||p.Contains("Tree Type4 ")||p.Contains("Tree Type5 ")||p.Contains("Tree Type1 ")).OrderBy(p=>p).ToArray();if(paths.Length<10)throw new Exception("Prefabs ainda nao importados");
  if(!File.Exists(Output+"FaseTerra2-antes-da-troca-das-arvores.unity"))EditorSceneManager.SaveScene(scene,Output+"FaseTerra2-antes-da-troca-das-arvores.unity",true);
  Directory.CreateDirectory(Folder);AssetDatabase.Refresh();var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.name="LowPolyTreePack-Normal-URP";mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Pack+"/Textures/Colorsheet Tree Normal.png"));mat.SetColor("_BaseColor",Color.white);mat.SetFloat("_Smoothness",.05f);AssetDatabase.CreateAsset(mat,Folder+"/LowPolyTreePack-Normal-URP.mat");
  var replacement=new GameObject("Bosque / Low Poly Tree Pack");int count=0;var random=new System.Random(57866);Bounds forestBounds=BoundsOf(trees[0].gameObject);
  foreach(var old in trees)
  {
   var oldBounds=BoundsOf(old.gameObject);var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(paths[count%paths.Length]);var tree=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);tree.name="Arvore Broken Vector "+(++count).ToString("00")+" / "+prefab.name;tree.transform.SetParent(replacement.transform,true);tree.transform.rotation=Quaternion.Euler(0,random.Next(360),0)*prefab.transform.rotation;
   var b=BoundsOf(tree);tree.transform.localScale*=oldBounds.size.y/Mathf.Max(.001f,b.size.y);b=BoundsOf(tree);tree.transform.position+=new Vector3(oldBounds.center.x-b.center.x,oldBounds.min.y-b.min.y,oldBounds.center.z-b.center.z);
   foreach(var r in tree.GetComponentsInChildren<Renderer>()){r.sharedMaterials=Enumerable.Repeat(mat,r.sharedMaterials.Length).ToArray();r.gameObject.isStatic=true;}
   foreach(var collider in tree.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(collider);
   b=BoundsOf(tree);var collision=new GameObject("Tronco / colisao");collision.transform.position=new Vector3(b.center.x,b.min.y+1.4f,b.center.z);collision.transform.SetParent(tree.transform,true);var cc=collision.AddComponent<CapsuleCollider>();cc.height=2.8f;cc.radius=.4f;
   if(Mathf.Abs(b.min.y-oldBounds.min.y)>.01f||Mathf.Abs(b.size.y-oldBounds.size.y)>.05f)throw new Exception("Posicionamento incorreto: "+tree.name);forestBounds.Encapsulate(b);
  }
  original.SetActive(false);original.name="Backup desativado / arvores anteriores";
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  var camera=new GameObject("Temporary trees preview").AddComponent<Camera>();camera.transform.position=forestBounds.center+new Vector3(-105,120,-145);camera.transform.LookAt(forestBounds.center);camera.fieldOfView=50;camera.farClipPlane=2000;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.29f,.48f,.63f);
  var fog=RenderSettings.fog;RenderSettings.fog=false;var rt=new RenderTexture(1500,1000,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1500,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1500,1000),0,0);image.Apply();File.WriteAllBytes(Output+"arvores-substituidas.png",image.EncodeToPNG());RenderTexture.active=null;camera.targetTexture=null;RenderSettings.fog=fog;UnityEngine.Object.DestroyImmediate(camera.gameObject);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(rt);
  File.WriteAllText(Output+"verificacao-arvores.txt","SUCCESS\n"+count+" arvores substituidas pelo pacote Low Poly Tree Pack de Broken Vector.\nPosicao da base e altura verificadas.\nMateriais URP com textura original e colisoes nos troncos.\nArvores anteriores desativadas para recuperacao.\nCena salva.");
 }
}
