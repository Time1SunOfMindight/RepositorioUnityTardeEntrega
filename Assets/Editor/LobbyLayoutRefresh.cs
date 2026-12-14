using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class LobbyLayoutRefresh {
 const string Out="C:/Users/49958944898/Documents/Codex/2026-11-13/referenced-chatgpt-conversation-this-is-an/work/";
 static double ready;
 static LobbyLayoutRefresh(){ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Tick;}
 static void Tick(){if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.timeSinceStartup<ready)return;if(File.Exists(Out+"layout-apply.request")){File.Delete(Out+"layout-apply.request");try{Apply();}catch(Exception e){File.WriteAllText(Out+"layout-result.txt",e.ToString());Debug.LogException(e);}return;}if(!File.Exists(Out+"layout-inspect.request"))return;File.Delete(Out+"layout-inspect.request");try{Inspect();}catch(Exception e){File.WriteAllText(Out+"layout-inspect.txt",e.ToString());}}
 const string Folder="Assets/02 - CENARIOS/LobbyPolish/Refresh";
 static readonly string[] Names={"Venus","Terra","Marte","Jupiter","Urano","Boss"};
 static readonly float[] Angles={30,330,270,210,150,90};
 static readonly Color[] Colors={new Color(1,.72f,.25f),new Color(.70f,.91f,1),new Color(1,.28f,.08f),new Color(1,.82f,.56f),new Color(.43f,.91f,1),new Color(.78f,.40f,1)};
 static Vector3 center;
 static Material Lit(string name,Color color){var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.16f);m.enableInstancing=true;AssetDatabase.CreateAsset(m,Folder+"/"+name+".mat");return m;}
 static void Move(Transform t,Vector3 old,Vector3 next,Quaternion rotation){Undo.RecordObject(t,"Alinhar portais");t.SetPositionAndRotation(next+rotation*(t.position-old),rotation*t.rotation);}
 static Mesh Stone(int seed){var random=new System.Random(seed);const int N=18;var vertices=new Vector3[N*3+1];var tri=new List<int>();vertices[0]=new Vector3(0,.13f,0);float[] radii=new float[N];for(int n=0;n<N;n++)radii[n]=.90f+(float)random.NextDouble()*.10f;for(int ring=0;ring<3;ring++)for(int n=0;n<N;n++){float a=n*2*Mathf.PI/N;float radius=radii[n]*(ring==0?.87f:ring==1?1:.88f);vertices[1+ring*N+n]=new Vector3(Mathf.Sin(a)*radius,ring==0?.13f:ring==1?.08f:0,Mathf.Cos(a)*radius);if(ring==0){tri.Add(0);tri.Add(1+n);tri.Add(1+(n+1)%N);}if(ring<2){int a0=1+ring*N+n,b0=1+ring*N+(n+1)%N,a1=a0+N,b1=b0+N;tri.Add(a0);tri.Add(a1);tri.Add(b0);tri.Add(b0);tri.Add(a1);tri.Add(b1);}}
  var mesh=new Mesh{name="Pedra arredondada "+seed};mesh.vertices=vertices;mesh.triangles=tri.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"/Pedra "+seed+".asset");return mesh;}
 static Light Lamp(string name,Transform parent,Vector3 pos,float intensity,float range){var g=new GameObject(name,typeof(Light));g.transform.SetParent(parent,false);g.transform.localPosition=pos;var l=g.GetComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.78f,.42f);l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;return l;}
 static GameObject RecoverPlayer(Scene scene){var existing=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CharacterController>(true)).FirstOrDefault(c=>c.CompareTag("Player"));if(existing)return existing.gameObject;
  var source=EditorSceneManager.OpenScene("Assets/Editor/LobbyRecoverySource.unity",OpenSceneMode.Additive);GameObject player=null;try{var original=source.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CharacterController>(true)).First(c=>c.CompareTag("Player"));SceneManager.SetActiveScene(scene);player=UnityEngine.Object.Instantiate(original.gameObject);player.name="Player / Sol";if(player.scene!=scene)SceneManager.MoveGameObjectToScene(player,scene);Undo.RegisterCreatedObjectUndo(player,"Recuperar Sol da última cópia");}finally{EditorSceneManager.CloseScene(source,true);SceneManager.SetActiveScene(scene);}return player;
 }
 static void Aura(GameObject player){
  foreach(var l in player.GetComponentsInChildren<Light>(true))if(l.name=="Sol / aura de luz suave"){Undo.RecordObject(l,"Remover luz interna");l.enabled=false;}
  var comp=player.GetComponent<ExternalSolarAura>()??Undo.AddComponent<ExternalSolarAura>(player);
  var halo=GameObject.CreatePrimitive(PrimitiveType.Quad);halo.name="Aura externa / halo dourado";halo.transform.SetParent(player.transform,false);halo.transform.localPosition=new Vector3(0,1.05f,.43f);halo.transform.localScale=new Vector3(1.9f,2.65f,1);UnityEngine.Object.DestroyImmediate(halo.GetComponent<Collider>());
  var material=new Material(Shader.Find("Lobby/External Solar Aura"));AssetDatabase.CreateAsset(material,Folder+"/Aura externa do Sol.mat");halo.GetComponent<Renderer>().sharedMaterial=material;halo.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;comp.halo=halo.transform;
  for(int n=0;n<3;n++){float a=n*2*Mathf.PI/3;Lamp("Luz externa do Sol "+n,player.transform,new Vector3(Mathf.Sin(a)*.85f,1.25f,Mathf.Cos(a)*.85f),.50f,3.7f);}
 }
 static void PortalParticles(Transform parent,MeshRenderer surface,Color color,Material material){
  var g=new GameObject("Partículas / energia da superfície",typeof(ParticleSystem));g.transform.SetParent(parent,false);g.transform.position=surface.bounds.center;var ps=g.GetComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=ps.main;main.loop=true;main.prewarm=true;main.duration=5;main.startLifetime=new ParticleSystem.MinMaxCurve(1.1f,2.7f);main.startSpeed=new ParticleSystem.MinMaxCurve(.04f,.18f);main.startSize=new ParticleSystem.MinMaxCurve(.025f,.09f);main.startColor=color;main.maxParticles=140;main.simulationSpace=ParticleSystemSimulationSpace.World;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.MeshRenderer;shape.meshRenderer=surface;shape.meshShapeType=ParticleSystemMeshShapeType.Triangle;shape.normalOffset=.035f;var emission=ps.emission;emission.rateOverTime=32;var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=new ParticleSystem.MinMaxCurve(-.12f,.12f);velocity.y=new ParticleSystem.MinMaxCurve(.15f,.65f);velocity.z=new ParticleSystem.MinMaxCurve(-.12f,.12f);var fade=ps.colorOverLifetime;fade.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(color,0),new GradientColorKey(Color.Lerp(color,Color.white,.4f),1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.8f,.15f),new GradientAlphaKey(0,1)});fade.color=gradient;var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.4f),new Keyframe(.25f,1),new Keyframe(1,0)));var renderer=g.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;ps.Simulate(2,true,true,true);ps.Play();
 }
 static void Apply(){
  var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/Lobby.unity")throw new Exception("Abra o Lobby.");if(scene.GetRootGameObjects().Any(g=>g.name=="Lobby / caminhos arredondados e energia"))throw new Exception("A reforma já existe.");
  EditorSceneManager.SaveScene(scene,Out+"Lobby-before-layout-refresh.unity",true);Directory.CreateDirectory(Folder);AssetDatabase.Refresh();Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Organizar portais, caminhos e aura do Sol");
  var player=RecoverPlayer(scene);var roots=scene.GetRootGameObjects();center=roots.First(g=>g.name=="Praça / medalhão solar de nascimento").transform.position;center.y=0;
  var solar=roots.First(g=>g.name=="Praça / medalhão solar de nascimento");foreach(var w in solar.GetComponents<SolarMedallionWarmth>()){Undo.RecordObject(w,"Luz ao redor do medalhão");w.enabled=false;}foreach(var l in solar.GetComponentsInChildren<Light>()){Undo.RecordObject(l,"Retirar fonte interna central");l.enabled=false;}for(int n=0;n<4;n++){float a=n*Mathf.PI*.5f;Lamp("Luz externa do anel "+n,solar.transform,new Vector3(Mathf.Sin(a)*3.45f,.9f,Mathf.Cos(a)*3.45f),3.6f,9);}
  Aura(player);var controller=player.GetComponent<CharacterController>();controller.enabled=false;player.transform.position=center+Vector3.up*.30f;controller.enabled=true;
  foreach(var camera in roots.SelectMany(g=>g.GetComponentsInChildren<SimpleFollowCamera>(true))){Undo.RecordObject(camera,"Restaurar câmera do Sol");camera.target=player.transform;}
  foreach(var arrival in roots.SelectMany(g=>g.GetComponentsInChildren<LobbyReturnArrival>(true))){Undo.RecordObject(arrival,"Restaurar retorno do Sol");arrival.player=player.GetComponent<StarterAssets.ThirdPersonController>();}
  var holder=new GameObject("Lobby / caminhos arredondados e energia");Undo.RegisterCreatedObjectUndo(holder,"Caminhos e partículas");
  var portals=Names.Select(name=>roots.First(g=>g.name=="Portal"+name)).ToArray();var old=portals.Select(g=>g.transform.position).ToArray();var next=Angles.Select(a=>center+new Vector3(Mathf.Sin(a*Mathf.Deg2Rad)*30,0,Mathf.Cos(a*Mathf.Deg2Rad)*30)).ToArray();
  var badges=roots.SelectMany(g=>g.GetComponentsInChildren<LobbyPlanetEmblem>(true)).ToArray();var mats=new[]{Lit("Pedra cinza azul",new Color(.33f,.38f,.41f)),Lit("Pedra cinza clara",new Color(.43f,.47f,.49f)),Lit("Pedra cinza quente",new Color(.39f,.38f,.34f)),Lit("Pedra ardósia",new Color(.26f,.31f,.34f))};var stoneMeshes=Enumerable.Range(0,5).Select(n=>Stone(711+n)).ToArray();var particleMat=new Material(Shader.Find("Lobby/Solar Heat Particle"));AssetDatabase.CreateAsset(particleMat,Folder+"/Energia das partículas.mat");
  var props=roots.Where(g=>g.name.StartsWith("model")||g.name.StartsWith("PUSHILIN_icicle")||g.name.StartsWith("CommonTree_Autumn")).Select(g=>g.transform).ToList();var architecture=roots.FirstOrDefault(g=>g.name.Contains("arquitetura dos portais"));if(architecture)props.AddRange(architecture.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Rampa contínua")));var manager=roots.FirstOrDefault(g=>g.name=="ParticulaManager");if(manager)foreach(Transform child in manager.transform)props.Add(child);
  var assigned=new HashSet<Transform>();var report=new StringBuilder();int totalStones=0;
  for(int index=0;index<6;index++){
   string name=Names[index];var badge=badges.First(b=>b.name=="Emblema / "+name);var rotation=Quaternion.AngleAxis(Mathf.DeltaAngle(badge.transform.eulerAngles.y,Angles[index]),Vector3.up);
   foreach(var prop in props){if(assigned.Contains(prop))continue;Vector3 p=prop.position;int nearest=Enumerable.Range(0,6).OrderBy(n=>Vector3.ProjectOnPlane(p-old[n],Vector3.up).sqrMagnitude).First();if(nearest==index&&Vector3.ProjectOnPlane(p-old[index],Vector3.up).magnitude<18){Move(prop,old[index],next[index],rotation);assigned.Add(prop);}}
   Move(portals[index].transform,old[index],next[index],rotation);Move(badge.transform,old[index],next[index],rotation);
   foreach(var marker in roots.SelectMany(g=>g.GetComponentsInChildren<PortalAccessibility>(true)).Where(m=>m.destination==name))Move(marker.transform,old[index],next[index],rotation);
   var dark=portals[index].transform.Find("pSphere1");if(dark){Undo.RecordObject(dark.gameObject,"Retirar base preta");dark.gameObject.SetActive(false);}
   var platform=portals[index].transform.Find("pCylinder1");if(platform){var renderer=platform.GetComponent<Renderer>();float radius=Mathf.Max(renderer.bounds.extents.x,renderer.bounds.extents.z);Undo.RecordObject(platform,"Padronizar base de Marte");platform.localScale*=6.65f/radius;}
   var surface=portals[index].GetComponentsInChildren<MeshRenderer>(true).First(r=>r.name=="pDisc2");
   if(name=="Terra"){
    var material=new Material(Shader.Find("Lobby/Pale Earth Portal"));material.SetTexture("_MainTex",surface.sharedMaterial.mainTexture);material.mainTextureScale=surface.sharedMaterial.mainTextureScale;material.mainTextureOffset=surface.sharedMaterial.mainTextureOffset;AssetDatabase.CreateAsset(material,Folder+"/Terra azul claro e branco.mat");Undo.RecordObject(surface,"Suavizar o azul da Terra");surface.sharedMaterial=material;
    foreach(var l in portals[index].GetComponentsInChildren<Light>(true)){Undo.RecordObject(l,"Luz clara da Terra");l.color=new Color(.70f,.90f,1);l.intensity=Mathf.Min(l.intensity,2.1f);}
   }
   var fxParent=new GameObject("Energia / "+name);fxParent.transform.SetParent(holder.transform,false);PortalParticles(fxParent.transform,surface,Colors[index],particleMat);
   var path=new GameObject("Caminho de pedras / "+name);path.transform.SetParent(holder.transform,false);var direction=(next[index]-center).normalized;var side=Vector3.Cross(Vector3.up,direction);var random=new System.Random(203+index);const int rows=16;
   for(int row=0;row<rows;row++)for(int column=0;column<3;column++){
    float t=row/(float)(rows-1);float distance=Mathf.Lerp(8,27.8f,t)+(float)(random.NextDouble()-.5)*.30f;float bend=Mathf.Sin(t*Mathf.PI*1.5f+index)*.7f;float offset=(column-1)*.92f+(float)(random.NextDouble()-.5)*.22f+bend;var p=center+direction*distance+side*offset;p.y=.035f+Mathf.SmoothStep(0,1,Mathf.InverseLerp(20,24,distance))*.57f;
    var stone=new GameObject("Pedra "+row+"-"+column,typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));stone.transform.SetParent(path.transform,false);stone.transform.position=p;stone.transform.rotation=Quaternion.Euler(0,random.Next(360),0);float scale=.48f+(float)random.NextDouble()*.12f;stone.transform.localScale=new Vector3(scale,1,scale*(.84f+(float)random.NextDouble()*.30f));var mesh=stoneMeshes[random.Next(stoneMeshes.Length)];stone.GetComponent<MeshFilter>().sharedMesh=mesh;stone.GetComponent<MeshCollider>().sharedMesh=mesh;stone.GetComponent<Renderer>().sharedMaterial=mats[random.Next(mats.Length)];stone.isStatic=true;totalStones++;
   }
   var ramp=GameObject.CreatePrimitive(PrimitiveType.Cube);ramp.name="Passagem suave sob as pedras / "+name;ramp.transform.SetParent(path.transform,false);ramp.transform.position=center+direction*22+Vector3.up*.31f;ramp.transform.rotation=Quaternion.LookRotation(direction)*Quaternion.Euler(-Mathf.Atan2(.60f,4)*Mathf.Rad2Deg,0,0);ramp.transform.localScale=new Vector3(3.3f,.08f,4.1f);ramp.GetComponent<Renderer>().enabled=false;
   report.AppendLine(name+" raio="+Vector3.Distance(center,next[index]).ToString("F2")+" p="+next[index]+" destino="+surface.GetComponent<Portal>()?.nomeDaCena);
  }
  foreach(var oldPaths in roots.Where(g=>g.name.StartsWith("Caminhos de pedra / seis portais"))){Undo.RecordObject(oldPaths,"Substituir caminhos antigos");oldPaths.SetActive(false);}
  foreach(var prop in props.Where(t=>t.name.StartsWith("Rampa contínua"))){var renderer=prop.GetComponent<Renderer>();if(renderer){Undo.RecordObject(renderer,"Acabamento de pedras arredondadas");renderer.enabled=false;}}
  Physics.SyncTransforms();if(portals.Any(p=>!p.GetComponentsInChildren<Portal>(true).Any(q=>!string.IsNullOrEmpty(q.nomeDaCena))))throw new Exception("Portal sem destino.");
  Undo.CollapseUndoOperations(group);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  Preview(center+new Vector3(0,61,-27),center+Vector3.up*1,"layout-overview.png",65);
  Preview(center+new Vector3(2,4,-7),player.transform.position+Vector3.up,"external-sol-aura.png",50);
  Preview(next[1]+(center-next[1]).normalized*13+Vector3.up*4,next[1]+Vector3.up*3,"pale-earth-portal.png",50);
  File.WriteAllText(Out+"layout-result.txt","SUCCESS\nSol recuperado e referências restauradas.\n"+totalStones+" pedras arredondadas; 6 sistemas de partículas.\n"+report);
 }
 static void Preview(Vector3 pos,Vector3 target,string file,float fov){var go=new GameObject("Prévia temporária / reforma");var cam=go.AddComponent<Camera>();cam.transform.position=pos;cam.transform.LookAt(target);cam.fieldOfView=fov;cam.clearFlags=CameraClearFlags.Skybox;cam.farClipPlane=1500;var data=go.AddComponent<UniversalAdditionalCameraData>();data.requiresDepthTexture=true;data.renderPostProcessing=true;var rt=new RenderTexture(1500,1100,24);var previous=RenderTexture.active;try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var image=new Texture2D(1500,1100,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1500,1100),0,0);image.Apply();File.WriteAllBytes(Out+file,image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);}finally{RenderTexture.active=previous;cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(go);}}
 static string PathOf(Transform t){return t.parent?PathOf(t.parent)+"/"+t.name:t.name;}
 static void Inspect(){var s=SceneManager.GetActiveScene();var b=new StringBuilder();b.AppendLine(s.path+" dirty="+s.isDirty);foreach(var root in s.GetRootGameObjects()){
  b.AppendLine("ROOT "+root.name+" p="+root.transform.position+" count="+root.GetComponentsInChildren<Renderer>(true).Length);
  if(root.name.StartsWith("Portal")||root.name.Contains("arquitetura")||root.name.Contains("Caminhos"))foreach(var t in root.GetComponentsInChildren<Transform>(true)){
   var r=t.GetComponent<Renderer>();if(!r)continue;b.AppendLine("R "+PathOf(t)+" active="+t.gameObject.activeInHierarchy+" enabled="+r.enabled+" B="+r.bounds+" mat="+string.Join("|",r.sharedMaterials.Select(m=>AssetDatabase.GetAssetPath(m))));
   if(root.name=="PortalTerra"||root.name=="PortalMarte")foreach(var m in r.sharedMaterials.Where(m=>m)){b.AppendLine(" MAT "+m.name+" shader="+m.shader.name);foreach(var p in m.shader.GetPropertyCount()>0?Enumerable.Range(0,m.shader.GetPropertyCount()).ToArray():new int[0]){var type=m.shader.GetPropertyType(p);var name=m.shader.GetPropertyName(p);if(type==UnityEngine.Rendering.ShaderPropertyType.Color)b.AppendLine("  "+name+"="+m.GetColor(name));}}
  }
 }foreach(var r in s.GetRootGameObjects())foreach(var t in r.GetComponentsInChildren<Transform>(true)){if(t.GetComponent<CharacterController>())b.AppendLine("CHARACTER "+PathOf(t)+" active="+t.gameObject.activeInHierarchy);if(r.name=="ParticulaManager" && (t.parent==r.transform||t.GetComponent<Light>()))b.AppendLine("FX "+PathOf(t)+" p="+t.position);}b.AppendLine("PLAYERS GLOBAL "+string.Join("|",UnityEngine.Object.FindObjectsByType<CharacterController>(FindObjectsInactive.Include).Select(c=>c.gameObject.scene.name+":"+PathOf(c.transform))));File.WriteAllText(Out+"layout-inspect.txt",b.ToString());}
}

