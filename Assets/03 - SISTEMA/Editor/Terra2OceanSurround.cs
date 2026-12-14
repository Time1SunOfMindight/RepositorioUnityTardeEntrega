using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class Terra2OceanSurround
{
 const string Request="Logs/Terra2OceanSurround.request";
 const string Report="Logs/Terra2OceanSurround-report.txt";
 static double ready;
 static Terra2OceanSurround(){ready=EditorApplication.timeSinceStartup+2;EditorApplication.update+=Poll;}
 static void Poll(){if(!File.Exists(Request)){EditorApplication.update-=Poll;return;}if(EditorApplication.timeSinceStartup<ready||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;EditorApplication.update-=Poll;File.Delete(Request);try{Build();}catch(Exception e){File.WriteAllText(Report,e.ToString());Debug.LogException(e);}}
 static void Build(){
  var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/FaseTerra2.unity")throw new Exception("Abra FaseTerra2.");
  EditorSceneManager.SaveScene(scene,"Logs/FaseTerra2-before-ocean-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity",true);
  string folder="Assets/02 - CENARIOS/Terra2/Ocean";Directory.CreateDirectory(folder);AssetDatabase.Refresh();
  var mat=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Agua-azul-sem-textura.mat");if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));AssetDatabase.CreateAsset(mat,folder+"/Agua-azul-sem-textura.mat");}
  mat.SetColor("_BaseColor",new Color(.29f,.48f,.63f,1));mat.SetTexture("_BaseMap",null);mat.SetFloat("_Cull",0);EditorUtility.SetDirty(mat);
  var roots=scene.GetRootGameObjects();var waters=roots.SelectMany(g=>g.GetComponentsInChildren<Terra2Water>(true)).ToArray();if(waters.Length==0)throw new Exception("Rio não localizado.");
  float level=waters.Min(w=>w.GetComponent<Renderer>().bounds.min.y);
  foreach(var water in waters){water.GetComponent<Renderer>().sharedMaterial=mat;EditorUtility.SetDirty(water.GetComponent<Renderer>());}
  foreach(var terrain in roots.SelectMany(g=>g.GetComponentsInChildren<Terrain>(true))){if(terrain.materialTemplate!=null&&terrain.materialTemplate.name.IndexOf("Water",StringComparison.OrdinalIgnoreCase)>=0){terrain.drawHeightmap=false;terrain.drawTreesAndFoliage=false;var c=terrain.GetComponent<TerrainCollider>();if(c!=null){c.enabled=false;EditorUtility.SetDirty(c);}EditorUtility.SetDirty(terrain);}}
  var scenery=roots.First(g=>g.name.StartsWith("Cenario terra"));var renderers=scenery.GetComponentsInChildren<MeshRenderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
  foreach(var old in roots.Where(g=>g.name=="Oceano / água azul sem textura"))UnityEngine.Object.DestroyImmediate(old);
  // A single broad plane continues beneath the terrain and beyond all four edges.
  // It lies below the river surface to avoid coplanar flicker.
  var ocean=new GameObject("Oceano / água azul sem textura",typeof(MeshFilter),typeof(MeshRenderer));
  float half=2500;var mesh=new Mesh();mesh.name="Oceano plano";mesh.vertices=new[]{new Vector3(-half,0,-half),new Vector3(-half,0,half),new Vector3(half,0,half),new Vector3(half,0,-half)};mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateNormals();mesh.RecalculateBounds();string path=AssetDatabase.GenerateUniqueAssetPath(folder+"/Oceano-plano.asset");AssetDatabase.CreateAsset(mesh,path);
  ocean.transform.position=new Vector3(bounds.center.x,level-.06f,bounds.center.z);ocean.GetComponent<MeshFilter>().sharedMesh=mesh;ocean.GetComponent<MeshRenderer>().sharedMaterial=mat;ocean.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;ocean.GetComponent<MeshRenderer>().receiveShadows=false;ocean.isStatic=true;
  if(ocean.GetComponent<Collider>()!=null)throw new Exception("Oceano não deve criar piso sólido.");
  if(!scene.GetRootGameObjects().Any(g=>g.name=="Bordas invisíveis / cenário ampliado"))throw new Exception("Barreiras não localizadas.");
  if(Camera.main!=null&&Camera.main.farClipPlane<1500){Camera.main.farClipPlane=1500;EditorUtility.SetDirty(Camera.main);}
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  File.WriteAllText(Report,"SUCCESS\nOceano azul liso de 5.000 x 5.000 metros em volta de todo o mapa.\nRio com a mesma cor sem textura, sem faixas e sem ondas.\nBarreiras invisíveis preservadas.\nAltura do oceano: "+ocean.transform.position.y+"\n");
  var cam=new GameObject("Temporary ocean preview").AddComponent<Camera>();cam.transform.position=bounds.center+new Vector3(-bounds.size.x*.65f,bounds.size.x*.72f,-bounds.size.z*.85f);cam.transform.LookAt(bounds.center);cam.farClipPlane=3000;cam.fieldOfView=50;
  bool fog=RenderSettings.fog;RenderSettings.fog=false;var rt=new RenderTexture(1500,1000,24);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var img=new Texture2D(1500,1000,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,1500,1000),0,0);img.Apply();File.WriteAllBytes("C:/Users/49958944898/Documents/Codex/2026-10-07/preciso-que-voc-aumente-um-pouco/outputs/mundo-com-oceano.png",img.EncodeToPNG());RenderTexture.active=null;RenderSettings.fog=fog;cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(cam.gameObject);UnityEngine.Object.DestroyImmediate(img);UnityEngine.Object.DestroyImmediate(rt);
 }
}
