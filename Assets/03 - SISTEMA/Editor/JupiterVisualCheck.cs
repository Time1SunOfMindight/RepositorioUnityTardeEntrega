using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class JupiterVisualCheck {
 static double ready;
 static JupiterVisualCheck(){ready=EditorApplication.timeSinceStartup+4;EditorApplication.update+=Poll;}
 static void Poll(){if(!File.Exists("Logs/Jupiter.visual")||EditorApplication.timeSinceStartup<ready||EditorApplication.isCompiling||EditorApplication.isUpdating)return;if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}File.Delete("Logs/Jupiter.visual");try{Run();}catch(System.Exception e){File.WriteAllText("Logs/Jupiter-visual.txt",e.ToString());}}
 static void Run(){
 var scene=SceneManager.GetSceneByPath("Assets/Scenes/FaseJupiter.unity");if(!scene.IsValid()||!scene.isLoaded)scene=EditorSceneManager.OpenScene("Assets/Scenes/FaseJupiter.unity");SceneManager.SetActiveScene(scene);
 var model=scene.GetRootGameObjects().First(g=>g.name=="Cenário de Júpiter");if(File.Exists("Logs/Jupiter.correct")){
 File.Delete("Logs/Jupiter.correct");
 EditorSceneManager.SaveScene(scene,"Logs/FaseJupiter-before-layout-fix.unity",true);
 var terrain=model.GetComponentsInChildren<Transform>(true).First(t=>t.name=="pCube1");
 terrain.localScale=new Vector3(300f,1.5f,320f);
 var bounds=terrain.GetComponent<Renderer>().bounds;
 terrain.position+=new Vector3(-bounds.center.x,-bounds.min.y,-bounds.center.z-15f);
 foreach(var mat in AssetDatabase.FindAssets("t:Material",new[]{"Assets/02 - CENARIOS/Jupiter/Materials"}).Select(id=>AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id)))){
  if(mat.name=="Jupiter_lambert2")mat.SetColor("_BaseColor",new Color(.57f,.36f,.27f));
  if(mat.name=="Jupiter_lambert3"||mat.name=="Jupiter_blinn9"||mat.name=="Jupiter_stone"||mat.name=="Jupiter_wood")mat.SetColor("_BaseColor",new Color(.78f,.76f,.71f));
  mat.SetFloat("_Smoothness",.12f);EditorUtility.SetDirty(mat);
 }
 Physics.SyncTransforms();
 Vector3 Ground(float x,float z){var hits=Physics.RaycastAll(new Vector3(x,150,z),Vector3.down,300).Where(h=>h.collider.transform==terrain&&h.normal.y>.6f).OrderByDescending(h=>h.point.y).ToArray();if(hits.Length==0)throw new System.Exception("Sem terreno seguro em "+x+","+z);return hits[0].point;}
 var player=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<StarterAssets.ThirdPersonController>(true)).Single();var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=Ground(0,-100)+Vector3.up*.12f;player.transform.rotation=Quaternion.identity;cc.enabled=true;
 var portal=scene.GetRootGameObjects().First(g=>g.name=="Portal / Retorno ao Lobby");portal.transform.position=Ground(-10,-100)+Vector3.up*.05f;
 var follow=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<SimpleFollowCamera>(true)).First(c=>c.enabled);follow.transform.position=player.transform.position+new Vector3(0,3,-6);follow.transform.LookAt(player.transform.position+Vector3.up*1.5f);
 foreach(var light in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Light>(true))){if(light.type==LightType.Directional){light.color=Color.white;light.intensity=1.15f;}}
 RenderSettings.ambientSkyColor=new Color(.65f,.68f,.73f);RenderSettings.ambientEquatorColor=new Color(.5f,.5f,.5f);RenderSettings.ambientGroundColor=new Color(.35f,.32f,.3f);
 EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
 File.WriteAllText("Logs/Jupiter-layout.txt","SUCCESS: terreno original expandido para conter as duas fileiras de templos; cores marrom e neve preservadas; entrada e retorno reposicionados no chão.");
}
var rs=model.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
 var go=new GameObject("Inspeção temporária");var camera=go.AddComponent<Camera>();camera.fieldOfView=48;camera.farClipPlane=3000;camera.clearFlags=CameraClearFlags.Skybox;
 camera.transform.position=b.center+new Vector3(.1f,.85f,-1.25f)*Mathf.Max(b.size.x,b.size.z);camera.transform.LookAt(b.center);
 var rt=new RenderTexture(1200,900,24);camera.targetTexture=rt;camera.Render();var old=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(1200,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1200,900),0,0);image.Apply();File.WriteAllBytes("C:/Users/49958944898/Documents/Codex/2026-10-20/ent/work/jupiter-overview.png",image.EncodeToPNG());RenderTexture.active=old;camera.targetTexture=null;Object.DestroyImmediate(go);Object.DestroyImmediate(image);Object.DestroyImmediate(rt);
 File.WriteAllText("Logs/Jupiter-visual.txt",string.Join("\n",rs.Select(r=>r.name+" rotation="+r.transform.eulerAngles+" scale="+r.transform.lossyScale+" mesh="+(r.GetComponent<MeshFilter>()!=null?r.GetComponent<MeshFilter>().sharedMesh.bounds.ToString():"none")+" "+r.bounds+" "+string.Join(",",r.sharedMaterials.Select(m=>m.name+"="+(m.HasProperty("_BaseColor")?m.GetColor("_BaseColor").ToString():"?"))))));
 }
}


