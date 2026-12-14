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
public static class Terra2ScenarioPolish
{
 const string Folder="Assets/02 - CENARIOS/Terra2/ScenarioPolish";
 const string Request="Logs/Terra2ScenarioPolish.request";
 const string Report="Logs/Terra2ScenarioPolish-report.txt";
 const float Enlargement=1.15f;
 static double ready;
 static int phase;
 static Vector3 start;
 static float peak;
 static double until;
 static string results;
 static readonly Dictionary<Mesh,Mesh> meshes=new Dictionary<Mesh,Mesh>();
 static Terra2ScenarioPolish(){ready=EditorApplication.timeSinceStartup+2;EditorApplication.update+=Poll;EditorApplication.playModeStateChanged+=OnPlay;}
 static void Poll(){
  if(!File.Exists(Request)){EditorApplication.update-=Poll;return;}
  if(EditorApplication.timeSinceStartup<ready||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
  EditorApplication.update-=Poll;File.Delete(Request);
  try{Build();}catch(Exception e){File.WriteAllText(Report,"FAILURE\n"+e);Debug.LogException(e);}
 }
 static Vector3 Expand(Vector3 p)=>new Vector3(p.x*Enlargement,p.y,p.z*Enlargement);
 static Mesh Store(Mesh m,string label){m.name=label;AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+label+".asset"));return m;}
 static Mesh Facet(Mesh src){
  if(meshes.TryGetValue(src,out var cached))return cached;
  var source=src.vertices;var uv=src.uv;var colors=src.colors;var vertices=new List<Vector3>();var tex=new List<Vector2>();var tint=new List<Color>();var sub=new List<int[]>();
  for(int s=0;s<src.subMeshCount;s++){
   var indices=src.GetTriangles(s);var ids=new int[indices.Length];
   for(int i=0;i<indices.Length;i++){int v=indices[i];ids[i]=vertices.Count;vertices.Add(source[v]);tex.Add(uv.Length==source.Length?uv[v]:Vector2.zero);tint.Add(colors.Length==source.Length?colors[v]:Color.white);}sub.Add(ids);
  }
  var m=new Mesh();if(vertices.Count>65535)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
  m.SetVertices(vertices);m.SetUVs(0,tex);m.SetColors(tint);m.subMeshCount=sub.Count;for(int s=0;s<sub.Count;s++)m.SetTriangles(sub[s],s);
  m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();Store(m,"Facetas-"+meshes.Count);meshes[src]=m;return m;
 }
 static Mesh Octahedron(){
  var m=new Mesh();m.vertices=new[]{Vector3.up*.5f,Vector3.down*.5f,Vector3.left*.5f,Vector3.right*.5f,Vector3.forward*.5f,Vector3.back*.5f};
  m.triangles=new[]{0,4,3,0,3,5,0,5,2,0,2,4,1,3,4,1,5,3,1,2,5,1,4,2};m.RecalculateNormals();m.RecalculateBounds();return m;
 }
 static Mesh HexCylinder(){
  var v=new List<Vector3>{Vector3.up,Vector3.down};for(int i=0;i<6;i++){float a=i*Mathf.PI/3;v.Add(new Vector3(Mathf.Cos(a)*.5f,1,Mathf.Sin(a)*.5f));v.Add(new Vector3(Mathf.Cos(a)*.5f,-1,Mathf.Sin(a)*.5f));}
  var t=new List<int>();for(int i=0;i<6;i++){int a=2+i*2,b=2+(i+1)%6*2;t.AddRange(new[]{0,b,a,1,a+1,b+1,a,b,a+1,b,b+1,a+1});}
  var m=new Mesh();m.SetVertices(v);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();return m;
 }
 static Mesh River(MeshFilter filter){
  var src=filter.sharedMesh;var source=src.vertices;var indices=src.triangles;var verts=new List<Vector3>();var tris=new List<int>();var colors=new List<Color>();
  void Triangle(Vector3 a,Vector3 b,Vector3 c,int depth){
   if(depth<8&&Mathf.Max(Vector3.Distance(a,b),Vector3.Distance(b,c),Vector3.Distance(c,a))>2.4f){var ab=(a+b)*.5f;var bc=(b+c)*.5f;var ca=(c+a)*.5f;Triangle(a,ab,ca,depth+1);Triangle(ab,b,bc,depth+1);Triangle(ca,bc,c,depth+1);Triangle(ab,bc,ca,depth+1);return;}
   var center=(a+b+c)/3;float tone=.91f+.16f*(.5f+.5f*Mathf.Sin(center.x*2.13f+center.z*3.17f));int n=verts.Count;
   verts.AddRange(new[]{filter.transform.InverseTransformPoint(a),filter.transform.InverseTransformPoint(b),filter.transform.InverseTransformPoint(c)});tris.AddRange(new[]{n,n+1,n+2});
   var color=new Color(tone*.98f,tone,tone*1.025f,1);colors.AddRange(new[]{color,color,color});
  }
  for(int i=0;i<indices.Length;i+=3)Triangle(filter.transform.TransformPoint(source[indices[i]]),filter.transform.TransformPoint(source[indices[i+1]]),filter.transform.TransformPoint(source[indices[i+2]]),0);
  var m=new Mesh();if(verts.Count>65535)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;m.SetVertices(verts);m.SetTriangles(tris,0);m.SetColors(colors);m.RecalculateNormals();m.RecalculateBounds();return Store(m,"Rio-facetado");
 }
 static void Wall(Transform parent,string name,Vector3 position,Vector3 size){var g=new GameObject(name,typeof(BoxCollider));g.transform.SetParent(parent,false);g.transform.position=position;g.GetComponent<BoxCollider>().size=size;g.layer=0;g.isStatic=true;}
 [MenuItem("Tools/Terra 2/Ampliar e refinar low poly")]
 public static void Build(){
  var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/FaseTerra2.unity")throw new Exception("Abra FaseTerra2 antes de aplicar os ajustes.");
  if(scene.GetRootGameObjects().Any(g=>g.name=="Bordas invisíveis / cenário ampliado"))throw new Exception("A melhoria já foi aplicada; ampliação duplicada evitada.");
  Directory.CreateDirectory("Logs");Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
  string backup="Logs/FaseTerra2-before-polish-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity";
  if(!EditorSceneManager.SaveScene(scene,backup,true))throw new Exception("Não foi possível salvar a cópia de segurança.");
  var roots=scene.GetRootGameObjects();var player=roots.SelectMany(g=>g.GetComponentsInChildren<ThirdPersonController>(true)).First();
  var originalSpawn=player.transform.position;
  foreach(var root in roots){
   if(root.GetComponentInChildren<Canvas>(true)!=null||root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(true)!=null)continue;
   root.transform.position=Expand(root.transform.position);
   if(root==player.transform.root.gameObject||root.GetComponentInChildren<Camera>(true)!=null||root.name=="Lighting"||root.GetComponentsInChildren<Light>(true).Any(l=>l.type==LightType.Directional))continue;
   root.transform.localScale=Vector3.Scale(root.transform.localScale,new Vector3(Enlargement,1,Enlargement));EditorUtility.SetDirty(root.transform);
  }
  foreach(var g in roots){
   foreach(var cp in g.GetComponentsInChildren<Terra2Checkpoint>(true)){cp.safePosition=Expand(cp.safePosition);EditorUtility.SetDirty(cp);}
   foreach(var safe in g.GetComponentsInChildren<Terra2Safety>(true)){safe.spawn=Expand(safe.spawn);EditorUtility.SetDirty(safe);}
   foreach(var enemy in g.GetComponentsInChildren<Terra2Enemy>(true)){enemy.home=Expand(enemy.home);enemy.patrolA=Expand(enemy.patrolA);enemy.patrolB=Expand(enemy.patrolB);enemy.arenaCenter=Expand(enemy.arenaCenter);enemy.arenaRadius*=Enlargement;EditorUtility.SetDirty(enemy);}
   foreach(var lever in g.GetComponentsInChildren<Terra2LeverCutscene>(true)){lever.shots=lever.shots.Select(Expand).ToArray();lever.lookTargets=lever.lookTargets.Select(Expand).ToArray();EditorUtility.SetDirty(lever);}
  }
  var oct=Octahedron();var hex=HexCylinder();int faceted=0,rivers=0;
  var matCache=new Dictionary<Material,Material>();
  var shader=Shader.Find("Terra2/FacetedRiver");if(shader==null||!shader.isSupported)throw new Exception("Shader da água não disponível.");
  foreach(var root in roots){
   if(root==player.transform.root.gameObject||root.GetComponentInChildren<Canvas>(true)!=null)continue;
   foreach(var f in root.GetComponentsInChildren<MeshFilter>(true)){
    if(f.sharedMesh==null||f.GetComponent<MeshRenderer>()==null||f.GetComponent<TMPro.TMP_Text>()!=null)continue;
    var renderer=f.GetComponent<MeshRenderer>();
    if(f.GetComponent<Terra2Water>()!=null){
     f.sharedMesh=River(f);var mat=new Material(shader);mat.SetColor("_BaseColor",new Color(.09f,.56f,.66f));mat.SetFloat("_WaveHeight",.085f);AssetDatabase.CreateAsset(mat,AssetDatabase.GenerateUniqueAssetPath(Folder+"/Agua-turquesa.mat"));renderer.sharedMaterial=mat;rivers++;continue;
    }
    var source=f.sharedMesh;if(!source.isReadable)continue;
    bool sphere=source.name=="Sphere";bool cylinder=source.name=="Cylinder";
    f.sharedMesh=Facet(sphere?oct:cylinder?hex:source);faceted++;
    renderer.sharedMaterials=renderer.sharedMaterials.Select(mat=>{
     if(mat==null||!mat.HasProperty("_Smoothness"))return mat;
     if(matCache.TryGetValue(mat,out var clone))return clone;
     clone=new Material(mat);clone.SetFloat("_Smoothness",.06f);AssetDatabase.CreateAsset(clone,AssetDatabase.GenerateUniqueAssetPath(Folder+"/Material-"+matCache.Count+".mat"));matCache[mat]=clone;return clone;
    }).ToArray();EditorUtility.SetDirty(f);EditorUtility.SetDirty(renderer);
   }
  }
  UnityEngine.Object.DestroyImmediate(oct);UnityEngine.Object.DestroyImmediate(hex);
  if(rivers==0)throw new Exception("Nenhuma superfície de rio localizada.");
  var scenery=roots.First(g=>g.name.StartsWith("Cenario terra"));var visible=scenery.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled).ToArray();var bounds=visible[0].bounds;foreach(var r in visible)bounds.Encapsulate(r.bounds);
  // Include the optional sanctuary and the expanded playable bridges inside the perimeter.
  foreach(var r in roots.SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>()).Where(r=>r.enabled&&r.gameObject.activeInHierarchy&&r.transform.root!=player.transform.root))bounds.Encapsulate(r.bounds);
  var border=new GameObject("Bordas invisíveis / cenário ampliado").transform;
  float minY=Mathf.Min(-20,bounds.min.y-10),maxY=Mathf.Max(45,bounds.max.y+20);float y=(minY+maxY)*.5f,height=maxY-minY;
  Wall(border,"Borda oeste",new Vector3(bounds.min.x-.35f,y,bounds.center.z),new Vector3(1.5f,height,bounds.size.z+3));
  Wall(border,"Borda leste",new Vector3(bounds.max.x+.35f,y,bounds.center.z),new Vector3(1.5f,height,bounds.size.z+3));
  Wall(border,"Borda sul",new Vector3(bounds.center.x,y,bounds.min.z-.35f),new Vector3(bounds.size.x+3,height,1.5f));
  Wall(border,"Borda norte",new Vector3(bounds.center.x,y,bounds.max.z+.35f),new Vector3(bounds.size.x+3,height,1.5f));
  Physics.SyncTransforms();
  var checks=new List<string>();
  foreach(var cp in roots.SelectMany(g=>g.GetComponentsInChildren<Terra2Checkpoint>(true))){if(!Physics.Raycast(cp.safePosition+Vector3.up,Vector3.down,3,1,QueryTriggerInteraction.Ignore))throw new Exception("Checkpoint sem chão: "+cp.name);checks.Add(cp.name);}
  var walls=border.GetComponentsInChildren<BoxCollider>();foreach(var w in walls){var origin=w.bounds.center;var direction=new Vector3(bounds.center.x-origin.x,0,bounds.center.z-origin.z).normalized;origin+=direction*3;if(!w.Raycast(new Ray(origin,-direction),out var hit,6))throw new Exception("Barreira sem colisão: "+w.name);if(w.isTrigger||w.GetComponent<Renderer>()!=null)throw new Exception("Barreira visível ou sem bloqueio.");}
  if(Vector3.Distance(player.transform.position,Expand(originalSpawn))>.01f)throw new Exception("Player fora da posição ampliada.");
  results="SUCCESS\nAmpliação horizontal: 15%\n"+faceted+" objetos com faces planas; primitivas curvas simplificadas.\n"+rivers+" rios com água triangular e ondas suaves.\n4 barreiras invisíveis verificadas por raycast.\n"+checks.Count+" checkpoints com piso verificado.\nDimensões: "+bounds.size+"\nBackup: "+backup+"\n";
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report,results);
  Preview(bounds);
  SessionState.SetBool("Terra2.PolishTest",true);EditorApplication.isPlaying=true;
 }
 static void Preview(Bounds bounds){
  string output="C:/Users/49958944898/Documents/Codex/2026-10-07/preciso-que-voc-aumente-um-pouco/outputs";Directory.CreateDirectory(output);
  var camera=new GameObject("Temporary polish preview").AddComponent<Camera>();camera.transform.position=bounds.center+new Vector3(-bounds.size.x*.62f,bounds.size.x*.62f,-bounds.size.z*.74f);camera.transform.LookAt(bounds.center);camera.farClipPlane=1000;camera.fieldOfView=50;
  var rt=new RenderTexture(1600,1000,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1600,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,1000),0,0);image.Apply();File.WriteAllBytes(output+"/cenario-low-poly.png",image.EncodeToPNG());RenderTexture.active=null;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(camera.gameObject);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(rt);
 }
 static void OnPlay(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Terra2.PolishTest",false)){phase=0;until=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Test;}}
 static void Test(){
  if(!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<until)return;
  var player=UnityEngine.Object.FindAnyObjectByType<ThirdPersonController>();if(player==null)return;var inputs=player.GetComponent<StarterAssetsInputs>();var cc=player.GetComponent<CharacterController>();
  try{
   if(phase==0){results=File.ReadAllText(Report);start=player.transform.position;inputs.move=Vector2.up;phase=1;until=EditorApplication.timeSinceStartup+.7;}
   else if(phase==1){inputs.move=Vector2.zero;results+="Movimento em Play: "+Vector3.Distance(start,player.transform.position).ToString("F2")+"m\n";start=player.transform.position;peak=start.y;inputs.jump=true;phase=2;until=0;ready=EditorApplication.timeSinceStartup+4;}
   else if(phase==2){peak=Mathf.Max(peak,player.transform.position.y);if(EditorApplication.timeSinceStartup>ready||(player.Grounded&&peak>start.y+.3f)){inputs.jump=false;results+="Salto: "+(peak-start.y).ToString("F2")+"m; aterrissagem: "+player.Grounded+"\n";var safety=player.GetComponent<Terra2Safety>();cc.enabled=false;player.transform.position=safety.spawn;cc.enabled=true;phase=3;until=EditorApplication.timeSinceStartup+1;}}
   else if(phase==3){File.WriteAllText(Report,results+"Teste em Play concluído.\n");SessionState.SetBool("Terra2.PolishTest",false);EditorApplication.update-=Test;EditorApplication.isPlaying=false;}
  }catch(Exception e){File.AppendAllText(Report,"PLAY FAILURE "+e);SessionState.SetBool("Terra2.PolishTest",false);EditorApplication.update-=Test;EditorApplication.isPlaying=false;}
 }
}
