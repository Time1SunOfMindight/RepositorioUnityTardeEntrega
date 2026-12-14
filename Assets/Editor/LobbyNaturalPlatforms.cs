using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class LobbyNaturalPlatforms {
 const string Out="C:/Users/49958944898/Documents/Codex/2026-11-13/referenced-chatgpt-conversation-this-is-an/work/";
 const string Folder="Assets/02 - CENARIOS/LobbyPolish/NaturalPlatforms";
 static double ready;
 static LobbyNaturalPlatforms(){ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Tick;}
 static void Tick(){if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<ready)return;if(File.Exists(Out+"natural-arches.request")){File.Delete(Out+"natural-arches.request");try{Arches();}catch(Exception e){File.WriteAllText(Out+"natural-arches.txt",e.ToString());}return;}if(File.Exists(Out+"natural-finish.request")){File.Delete(Out+"natural-finish.request");try{Finish();}catch(Exception e){File.WriteAllText(Out+"natural-finish.txt",e.ToString());}return;}if(!File.Exists(Out+"natural-platforms.request"))return;File.Delete(Out+"natural-platforms.request");try{Run();}catch(Exception e){File.WriteAllText(Out+"natural-platforms-result.txt",e.ToString());Debug.LogException(e);}}
 static void Arches(){
  var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/Lobby.unity")throw new Exception("Abra o Lobby.");EditorSceneManager.SaveScene(scene,Out+"Lobby-before-matching-arches.unity",true);var stone=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Pedra natural clara.mat");if(!stone)throw new Exception("Material do piso não encontrado.");int count=0;var roots=scene.GetRootGameObjects();
  foreach(var portal in roots.Where(g=>new[]{"PortalVenus","PortalTerra","PortalMarte","PortalJupiter","PortalUrano","PortalBoss"}.Contains(g.name)))foreach(var renderer in portal.GetComponentsInChildren<MeshRenderer>(true)){
   if(renderer.name=="group7_pasted__pPlatonic1"||renderer.name.Contains("Cone3")){Undo.RecordObject(renderer,"Pedras do arco na cor do piso");renderer.sharedMaterial=stone;count++;}
   if(renderer.sharedMaterial&&renderer.sharedMaterial.shader.name=="Lobby/Pale Earth Portal"){var scroll=renderer.GetComponent<SoTextura>();if(scroll){Undo.RecordObject(scroll,"Preservar animação própria do portal claro");scroll.enabled=false;}}
  }
  var holder=roots.Single(g=>g.name=="Lobby / plataformas de pedra e caminho único");foreach(var renderer in holder.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("Pedra apoiada"))){Undo.RecordObject(renderer,"Mesma pedra no caminho e arco");renderer.sharedMaterial=stone;}
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Vector3 center=roots.First(g=>g.name=="Praça / medalhão solar de nascimento").transform.position;var mars=roots.Single(g=>g.name=="PortalMarte").transform.position;Preview(mars+(center-mars).normalized*12+Vector3.up*5,mars+Vector3.up*1.6f,"natural-portal-base.png",57);Preview(center+new Vector3(0,53,-24),center,"single-stone-paths.png",66);File.WriteAllText(Out+"natural-arches.txt","SUCCESS\n"+count+" peças dos arcos usando o mesmo material de pedra do piso.\n66 pedras do caminho no mesmo tom.\nRolagem incompatível da Terra desativada; animação própria preservada.");SceneView.RepaintAll();
 }
 static Material Mat(string name,Color color){var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.12f);m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(.018f,.020f,.019f));m.enableInstancing=true;AssetDatabase.CreateAsset(m,Folder+"/"+name+".mat");return m;}
 static float Ground(Vector3 point){foreach(var terrain in Terrain.activeTerrains){var col=terrain.GetComponent<TerrainCollider>();if(col&&col.Raycast(new Ray(point+Vector3.up*50,Vector3.down),out var hit,100))return hit.point.y;}return 0;}
 static GameObject MeshGo(string name,Transform parent,Mesh mesh,Material material,bool collider){var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(parent,false);g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<Renderer>().sharedMaterial=material;if(collider)g.AddComponent<MeshCollider>().sharedMesh=mesh;return g;}
 static Mesh Disc(string name,float radius,float bottom,float top,int sides=64,float start=0,float sweep=360){
  var verts=new List<Vector3>();var triangles=new List<int>();bool full=sweep>359;verts.Add(new Vector3(0,top,0));
  for(int ring=0;ring<3;ring++)for(int i=0;i<=sides;i++){float angle=(start+sweep*i/sides)*Mathf.Deg2Rad;float r=radius*(ring==0?.985f:ring==1?1:.98f);float y=ring==0?top:ring==1?top-.035f:bottom;verts.Add(new Vector3(Mathf.Sin(angle)*r,y,Mathf.Cos(angle)*r));}
  for(int i=0;i<sides;i++){triangles.AddRange(new[]{0,i+1,i+2});for(int ring=0;ring<2;ring++){int a=1+ring*(sides+1)+i,b=a+1,c=a+sides+1,d=c+1;triangles.AddRange(new[]{a,c,b,b,c,d});}}
  if(!full){int end=sides+1;verts.Add(new Vector3(0,bottom,0));int baseCenter=verts.Count-1;triangles.AddRange(new[]{0,baseCenter,1,1,baseCenter,1+2*(sides+1),0,end,baseCenter,end,end+2*(sides+1),baseCenter});}
  var mesh=new Mesh{name=name};mesh.SetVertices(verts);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"/"+name+".asset");return mesh;
 }
 static Mesh FloorTiles(){
  var rng=new System.Random(681);var seeds=new List<Vector2>();for(int x=-3;x<=3;x++)for(int z=-3;z<=3;z++){var p=new Vector2(x*1.4f+(float)(rng.NextDouble()-.5)*.55f,z*1.4f+(float)(rng.NextDouble()-.5)*.55f);if(p.magnitude<4.9f)seeds.Add(p);}
  var verts=new List<Vector3>();var triangles=new[]{new List<int>(),new List<int>(),new List<int>()};
  for(int cell=0;cell<seeds.Count;cell++){
   var polygon=new List<Vector2>();for(int j=0;j<64;j++){float a=j*2*Mathf.PI/64;polygon.Add(new Vector2(Mathf.Sin(a),Mathf.Cos(a))*4.78f);}
   for(int other=0;other<seeds.Count&&polygon.Count>0;other++){if(other==cell)continue;Vector2 normal=seeds[other]-seeds[cell];float limit=(seeds[other].sqrMagnitude-seeds[cell].sqrMagnitude)*.5f;var clipped=new List<Vector2>();for(int j=0;j<polygon.Count;j++){var a=polygon[j];var b=polygon[(j+1)%polygon.Count];float da=Vector2.Dot(a,normal)-limit,db=Vector2.Dot(b,normal)-limit;if(da<=0)clipped.Add(a);if((da<0)!=(db<0))clipped.Add(Vector2.Lerp(a,b,da/(da-db)));}polygon=clipped;}
   if(polygon.Count<3)continue;Vector2 middle=Vector2.zero;foreach(var v in polygon)middle+=v;middle/=polygon.Count;int start=verts.Count;verts.Add(new Vector3(middle.x,.265f,middle.y));foreach(var v in polygon){var p=Vector2.Lerp(v,middle,.026f);verts.Add(new Vector3(p.x,.265f,p.y));}var tr=triangles[cell%3];for(int j=0;j<polygon.Count;j++)tr.AddRange(new[]{start,start+j+1,start+(j+1)%polygon.Count+1});
  }
  var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/Lajes.asset");bool fresh=!mesh;if(fresh)mesh=new Mesh{name="Lajes irregulares de pedra"};else mesh.Clear();mesh.SetVertices(verts);mesh.subMeshCount=3;for(int j=0;j<3;j++)mesh.SetTriangles(triangles[j],j);mesh.RecalculateNormals();mesh.RecalculateBounds();if(fresh)AssetDatabase.CreateAsset(mesh,Folder+"/Lajes.asset");EditorUtility.SetDirty(mesh);return mesh;
 }
 static void Finish(){
  var scene=SceneManager.GetActiveScene();var holder=scene.GetRootGameObjects().Single(g=>g.name=="Lobby / plataformas de pedra e caminho único");var mesh=FloorTiles();var materials=new[]{AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Pedra natural clara.mat"),AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Lajes cinza quente.mat"),AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Pedras do caminho.mat")};foreach(var r in holder.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name=="Detalhes das lajes")){r.GetComponent<MeshFilter>().sharedMesh=mesh;r.sharedMaterials=materials;}AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);Vector3 center=scene.GetRootGameObjects().First(g=>g.name=="Praça / medalhão solar de nascimento").transform.position;var mars=scene.GetRootGameObjects().Single(g=>g.name=="PortalMarte").transform.position;Preview(mars+(center-mars).normalized*12+Vector3.up*5,mars+Vector3.up*1.6f,"natural-portal-base.png",57);File.WriteAllText(Out+"natural-finish.txt","SUCCESS: piso com lajes irregulares e três tons de pedra.");SceneView.RepaintAll();
 }
 static void Run(){
  var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/Lobby.unity")throw new Exception("Abra o Lobby.");var roots=scene.GetRootGameObjects();if(roots.Any(g=>g.name=="Lobby / plataformas de pedra e caminho único"))throw new Exception("Bases já instaladas.");
  EditorSceneManager.SaveScene(scene,Out+"Lobby-before-natural-platforms.unity",true);Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
  var outline=AssetDatabase.LoadAssetAtPath<Material>("Assets/02 - CENARIOS/LobbyPolish/Contorno fino do Sol.mat");Undo.RecordObject(outline,"Amarelo claro do dash e contorno fino");outline.SetColor("_OutlineColor",new Color(1,.97f,.67f)*1.25f);outline.SetFloat("_OutlinePixels",.75f);EditorUtility.SetDirty(outline);
  var holder=new GameObject("Lobby / plataformas de pedra e caminho único");Undo.RegisterCreatedObjectUndo(holder,"Bases naturais e pedras apoiadas");
  var stone=Mat("Pedra natural clara",new Color(.43f,.46f,.46f));var edge=Mat("Borda de rocha",new Color(.28f,.31f,.32f));var tile=Mat("Lajes cinza quente",new Color(.39f,.41f,.40f));var pathMat=Mat("Pedras do caminho",new Color(.42f,.44f,.42f));var moss=Mat("Musgo discreto",new Color(.12f,.19f,.075f));
  var baseMesh=Disc("Base arredondada",5.4f,-.04f,.10f);var deckMesh=Disc("Piso superior",4.9f,.08f,.26f);var step1=Disc("Degrau inferior",5.9f,-.02f,.08f,40,133,94);var step2=Disc("Degrau intermediário",5.55f,.04f,.16f,40,133,94);var step3=Disc("Degrau superior",5.15f,.12f,.24f,40,133,94);var tiles=FloorTiles();
  var stones=Enumerable.Range(711,5).Select(n=>AssetDatabase.LoadAssetAtPath<Mesh>("Assets/02 - CENARIOS/LobbyPolish/Refresh/Pedra "+n+".asset")).ToArray();if(stones.Any(m=>!m))throw new Exception("Pedras arredondadas ausentes.");
  var oldPaths=roots.Single(g=>g.name=="Lobby / caminhos arredondados e energia");foreach(Transform t in oldPaths.transform)if(t.name.StartsWith("Caminho de pedras /")){Undo.RecordObject(t.gameObject,"Uma fileira de pedras");t.gameObject.SetActive(false);}
  var architecture=roots.FirstOrDefault(g=>g.name.Contains("arquitetura dos portais"));if(architecture)foreach(var t in architecture.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Rampa contínua"))){Undo.RecordObject(t.gameObject,"Substituir rampa antiga");t.gameObject.SetActive(false);}
  Vector3 center=roots.First(g=>g.name=="Praça / medalhão solar de nascimento").transform.position;center.y=0;int total=0;var report=new System.Text.StringBuilder();
  foreach(string name in new[]{"Venus","Terra","Marte","Jupiter","Urano","Boss"}){
   var portal=roots.Single(g=>g.name=="Portal"+name);Vector3 p=portal.transform.position;Vector3 outward=Vector3.ProjectOnPlane(p-center,Vector3.up).normalized;float ground=Ground(p);
   foreach(var t in portal.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="pCylinder1"||t.name=="pSphere1")){Undo.RecordObject(t.gameObject,"Retirar base em engrenagem");t.gameObject.SetActive(false);}
   foreach(var renderer in portal.GetComponentsInChildren<MeshRenderer>(true)){var m=renderer.sharedMaterial;if(renderer.name.Contains("Cone4")&&m&&m.HasProperty("_BaseColor")&&m.GetColor("_BaseColor").maxColorComponent<.005f){Undo.RecordObject(renderer.gameObject,"Trocar rochas pretas por rochas naturais");renderer.gameObject.SetActive(false);}}
   var platform=new GameObject("Plataforma / "+name);platform.transform.SetParent(holder.transform,false);platform.transform.SetPositionAndRotation(new Vector3(p.x,ground,p.z),Quaternion.LookRotation(outward));
   MeshGo("Ilhota de pedra arredondada",platform.transform,baseMesh,edge,true);MeshGo("Lajes do portal",platform.transform,deckMesh,stone,true);MeshGo("Detalhes das lajes",platform.transform,tiles,tile,false);MeshGo("Degrau 1 / entrada",platform.transform,step1,stone,true);MeshGo("Degrau 2 / entrada",platform.transform,step2,stone,true);MeshGo("Degrau 3 / entrada",platform.transform,step3,stone,true);
   var rng=new System.Random(900+total);
   for(int n=0;n<8;n++){float angle=(n<4?-1:1)*(65+(n%4)*24)*Mathf.Deg2Rad;var rock=GameObject.CreatePrimitive(PrimitiveType.Sphere);rock.name="Rocha lateral "+n;rock.transform.SetParent(platform.transform,false);rock.transform.localPosition=new Vector3(Mathf.Sin(angle)*4.8f,.24f,Mathf.Cos(angle)*4.8f);float size=.55f+(float)rng.NextDouble()*.55f;rock.transform.localScale=new Vector3(size*1.25f,size*.78f,size);rock.transform.localRotation=Quaternion.Euler(rng.Next(30),rng.Next(360),rng.Next(20));rock.GetComponent<Renderer>().sharedMaterial=n%3==0?tile:edge;UnityEngine.Object.DestroyImmediate(rock.GetComponent<Collider>());
    var patch=GameObject.CreatePrimitive(PrimitiveType.Sphere);patch.name="Musgo junto à borda";patch.transform.SetParent(platform.transform,false);patch.transform.localPosition=rock.transform.localPosition+new Vector3(.1f,-.12f,.15f);patch.transform.localScale=new Vector3(size*1.45f,.08f,size*1.25f);patch.GetComponent<Renderer>().sharedMaterial=moss;UnityEngine.Object.DestroyImmediate(patch.GetComponent<Collider>());
   }
   var path=new GameObject("Caminho único / "+name);path.transform.SetParent(holder.transform,false);var sideways=Vector3.Cross(Vector3.up,outward);float end=Vector3.ProjectOnPlane(p-center,Vector3.up).magnitude-6.6f;
   for(int n=0;n<11;n++){float t=n/10f;float distance=Mathf.Lerp(8,end,t);float bend=Mathf.Sin(t*Mathf.PI)*.42f;var position=center+outward*distance+sideways*(bend+(float)(rng.NextDouble()-.5)*.18f);float floor=Ground(position);position.y=floor-.025f;var g=MeshGo("Pedra apoiada "+n,path.transform,stones[rng.Next(5)],pathMat,true);g.transform.position=position;g.transform.rotation=Quaternion.Euler(0,rng.Next(360),0);float scale=.45f+(float)rng.NextDouble()*.12f;g.transform.localScale=new Vector3(scale,1,scale*(.9f+(float)rng.NextDouble()*.2f));total++;
    float nearest=Vector3.ProjectOnPlane(g.transform.position-p,Vector3.up).magnitude-Mathf.Max(g.transform.localScale.x,g.transform.localScale.z);if(nearest<5.95f)throw new Exception("Pedra invadindo plataforma "+name);if(Mathf.Abs(g.transform.position.y-(floor-.025f))>.005f)throw new Exception("Pedra sem apoio "+name);
   }
   report.AppendLine(name+": 11 pedras em uma fileira; final antes dos degraus; chão="+ground.ToString("F3"));
  }
  Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  var mars=roots.Single(g=>g.name=="PortalMarte").transform.position;Preview(mars+(center-mars).normalized*12+Vector3.up*5,mars+Vector3.up*1.6f,"natural-portal-base.png",57);Preview(center+new Vector3(0,53,-24),center,"single-stone-paths.png",66);
  var player=roots.SelectMany(g=>g.GetComponentsInChildren<ExternalSolarAura>(true)).First();Preview(player.transform.position+new Vector3(1.5f,1.4f,-4),player.transform.position+Vector3.up,"pale-thin-solar-outline.png",42);
  File.WriteAllText(Out+"natural-platforms-result.txt","SUCCESS\nContorno .75 pixels; amarelo claro do dash.\n"+total+" pedras apoiadas; bases circulares com 3 degraus de 8cm.\n"+report);SceneView.RepaintAll();
 }
 static void Preview(Vector3 pos,Vector3 target,string file,float fov){var g=new GameObject("Prévia temporária / bases de pedra");var cam=g.AddComponent<Camera>();cam.transform.position=pos;cam.transform.LookAt(target);cam.fieldOfView=fov;cam.farClipPlane=1500;cam.clearFlags=CameraClearFlags.Skybox;var data=g.AddComponent<UniversalAdditionalCameraData>();data.requiresDepthTexture=true;data.renderPostProcessing=true;var rt=new RenderTexture(1400,1100,24);var previous=RenderTexture.active;try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var img=new Texture2D(1400,1100,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,1400,1100),0,0);img.Apply();File.WriteAllBytes(Out+file,img.EncodeToPNG());UnityEngine.Object.DestroyImmediate(img);}finally{RenderTexture.active=previous;cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(g);}}
}
