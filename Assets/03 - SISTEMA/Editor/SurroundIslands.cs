using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class SurroundIslands
{
 const string Folder="Assets/02 - CENARIOS/Terra2/SurroundIslands";
 const string Output="C:/Users/49958944898/Documents/Codex/2026-10-09/co/outputs/";
 [InitializeOnLoadMethod] static void Initialize(){EditorApplication.delayCall+=()=>{if(!File.Exists("Logs/SurroundIslands.request"))return;File.Delete("Logs/SurroundIslands.request");try{Run();}catch(Exception e){File.WriteAllText(Output+"verificacao-ilhas.txt",e.ToString());Debug.LogException(e);}};}
 static Bounds BoundsOf(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();if(rs.Length==0)throw new Exception("Modelo sem renderers");var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 static Material Mat(string name,Color color){string p=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,p);}m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.08f);EditorUtility.SetDirty(m);return m;}
 public static void Run()
 {
  var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/FaseTerra2.unity")throw new Exception("A cena ativa deve ser FaseTerra2.");
  if(!File.Exists(Output+"FaseTerra2-antes-das-ilhas.unity"))EditorSceneManager.SaveScene(scene,Output+"FaseTerra2-antes-das-ilhas.unity",true);
  var roots=scene.GetRootGameObjects();var terrainRenderers=roots.Where(g=>g.name.StartsWith("Cenario terra")||g.name.StartsWith("Chao de preenchimento")||g.name.StartsWith("Percurso /")).SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>()).ToArray();
  if(terrainRenderers.Length==0)throw new Exception("Mapa principal nao localizado");var map=terrainRenderers[0].bounds;foreach(var r in terrainRenderers)map.Encapsulate(r.bounds);
  var ocean=roots.First(g=>g.name.StartsWith("Oceano /"));float water=BoundsOf(ocean).center.y;
  foreach(var old in roots.Where(g=>g.name=="Ilhas ao redor do mundo / Mountain"))UnityEngine.Object.DestroyImmediate(old);
  var model=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/Mountain.obj");if(model==null)throw new Exception("Mountain.obj nao importado");
  var grass=Mat("Mountain-Grass",new Color(.0275f,.9529f,.0275f));var soil=Mat("Mountain-Rock",new Color(.4431f,.1255f,.1059f));var snow=Mat("Mountain-Snow",new Color(.8431f,.8431f,.8431f));
  var root=new GameObject("Ilhas ao redor do mundo / Mountain");var random=new System.Random(7301);Bounds overview=map;int count=12;
  for(int i=0;i<count;i++)
  {
   var island=(GameObject)PrefabUtility.InstantiatePrefab(model);island.name="Ilha "+(i+1).ToString("00")+" / Mountain";island.transform.SetParent(root.transform,false);
   foreach(var r in island.GetComponentsInChildren<Renderer>()){r.sharedMaterials=r.sharedMaterials.Select(m=>m!=null&&m.name.Contains("08")?grass:m!=null&&m.name.Contains("02")?snow:soil).ToArray();}
   float width=40+(float)random.NextDouble()*28;var b=BoundsOf(island);float scale=width/Mathf.Max(b.size.x,b.size.z);island.transform.localScale=new Vector3(scale,scale*(.70f+(float)random.NextDouble()*.40f),scale);island.transform.rotation=Quaternion.Euler(0,random.Next(360),0);b=BoundsOf(island);
   float a=(i*30+8+(float)random.NextDouble()*8)*Mathf.Deg2Rad;var direction=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));float half=Mathf.Max(b.extents.x,b.extents.z);float t=Mathf.Min((map.extents.x+half+45)/Mathf.Max(.001f,Mathf.Abs(direction.x)),(map.extents.z+half+45)/Mathf.Max(.001f,Mathf.Abs(direction.z)));
   var desired=map.center+direction*t;island.transform.position+=new Vector3(desired.x-b.center.x,water-2.4f-b.min.y,desired.z-b.center.z);
   foreach(var filter in island.GetComponentsInChildren<MeshFilter>()){var c=filter.gameObject.AddComponent<MeshCollider>();c.sharedMesh=filter.sharedMesh;filter.gameObject.isStatic=true;}
   b=BoundsOf(island);if(b.max.y<=water)throw new Exception("Ilha submersa");if(b.min.x<map.max.x&&b.max.x>map.min.x&&b.min.z<map.max.z&&b.max.z>map.min.z)throw new Exception("Ilha invade mapa principal");overview.Encapsulate(b);
  }
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  if(Camera.main!=null&&Camera.main.farClipPlane<1500){Camera.main.farClipPlane=1500;EditorUtility.SetDirty(Camera.main);EditorSceneManager.SaveScene(scene);}
  float span=Mathf.Max(overview.size.x,overview.size.z);var camera=new GameObject("Temporary island preview").AddComponent<Camera>();camera.transform.position=overview.center+new Vector3(-span*.15f,span*1.0f,-span*.85f);camera.transform.LookAt(overview.center);camera.farClipPlane=3000;camera.fieldOfView=52;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.29f,.48f,.63f);
  bool fog=RenderSettings.fog;RenderSettings.fog=false;var rt=new RenderTexture(1500,1000,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1500,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1500,1000),0,0);image.Apply();File.WriteAllBytes(Output+"mundo-com-ilhas.png",image.EncodeToPNG());RenderTexture.active=null;camera.targetTexture=null;RenderSettings.fog=fog;UnityEngine.Object.DestroyImmediate(camera.gameObject);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(rt);
  if(SceneView.lastActiveSceneView!=null){SceneView.lastActiveSceneView.LookAt(overview.center,Quaternion.Euler(55,10,0),span*.65f);SceneView.lastActiveSceneView.Repaint();}
  File.WriteAllText(Output+"verificacao-ilhas.txt","SUCCESS\n12 ilhas com o modelo Mountain original, escala e rotacao variadas.\nColisoes presentes; ilhas acima da agua e fora dos limites do mapa principal.\nMateriais adaptados para URP, com cores originais.\nCena salva.\nMapa: "+map+"\nOceano: "+water);
 }
}
