using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using StarterAssets;
public static class SolMixamoVerify{
 [MenuItem("Tools/Sol/Conferir Mixamo em Jupiter")]
 public static void Verify(){
  if(EditorApplication.isPlaying)throw new Exception("Pare o Play antes de conferir.");
  var scene=SceneManager.GetActiveScene();if(scene.name!="FaseJupiter")throw new Exception("Abra FaseJupiter.");
  var player=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ThirdPersonController>(true)).Single(p=>p.enabled&&p.CompareTag("Player"));var visual=player.transform.Find("Sol_Modelagem");var animator=player.GetComponent<Animator>();
  var follow=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<SimpleFollowCamera>(true)).First(c=>c.enabled);
  typeof(SimpleFollowCamera).GetField("targetRenderers",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(follow,player.GetComponentsInChildren<Renderer>(true));
  var visibility=typeof(SimpleFollowCamera).GetMethod("SetBodyVisible",BindingFlags.Instance|BindingFlags.NonPublic);visibility.Invoke(follow,new object[]{true});
  int oldVisible=player.GetComponentsInChildren<Renderer>(true).Count(r=>r.enabled&&!r.transform.IsChildOf(visual));if(oldVisible!=0)throw new Exception("Corpo antigo visível.");
  var skins=visual.GetComponentsInChildren<SkinnedMeshRenderer>();if(skins.Length==0)throw new Exception("Nenhuma malha Mixamo.");
  var baseline=skins.Select(s=>{var m=new Mesh();s.BakeMesh(m);return m;}).ToArray();
  var clip=AssetDatabase.LoadAllAssetsAtPath("Assets/04 - PACOTES/StarterAssets/ThirdPersonController/Character/Animations/Locomotion--Walk_N.anim.fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));
  var objects=player.GetComponentsInChildren<Transform>(true);var layers=objects.Select(t=>t.gameObject.layer).ToArray();GameObject go=null;RenderTexture rt=null;Texture2D image=null;float delta=0;int vertices=0;
  AnimationMode.StartAnimationMode();
  try{
   AnimationMode.BeginSampling();AnimationMode.SampleAnimationClip(player.gameObject,clip,.35f);AnimationMode.EndSampling();
   for(int k=0;k<skins.Length;k++){var m=new Mesh();skins[k].BakeMesh(m);var a=baseline[k].vertices;var b=m.vertices;vertices+=b.Length;for(int i=0;i<b.Length;i++){if(float.IsNaN(b[i].x)||float.IsInfinity(b[i].y))throw new Exception("Vértice inválido");delta=Mathf.Max(delta,Vector3.Distance(a[i],b[i]));}UnityEngine.Object.DestroyImmediate(m);}
   if(delta<.01f)throw new Exception("A caminhada não moveu a modelagem.");
   var bb=new Bounds();bool first=true;foreach(var skin in skins){var mesh=new Mesh();skin.BakeMesh(mesh);foreach(var v in mesh.vertices){var w=skin.transform.TransformPoint(v);if(first){bb=new Bounds(w,Vector3.zero);first=false;}else bb.Encapsulate(w);}UnityEngine.Object.DestroyImmediate(mesh);} File.WriteAllText("Logs/Sol-Mixamo-bounds.txt","Player="+player.transform.position+" visual="+visual.localPosition+" scale="+visual.localScale+" bounds="+bb);foreach(var t in objects)t.gameObject.layer=31;go=new GameObject("Inspeção Mixamo");var cam=go.AddComponent<Camera>();cam.cullingMask=1<<31;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.14f,.17f,.22f);cam.fieldOfView=34;cam.farClipPlane=10000;cam.transform.position=bb.center+Vector3.forward*Mathf.Max(3.7f,bb.size.y*2.1f);cam.transform.LookAt(bb.center);
   rt=new RenderTexture(700,900,24);cam.targetTexture=rt;cam.Render();var previous=RenderTexture.active;RenderTexture.active=rt;image=new Texture2D(700,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,700,900),0,0);image.Apply();File.WriteAllBytes("C:/Users/49958944898/Documents/Codex/2026-10-20/ent/outputs/sol-mixamo-unity.png",image.EncodeToPNG());RenderTexture.active=previous;cam.targetTexture=null;
   File.WriteAllText("Logs/Sol-Mixamo-verify.txt","SUCCESS\nAvatar humano: "+animator.isHuman+"\nPé mapeado: "+animator.GetBoneTransform(HumanBodyBones.LeftFoot).name+"\nRenderers antigos visíveis: "+oldVisible+"\nMalhas Mixamo: "+skins.Length+"\nVértices válidos: "+vertices+"\nDeslocamento na caminhada: "+delta.ToString("F3")+"m\n");
  }finally{AnimationMode.StopAnimationMode();for(int i=0;i<objects.Length;i++)objects[i].gameObject.layer=layers[i];foreach(var m in baseline)UnityEngine.Object.DestroyImmediate(m);if(go!=null)UnityEngine.Object.DestroyImmediate(go);if(rt!=null)UnityEngine.Object.DestroyImmediate(rt);if(image!=null)UnityEngine.Object.DestroyImmediate(image);}
 }
}

