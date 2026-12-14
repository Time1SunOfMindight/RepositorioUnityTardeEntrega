using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class JupiterSurfacePolish {
 const string Folder="Assets/02 - CENARIOS/Jupiter/Surfaces";
 static double ready;
 static JupiterSurfacePolish(){ready=EditorApplication.timeSinceStartup+4;EditorApplication.update+=Poll;}
 static void Poll(){if(!File.Exists("Logs/Jupiter.texture")||EditorApplication.timeSinceStartup<ready||EditorApplication.isCompiling||EditorApplication.isUpdating)return;if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}File.Delete("Logs/Jupiter.texture");try{Build();}catch(Exception e){File.WriteAllText("Logs/Jupiter-textures.txt",e.ToString());Debug.LogException(e);}}
 static float Noise(float u,float v,int seed){
  float Sample(float x,float y)=>Mathf.PerlinNoise(x+seed*7.17f,y+seed*3.71f);
  float Tile(float f){float a=Sample(u*f,v*f),b=Sample((u-1)*f,v*f),c=Sample(u*f,(v-1)*f),d=Sample((u-1)*f,(v-1)*f);return Mathf.Lerp(Mathf.Lerp(a,b,u),Mathf.Lerp(c,d,u),v);}
  return Tile(7)*.5f+Tile(23)*.3f+Tile(83)*.2f;
 }
 static Texture2D Texture(string kind,int seed){
  const int size=512;var tex=new Texture2D(size,size,TextureFormat.RGB24,false);var pixels=new Color[size*size];var heights=new float[size*size];
  for(int y=0;y<size;y++)for(int x=0;x<size;x++){
   float u=(float)x/size,v=(float)y/size,n=Noise(u,v,seed),fine=Noise(u*1f,v*1f,seed+20);float value;
   if(kind=="Neve")value=.91f+n*.15f;
   else if(kind=="Pedra")value=.72f+n*.45f-.11f*Mathf.Pow(.5f+.5f*Mathf.Sin(v*Mathf.PI*24+Noise(u,v,seed+1)*9),18);
   else if(kind=="Basalto")value=.69f+n*.48f;
   else value=.65f+n*.6f+fine*.08f;
   pixels[y*size+x]=new Color(value,value*(kind=="Terra"?.98f:1),value*(kind=="Terra"?.94f:1),1);heights[y*size+x]=n;
  }
  tex.SetPixels(pixels);tex.Apply();string path=Folder+"/"+kind+".png";File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);
  var normal=new Texture2D(size,size,TextureFormat.RGB24,false);
  for(int y=0;y<size;y++)for(int x=0;x<size;x++){
   float dx=(heights[y*size+(x+1)%size]-heights[y*size+(x+size-1)%size])*2;
   float dy=(heights[((y+1)%size)*size+x]-heights[((y+size-1)%size)*size+x])*2;
   var n=new Vector3(-dx,-dy,1).normalized;pixels[y*size+x]=new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f);
  }
  normal.SetPixels(pixels);normal.Apply();File.WriteAllBytes(Folder+"/"+kind+"Normal.png",normal.EncodeToPNG());UnityEngine.Object.DestroyImmediate(normal);
  AssetDatabase.ImportAsset(path);AssetDatabase.ImportAsset(Folder+"/"+kind+"Normal.png");
  var importer=(TextureImporter)AssetImporter.GetAtPath(Folder+"/"+kind+"Normal.png");importer.textureType=TextureImporterType.NormalMap;importer.wrapMode=TextureWrapMode.Repeat;importer.SaveAndReimport();
  var colorImporter=(TextureImporter)AssetImporter.GetAtPath(path);colorImporter.wrapMode=TextureWrapMode.Repeat;colorImporter.anisoLevel=8;colorImporter.SaveAndReimport();
  return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
 }
 static void Build(){
  var scene=SceneManager.GetSceneByPath("Assets/Scenes/FaseJupiter.unity");if(!scene.IsValid()||!scene.isLoaded)scene=EditorSceneManager.OpenScene("Assets/Scenes/FaseJupiter.unity");SceneManager.SetActiveScene(scene);
  EditorSceneManager.SaveScene(scene,"Logs/FaseJupiter-before-textures.unity",true);
  Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
  var textures=new Dictionary<string,Texture2D>();int seed=1;foreach(string kind in new[]{"Terra","Pedra","Neve","Basalto"})textures[kind]=Texture(kind,seed++);
  int count=0;
  foreach(var id in AssetDatabase.FindAssets("t:Material",new[]{"Assets/02 - CENARIOS/Jupiter/Materials"})){
   var m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id));string name=m.name;string kind=null;
   if(name=="Jupiter_lambert2")kind="Terra";
   else if(name=="Jupiter_lambert3"||name=="Jupiter_lambert4"||name=="Jupiter_blinn9"||name=="Jupiter_stone"||name=="Jupiter_wood")kind="Pedra";
   else if(name.StartsWith("Jupiter_blinn")&&name!="Jupiter_blinn10")kind=m.GetColor("_BaseColor").grayscale>.7f?"Neve":"Basalto";
   if(kind==null)continue;
   m.SetTexture("_BaseMap",textures[kind]);m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/"+kind+"Normal.png"));m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",kind=="Neve"?.18f:.55f);m.SetFloat("_Smoothness",kind=="Neve"?.23f:.12f);m.SetFloat("_Metallic",0);m.SetTextureScale("_BaseMap",Vector2.one);EditorUtility.SetDirty(m);count++;
  }
  var model=scene.GetRootGameObjects().First(g=>g.name=="Cenário de Júpiter");
  foreach(var filter in model.GetComponentsInChildren<MeshFilter>(true)){
   if(!(filter.name=="pCube1"||filter.name=="pCube5"||filter.name=="pCube6"||filter.name=="pCube7"||filter.name.StartsWith("temple")))continue;
   var source=filter.sharedMesh;var vertices=source.vertices;var normals=source.normals;var vv=new List<Vector3>();var nn=new List<Vector3>();var uv=new List<Vector2>();var sub=new List<int[]>();
   for(int s=0;s<source.subMeshCount;s++){
    var indices=source.GetTriangles(s);var output=new int[indices.Length];
    for(int i=0;i<indices.Length;i+=3){
     Vector3 a=filter.transform.TransformPoint(vertices[indices[i]]),b=filter.transform.TransformPoint(vertices[indices[i+1]]),c=filter.transform.TransformPoint(vertices[indices[i+2]]);var normal=Vector3.Cross(b-a,c-a).normalized;normal=new Vector3(Mathf.Abs(normal.x),Mathf.Abs(normal.y),Mathf.Abs(normal.z));
     for(int k=0;k<3;k++){int idx=indices[i+k];var world=filter.transform.TransformPoint(vertices[idx]);output[i+k]=vv.Count;vv.Add(vertices[idx]);nn.Add(normals.Length==vertices.Length?normals[idx]:Vector3.up);uv.Add(normal.y>=normal.x&&normal.y>=normal.z?new Vector2(world.x,world.z)/5f:normal.x>normal.z?new Vector2(world.z,world.y)/5f:new Vector2(world.x,world.y)/5f);}
    }sub.Add(output);
   }
   var mesh=new Mesh();mesh.name=filter.name+" / UV textura";mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.SetVertices(vv);mesh.SetNormals(nn);mesh.SetUVs(0,uv);mesh.subMeshCount=sub.Count;for(int s=0;s<sub.Count;s++)mesh.SetTriangles(sub[s],s);mesh.RecalculateBounds();mesh.RecalculateTangents();
   AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+filter.name+".asset"));filter.sharedMesh=mesh;
   var collider=filter.GetComponent<MeshCollider>();if(collider!=null)collider.sharedMesh=mesh;
  }
  foreach(var sun in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Light>()).Where(l=>l.type==LightType.Directional)){sun.color=new Color(1,.96f,.89f);sun.intensity=1.15f;sun.transform.rotation=Quaternion.Euler(48,-32,0);sun.shadowStrength=.72f;sun.shadowBias=.03f;}
  RenderSettings.ambientSkyColor=new Color(.68f,.74f,.83f);RenderSettings.ambientEquatorColor=new Color(.53f,.51f,.49f);RenderSettings.ambientGroundColor=new Color(.32f,.28f,.24f);
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  File.WriteAllText("Logs/Jupiter-textures.txt","SUCCESS: "+count+" materiais com texturas e relevo; UVs em escala uniforme; colisões preservadas.");
  File.WriteAllText("Logs/Jupiter.visual","preview");
 }
}
