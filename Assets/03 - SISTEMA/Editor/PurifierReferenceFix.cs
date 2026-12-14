using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
[InitializeOnLoad]
public static class PurifierReferenceFix {
 static double ready;
 static PurifierReferenceFix(){ready=EditorApplication.timeSinceStartup+2;EditorApplication.update+=Poll;EditorApplication.playModeStateChanged+=OnPreviewPlay;if(EditorApplication.isPlaying&&SessionState.GetBool("Purifier.ColorPreview",false))EditorApplication.update+=Preview;}
 static void Poll(){if(!File.Exists("Logs/PurifierColorFix.request")){EditorApplication.update-=Poll;return;}if(EditorApplication.timeSinceStartup<ready||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;EditorApplication.update-=Poll;File.Delete("Logs/PurifierColorFix.request");try{Fix();}catch(Exception e){File.WriteAllText("Logs/PurifierColorFix.txt",e.ToString());Debug.LogException(e);}}
 static Material Mat(string name,Color color,float glow=0,bool transparent=false){
  string path="Assets/02 - CENARIOS/Terra2/Purifier/ReferenceColors/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.SetColor("_BaseColor",color);m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",transparent?.3f:.16f);m.SetFloat("_Cull",transparent?0:2);
  if(name.StartsWith("Tela-")||name.StartsWith("Indicador-")){m.shader=Shader.Find("Universal Render Pipeline/Unlit");m.SetColor("_BaseColor",color);}else if(glow>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(color.r,color.g,color.b,1)*glow);}
  if(transparent){m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);m.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);m.SetFloat("_ZWrite",0);m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.DisableKeyword("_ALPHATEST_ON");m.SetOverrideTag("RenderType","Transparent");m.renderQueue=3000;m.SetShaderPassEnabled("ShadowCaster",false);}EditorUtility.SetDirty(m);return m;
 }
 static void Fix(){
  var p=UnityEngine.Object.FindAnyObjectByType<Terra2Purifier>();var scene=p.gameObject.scene;
  EditorSceneManager.SaveScene(scene,"Logs/FaseTerra2-before-purifier-colors-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity",true);
  Directory.CreateDirectory("Assets/02 - CENARIOS/Terra2/Purifier/ReferenceColors");AssetDatabase.Refresh();
  var grey=Mat("Estrutura-cinza",new Color(.62f,.64f,.65f,1),.10f);var light=Mat("Cinza-claro",new Color(.76f,.78f,.78f,1),.1f);var dark=Mat("Painel-e-alavanca",new Color(.055f,.075f,.085f,1));var blue=Mat("Base-azul-acinzentada",new Color(.31f,.45f,.53f,1),.08f);var chamber=Mat("Camara-azul-translucida",new Color(.26f,.67f,.85f,.57f),.26f,true);var cyan=Mat("Tela-ciano",new Color(.01f,.83f,.81f,1),.65f);var green=Mat("Indicador-verde",new Color(.1f,.95f,.16f,1),.8f);var red=Mat("Indicador-vermelho",new Color(.96f,.04f,.025f,1),.8f);
  int count=0;foreach(var r in p.GetComponentsInChildren<MeshRenderer>(true)){
   if(r.GetComponent<TMPro.TMP_Text>()!=null)continue;
   Material[] assigned=null;
   switch(r.name){
    case "pCylinder1":assigned=new[]{blue};break;
    case "pCylinder2":case "pCylinder4":assigned=new[]{grey};break;
    case "pCylinder3":assigned=new[]{chamber};r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;break;
    case "polySurface1":assigned=new[]{dark};break;
    case "polySurface2":assigned=new[]{cyan};break;
    case "pCube2":assigned=new[]{green};break;
    case "pCube3":assigned=new[]{red};break;
    case "polySurface3":assigned=new[]{light};break;
    case "polySurface4":assigned=new[]{dark};break;
    case "polySurface5":assigned=new[]{light,dark};break;
    case "Lever_Top":assigned=new[]{light,dark,grey};break;
    case "pCube4":assigned=new[]{blue};break;
    default:if(r.name.StartsWith("Rock")||r.name.StartsWith("rocks"))assigned=new[]{blue};break;
   }
   if(assigned!=null){if(assigned.Length!=r.sharedMaterials.Length)throw new Exception("Número de materiais incompatível: "+r.name);r.sharedMaterials=assigned;EditorUtility.SetDirty(r);count++;}
  }
  var glass=p.GetComponentsInChildren<MeshRenderer>().First(r=>r.name=="pCylinder3");if(glass.sharedMaterial!=chamber)throw new Exception("Câmara azul não aplicada.");
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText("Logs/PurifierColorFix.txt","SUCCESS\n"+count+" peças com materiais coloridos conforme a referência.\nCâmara azul translúcida; base azul acinzentada; estrutura cinza; tela ciano; LEDs verde e vermelho.\n");
  Selection.activeGameObject=p.gameObject;if(SceneView.lastActiveSceneView!=null)SceneView.lastActiveSceneView.Frame(new Bounds(p.transform.position+Vector3.up*1.7f,new Vector3(5,4,5)),false);
  SessionState.SetBool("Purifier.ColorPreview",true);EditorApplication.playModeStateChanged+=OnPreviewPlay;EditorApplication.isPlaying=true;
 }
 static void OnPreviewPlay(PlayModeStateChange s){if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Purifier.ColorPreview",false)){ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Preview;}}
 static void Preview(){if(EditorApplication.timeSinceStartup<ready||!EditorApplication.isPlaying)return;EditorApplication.update-=Preview;try{
  var p=UnityEngine.Object.FindAnyObjectByType<Terra2Purifier>();var cam=new GameObject("Temporary purifier preview").AddComponent<Camera>();cam.transform.position=p.transform.position+new Vector3(0,2.8f,8);cam.transform.LookAt(p.transform.position+new Vector3(0,1.65f,.1f));cam.fieldOfView=34;cam.farClipPlane=500;
  var rt=new RenderTexture(1200,1000,24);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var img=new Texture2D(1200,1000,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,1200,1000),0,0);img.Apply();File.WriteAllBytes("C:/Users/49958944898/Documents/Codex/2026-10-07/preciso-que-voc-aumente-um-pouco/outputs/purificador-colorido.png",img.EncodeToPNG());RenderTexture.active=null;cam.targetTexture=null;UnityEngine.Object.Destroy(cam.gameObject);UnityEngine.Object.Destroy(img);UnityEngine.Object.Destroy(rt);File.AppendAllText("Logs/PurifierColorFix.txt","Materiais verificados e imagem capturada em Play.\n");
 }catch(Exception e){File.AppendAllText("Logs/PurifierColorFix.txt",e.ToString());}SessionState.SetBool("Purifier.ColorPreview",false);EditorApplication.isPlaying=false;}
 static void Audit(){var p=UnityEngine.Object.FindAnyObjectByType<Terra2Purifier>();string report="ROOT "+p.transform.position+"\n";
 foreach(var f in p.GetComponentsInChildren<MeshFilter>(true)){var r=f.GetComponent<Renderer>();report+=f.name+" mesh="+f.sharedMesh.name+" bounds="+r.bounds+" materials="+string.Join(",",r.sharedMaterials.Select(m=>m.name))+"\n";var mesh=f.sharedMesh;for(int s=0;s<mesh.subMeshCount;s++){var ids=mesh.GetTriangles(s);var v=mesh.vertices;var b=new Bounds(f.transform.TransformPoint(v[ids[0]]),Vector3.zero);foreach(int i in ids)b.Encapsulate(f.transform.TransformPoint(v[i]));report+=" sub="+s+" "+b+"\n";}}
 File.WriteAllText("Logs/PurifierAudit.txt",report);
 var original=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/02 - CENARIOS/Terra2/Purifier/purificador.fbx");report="ORIGINAL\n";foreach(var r in original.GetComponentsInChildren<Renderer>()){report+=r.name+" "+string.Join(",",r.sharedMaterials.Select(m=>m==null?"null":m.name+" color="+(m.HasProperty("_Color")?m.GetColor("_Color").ToString():"none")))+"\n";}File.AppendAllText("Logs/PurifierAudit.txt",report);
 }
}
