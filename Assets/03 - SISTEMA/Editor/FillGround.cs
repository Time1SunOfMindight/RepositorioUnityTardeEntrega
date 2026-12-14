using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class FillGround
{
 [InitializeOnLoadMethod] static void Initialize(){EditorApplication.delayCall+=()=>{if(File.Exists("Logs/FillGround.request")){File.Delete("Logs/FillGround.request");try{Run();}catch(Exception e){File.WriteAllText("C:/Users/49958944898/Documents/Codex/2026-10-09/co/outputs/verificacao-chao.txt",e.ToString());Debug.LogException(e);}}};}
 public static void Run()
 {
  string output="C:/Users/49958944898/Documents/Codex/2026-10-09/co/outputs/";
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/FaseTerra2.unity");
  if(!File.Exists(output+"FaseTerra2-antes-do-chao.unity"))EditorSceneManager.SaveScene(scene,output+"FaseTerra2-antes-do-chao.unity",true);
  const string folder="Assets/02 - CENARIOS/Terra2/GroundFill";
  Directory.CreateDirectory(folder);AssetDatabase.Refresh();
  foreach(var g in scene.GetRootGameObjects().Where(g=>g.name=="Chao de preenchimento / base das plataformas"))UnityEngine.Object.DestroyImmediate(g);
  var grass=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Chao-verde.mat")??new Material(Shader.Find("Universal Render Pipeline/Lit"));grass.name="Chao verde";grass.SetColor("_BaseColor",new Color(.27f,.34f,.18f));grass.SetFloat("_Smoothness",.08f);
  var rock=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Terra-lateral.mat")??new Material(grass);rock.name="Terra lateral";rock.SetColor("_BaseColor",new Color(.22f,.25f,.20f));
  if(!AssetDatabase.Contains(grass))AssetDatabase.CreateAsset(grass,folder+"/Chao-verde.mat");if(!AssetDatabase.Contains(rock))AssetDatabase.CreateAsset(rock,folder+"/Terra-lateral.mat");
  var v=new List<Vector3>();var top=new List<int>();var sides=new List<int>();
  Vector3[] edge={new Vector3(-77,2f,25),new Vector3(-70,2f,60),new Vector3(-48,2f,78),new Vector3(-15,2f,77),new Vector3(20,2f,57),new Vector3(55,2f,34),new Vector3(67,2f,2),new Vector3(58,2f,-31),new Vector3(37,2f,-51),new Vector3(5,2f,-48),new Vector3(-20,2f,-25),new Vector3(-55,2f,-4)};
  var center=new Vector3(-5,2f,17);
  for(int i=0;i<edge.Length;i++){var a=edge[i];var b=edge[(i+1)%edge.Length];int n=v.Count;v.AddRange(new[]{center,a,b});if(Vector3.Cross(a-center,b-center).y>0)top.AddRange(new[]{n,n+1,n+2});else top.AddRange(new[]{n,n+2,n+1});n=v.Count;v.AddRange(new[]{a,new Vector3(a.x,-9,a.z),b,new Vector3(b.x,-9,b.z)});sides.AddRange(new[]{n,n+1,n+2,n+2,n+1,n+3});}
  var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(folder+"/Base-continua.asset")??new Mesh();mesh.Clear();mesh.name="Base continua sob plataformas";mesh.SetVertices(v);mesh.subMeshCount=2;mesh.SetTriangles(top,0);mesh.SetTriangles(sides,1);mesh.RecalculateNormals();mesh.RecalculateBounds();if(!AssetDatabase.Contains(mesh))AssetDatabase.CreateAsset(mesh,folder+"/Base-continua.asset");EditorUtility.SetDirty(mesh);
  var ground=new GameObject("Chao de preenchimento / base das plataformas",typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));ground.GetComponent<MeshFilter>().sharedMesh=mesh;ground.GetComponent<MeshRenderer>().sharedMaterials=new[]{grass,rock};ground.GetComponent<MeshCollider>().sharedMesh=mesh;ground.isStatic=true;
  Physics.SyncTransforms();int checkedPoints=0;foreach(var p in new[]{new Vector3(-29,3,34),new Vector3(-7,3,28),new Vector3(28,3,12),new Vector3(24,3,-28),new Vector3(-29,3,59),new Vector3(-35,3,10),new Vector3(5,3,-5)}){if(!ground.GetComponent<MeshCollider>().Raycast(new Ray(p,Vector3.down),out var hit,20))throw new Exception("Falta chao: "+p);checkedPoints++;}
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  var camera=new GameObject("Temporary ground preview").AddComponent<Camera>();camera.transform.position=new Vector3(-115,128,-142);camera.transform.LookAt(new Vector3(-5,3,18));camera.farClipPlane=1000;camera.fieldOfView=48;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.29f,.48f,.63f);
  bool fog=RenderSettings.fog;RenderSettings.fog=false;var rt=new RenderTexture(1500,1000,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1500,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1500,1000),0,0);image.Apply();File.WriteAllBytes(output+"chao-preenchido.png",image.EncodeToPNG());RenderTexture.active=null;camera.targetTexture=null;RenderSettings.fog=fog;UnityEngine.Object.DestroyImmediate(camera.gameObject);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(rt);
  File.WriteAllText(output+"verificacao-chao.txt","SUCCESS: cena salva; base com MeshCollider; "+checkedPoints+" pontos de suporte verificados.");
 }
}



