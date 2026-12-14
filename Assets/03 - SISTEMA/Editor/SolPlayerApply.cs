using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using StarterAssets;
[InitializeOnLoad]
public static class SolPlayerApply {
 const string Folder="Assets/02 - CENARIOS/Player/Sol";static double ready;
 static SolPlayerApply(){ready=EditorApplication.timeSinceStartup+4;EditorApplication.update+=Poll;}
 static void Poll(){if(!File.Exists("Logs/Sol.apply")||EditorApplication.timeSinceStartup<ready||EditorApplication.isCompiling||EditorApplication.isUpdating)return;if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}File.Delete("Logs/Sol.apply");try{Build();}catch(Exception e){File.WriteAllText("Logs/Sol-apply.txt",e.ToString());Debug.LogException(e);}}
 static void Build(){
  var source=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/Sol.fbx");if(source==null)throw new Exception("FBX ausente");
  var setup=EditorSceneManager.GetSceneManagerSetup();
  foreach(var s in setup)if(s.isLoaded){var scene=SceneManager.GetSceneByPath(s.path);if(scene.isDirty)EditorSceneManager.SaveScene(scene);}
  Directory.CreateDirectory(Folder+"/Materials");Directory.CreateDirectory(Folder+"/Meshes");AssetDatabase.Refresh();
  int total=0;var report="";
  foreach(var entry in EditorBuildSettings.scenes.Where(s=>s.enabled&&File.Exists(s.path)&&s.path.EndsWith(".unity")&&!s.path.EndsWith("Loading.unity")&&!s.path.EndsWith("menu.unity"))){
   var scene=EditorSceneManager.OpenScene(entry.path,OpenSceneMode.Single);
   var players=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ThirdPersonController>(true)).Where(p=>p.enabled&&p.CompareTag("Player")).ToArray();
   foreach(var player in players){Apply(player,source);total++;}
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);report+=scene.name+": "+players.Length+" jogador(es)\n";
   if(scene.name=="FaseJupiter"&&players.Length>0)Preview(players[0]);
  }
  AssetDatabase.SaveAssets();EditorSceneManager.RestoreSceneManagerSetup(setup);
  File.WriteAllText("Logs/Sol-apply.txt","SUCCESS\n"+total+" jogadores atualizados\n"+report+"Modelagem vinculada ao esqueleto existente por pesos automáticos. Controles, avatar e animações preservados.\n");
 }
 static void Apply(ThirdPersonController player,GameObject source){
  var animator=player.GetComponent<Animator>();if(animator==null||!animator.isHuman)throw new Exception("Jogador sem avatar humano: "+player.name);
  foreach(var previous in player.transform.Cast<Transform>().Where(t=>t.name=="Sol / Modelagem"||t.name=="Sol_Modelagem").ToArray())UnityEngine.Object.DestroyImmediate(previous.gameObject);
  string backup="Logs/"+player.gameObject.scene.name+"-before-Sol.unity";if(!File.Exists(backup))EditorSceneManager.SaveScene(player.gameObject.scene,backup,true);
  var existing=player.GetComponentsInChildren<Renderer>(true);var temp=UnityEngine.Object.Instantiate(source);temp.transform.position=Vector3.zero;temp.transform.rotation=Quaternion.identity;temp.transform.localScale=Vector3.one;
  var renderers=temp.GetComponentsInChildren<MeshRenderer>(true).Where(r=>!(r.bounds.center.y<.5f&&r.bounds.center.x>1.2f)).ToArray();var bounds=renderers.First(r=>r.name=="Cube").bounds;
  var cc=player.GetComponent<CharacterController>();float height=cc!=null?cc.height:1.8f;float scale=height/bounds.size.y;
  var boneIds=new[]{HumanBodyBones.Hips,HumanBodyBones.Spine,HumanBodyBones.Chest,HumanBodyBones.Neck,HumanBodyBones.Head,HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot};
  var bones=boneIds.Select(b=>animator.GetBoneTransform(b)).Where(t=>t!=null).ToArray();
  var bind=bones.Select(b=>b.worldToLocalMatrix*player.transform.localToWorldMatrix).ToArray();
  var vv=new List<Vector3>();var nn=new List<Vector3>();var uv=new List<Vector2>();var weights=new List<BoneWeight>();var mats=new List<Material>();var tris=new List<List<int>>();
  var materialMap=new Dictionary<Material,Material>();
  foreach(var r in renderers){var filter=r.GetComponent<MeshFilter>();if(filter==null||filter.sharedMesh==null)continue;var mesh=filter.sharedMesh;var vertices=mesh.vertices;var normals=mesh.normals;var uvs=mesh.uv;int offset=vv.Count;
   for(int i=0;i<vertices.Length;i++){
    var world=filter.transform.TransformPoint(vertices[i]);var p=(world-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z))*scale;vv.Add(p);nn.Add(normals.Length==vertices.Length?filter.transform.TransformDirection(normals[i]).normalized:Vector3.up);uv.Add(uvs.Length==vertices.Length?uvs[i]:Vector2.zero);
    var ranked=bones.Select((b,index)=>new{index,d=Distance(p,b,player.transform)}).OrderBy(x=>x.d).Take(2).ToArray();
    bool head=r.name.Contains("polySurface")&&p.y>height*.78f||r.name.Contains("CABELO");int headIndex=Array.IndexOf(bones,animator.GetBoneTransform(HumanBodyBones.Head));
    if(head&&headIndex>=0)weights.Add(new BoneWeight{boneIndex0=headIndex,weight0=1});else{float a=1/Mathf.Pow(ranked[0].d+.015f,4),b=1/Mathf.Pow(ranked[1].d+.015f,4);weights.Add(new BoneWeight{boneIndex0=ranked[0].index,boneIndex1=ranked[1].index,weight0=a/(a+b),weight1=b/(a+b)});}
   }
   for(int s=0;s<mesh.subMeshCount;s++){
    var old=r.sharedMaterials[Mathf.Min(s,r.sharedMaterials.Length-1)];if(!materialMap.TryGetValue(old,out var mat)){string path=Folder+"/Materials/"+old.name.Replace(":","_")+".mat";mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(mat==null){mat=new Material(old);mat.name="Sol / "+old.name;if(!mat.shader.name.StartsWith("Universal Render Pipeline"))mat.shader=Shader.Find("Universal Render Pipeline/Lit");AssetDatabase.CreateAsset(mat,path);}materialMap.Add(old,mat);}
    int slot=mats.IndexOf(mat);if(slot<0){slot=mats.Count;mats.Add(mat);tris.Add(new List<int>());}tris[slot].AddRange(mesh.GetTriangles(s).Select(i=>i+offset));
   }
  }
  var output=new Mesh{name="Sol / Corpo animado",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};output.SetVertices(vv);output.SetNormals(nn);output.SetUVs(0,uv);output.boneWeights=weights.ToArray();output.bindposes=bind;output.subMeshCount=tris.Count;for(int i=0;i<tris.Count;i++)output.SetTriangles(tris[i],i);output.RecalculateBounds();output.RecalculateTangents();
  AssetDatabase.CreateAsset(output,AssetDatabase.GenerateUniqueAssetPath(Folder+"/Meshes/Sol-"+player.gameObject.scene.name+".asset"));
  var visual=new GameObject("Sol_Modelagem");visual.transform.SetParent(player.transform,false);var skin=visual.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=output;skin.bones=bones;skin.rootBone=animator.GetBoneTransform(HumanBodyBones.Hips);skin.sharedMaterials=mats.ToArray();skin.updateWhenOffscreen=true;skin.localBounds=new Bounds(Vector3.up*height*.5f,new Vector3(height*2,height*2,height*2));
  foreach(var r in existing)r.enabled=false;
  UnityEngine.Object.DestroyImmediate(temp);
 }
 static float Distance(Vector3 p,Transform bone,Transform root){
  Vector3 a=root.InverseTransformPoint(bone.position);var child=bone.Cast<Transform>().FirstOrDefault(t=>!t.name.Contains("Twist"));if(child==null)return Vector3.Distance(p,a);
  Vector3 b=root.InverseTransformPoint(child.position),ab=b-a;float t=Mathf.Clamp01(Vector3.Dot(p-a,ab)/Mathf.Max(.00001f,ab.sqrMagnitude));return Vector3.Distance(p,a+t*ab);
 }
 static void Preview(ThirdPersonController player){
  var skin=player.transform.Find("Sol_Modelagem").GetComponent<SkinnedMeshRenderer>();
  var initial=new Mesh();skin.BakeMesh(initial);var clip=AssetDatabase.LoadAllAssetsAtPath("Assets/04 - PACOTES/StarterAssets/ThirdPersonController/Character/Animations/Locomotion--Walk_N.anim.fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));
  AnimationMode.StartAnimationMode();AnimationMode.BeginSampling();AnimationMode.SampleAnimationClip(player.gameObject,clip,.35f);AnimationMode.EndSampling();var sampled=new Mesh();skin.BakeMesh(sampled);var av=initial.vertices;var bv=sampled.vertices;float delta=0;for(int i=0;i<bv.Length;i++){if(float.IsNaN(bv[i].x)||float.IsInfinity(bv[i].y))throw new Exception("Deformação inválida");delta=Mathf.Max(delta,Vector3.Distance(av[i],bv[i]));}File.WriteAllText("Logs/Sol-animation.txt","Amostra de caminhada: deslocamento máximo "+delta.ToString("F3")+"m; "+bv.Length+" vértices válidos.");UnityEngine.Object.DestroyImmediate(initial);UnityEngine.Object.DestroyImmediate(sampled);
  var objects=player.GetComponentsInChildren<Transform>(true);var layers=objects.Select(t=>t.gameObject.layer).ToArray();foreach(var t in objects)t.gameObject.layer=31;
  var go=new GameObject("Sol / câmera de inspeção");var cam=go.AddComponent<Camera>();cam.cullingMask=1<<31;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.16f,.18f,.22f);cam.fieldOfView=34;cam.transform.position=player.transform.position+new Vector3(0,1.05f,3.7f);cam.transform.LookAt(player.transform.position+Vector3.up*.95f);
  var rt=new RenderTexture(700,900,24);cam.targetTexture=rt;cam.Render();var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(700,900,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,700,900),0,0);tex.Apply();File.WriteAllBytes("C:/Users/49958944898/Documents/Codex/2026-10-20/ent/work/sol-player.png",tex.EncodeToPNG());RenderTexture.active=old;cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);for(int i=0;i<objects.Length;i++)objects[i].gameObject.layer=layers[i];AnimationMode.StopAnimationMode();
 }
}



