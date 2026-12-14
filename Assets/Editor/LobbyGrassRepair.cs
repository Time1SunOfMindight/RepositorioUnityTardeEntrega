using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class LobbyGrassRepair {
 const string Out="C:/Users/49958944898/Documents/Codex/2026-11-13/referenced-chatgpt-conversation-this-is-an/work/";
 static double ready;
 static LobbyGrassRepair(){ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Tick;}
 static void Tick(){if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<ready)return;if(File.Exists(Out+"grass-repair.request")){File.Delete(Out+"grass-repair.request");try{Repair();}catch(Exception e){File.WriteAllText(Out+"grass-repair.txt",e.ToString());Debug.LogException(e);}return;}if(!File.Exists(Out+"grass-inspect.request"))return;File.Delete(Out+"grass-inspect.request");try{Inspect();}catch(Exception e){File.WriteAllText(Out+"grass-inspect.txt",e.ToString());}}
 static void Repair(){
  var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/Lobby.unity")throw new Exception("Abra o Lobby.");EditorSceneManager.SaveScene(scene,Out+"Lobby-before-wind-grass-repair.unity",true);
  var roots=scene.GetRootGameObjects();var terrain=Terrain.activeTerrains.Single(t=>t.gameObject.scene==scene);var original=AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/02 - CENARIOS/Lobby/Estilo Low Poly/Lobby - praça central.asset");string asset="Assets/02 - CENARIOS/LobbyPolish/Grama de vento corrigida - final.asset";var data=AssetDatabase.LoadAssetAtPath<TerrainData>(asset);if(data==original)throw new Exception("Grama já aplicada.");if(data)AssetDatabase.DeleteAsset(asset);data=UnityEngine.Object.Instantiate(original);data.name="Lobby - grama de vento sem invasão dos portais";AssetDatabase.CreateAsset(data,asset);
  Vector3 center=roots.First(g=>g.name=="Praça / medalhão solar de nascimento").transform.position;center.y=0;var portalPositions=roots.Where(g=>new[]{"PortalVenus","PortalTerra","PortalMarte","PortalJupiter","PortalUrano","PortalBoss"}.Contains(g.name)).Select(g=>g.transform.position).ToArray();
  var pathRoot=roots.Single(g=>g.name=="Lobby / plataformas de pedra e caminho único");var stonePositions=pathRoot.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("Pedra apoiada")).Select(r=>r.bounds.center).ToArray();
  Vector3 origin=terrain.GetPosition();float cellX=data.size.x/data.detailWidth,cellZ=data.size.z/data.detailHeight;int x0=Mathf.Clamp(Mathf.FloorToInt((center.x-75-origin.x)/cellX),0,data.detailWidth-1),z0=Mathf.Clamp(Mathf.FloorToInt((center.z-85-origin.z)/cellZ),0,data.detailHeight-1);int x1=Mathf.Clamp(Mathf.CeilToInt((center.x+75-origin.x)/cellX),0,data.detailWidth),z1=Mathf.Clamp(Mathf.CeilToInt((center.z+85-origin.z)/cellZ),0,data.detailHeight);int width=x1-x0,height=z1-z0;
  int cleared=0,filled=0,checkedMasks=0;
  Func<Vector3,bool> blocked=p=>portalPositions.Any(q=>FlatDistance(p,q)<6.75f)||FlatDistance(p,center)<8.15f||stonePositions.Any(q=>FlatDistance(p,q)<1.10f);
  for(int layer=0;layer<data.detailPrototypes.Length;layer++){
   var map=data.GetDetailLayer(0,0,data.detailWidth,data.detailHeight,layer);File.WriteAllText(Out+"grass-map-dimensions.txt","requested="+width+","+height+" actual="+map.GetLength(0)+","+map.GetLength(1));bool xFirst=map.GetLength(0)==width&&map.GetLength(1)==height;var nonzero=map.Cast<int>().Where(n=>n>0).OrderBy(n=>n).ToArray();int density=nonzero.Length>0?nonzero[nonzero.Length/2]:204;
   for(int z=0;z<height;z++)for(int x=0;x<width;x++){
    var p=origin+new Vector3((x+x0+.5f)*cellX,0,(z+z0+.5f)*cellZ);
    if(blocked(p)){if(map[z+z0,x+x0]>0)cleared++;map[z+z0,x+x0]=0;checkedMasks++;}
    else{float a=(p.x-center.x)/60,b=(p.z-center.z)/70;if(map[z+z0,x+x0]==0&&a*a+b*b<1){map[z+z0,x+x0]=density;filled++;}}
   }
   data.SetDetailLayer(0,0,layer,map);
   var verify=data.GetDetailLayer(0,0,data.detailWidth,data.detailHeight,layer);for(int z=0;z<height;z++)for(int x=0;x<width;x++){var p=origin+new Vector3((x+x0+.5f)*cellX,0,(z+z0+.5f)*cellZ);if(blocked(p)&&verify[z+z0,x+x0]!=0)throw new Exception("Grama permaneceu em área de piso.");}
  }
  Undo.RecordObject(terrain,"Corrigir grama animada do Lobby");terrain.terrainData=data;var collider=terrain.GetComponent<TerrainCollider>();if(collider){Undo.RecordObject(collider,"Manter o terreno e a colisão juntos");collider.terrainData=data;}terrain.Flush();EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  var mars=roots.Single(g=>g.name=="PortalMarte").transform.position;Preview(mars+(center-mars).normalized*12+Vector3.up*5,mars+Vector3.up*1.6f,"grass-clean-portal.png");Preview(center+new Vector3(8,17,-22),center+new Vector3(0,0,4),"grass-filled-lobby.png");
  File.WriteAllText(Out+"grass-repair.txt","SUCCESS\n"+cleared+" células de grama limpas sobre pisos e caminhos.\n"+filled+" células vazias preenchidas com a grama animada existente.\n"+checkedMasks+" células de exclusão verificadas sem grama.\nVento preservado: "+data.wavingGrassAmount+","+data.wavingGrassSpeed+","+data.wavingGrassStrength+"\nDados originais do terreno preservados.");SceneView.RepaintAll();
 }
 static float FlatDistance(Vector3 a,Vector3 b){return new Vector2(a.x-b.x,a.z-b.z).magnitude;}
 static void Preview(Vector3 pos,Vector3 target,string name){var g=new GameObject("Prévia temporária / grama corrigida");var cam=g.AddComponent<Camera>();cam.transform.position=pos;cam.transform.LookAt(target);cam.fieldOfView=57;cam.farClipPlane=1500;cam.clearFlags=CameraClearFlags.Skybox;var cameraData=g.AddComponent<UniversalAdditionalCameraData>();cameraData.requiresDepthTexture=true;cameraData.renderPostProcessing=true;var rt=new RenderTexture(1400,1100,24);var previous=RenderTexture.active;try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var image=new Texture2D(1400,1100,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1400,1100),0,0);image.Apply();File.WriteAllBytes(Out+name,image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);}finally{RenderTexture.active=previous;cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(g);}}
 static void Inspect(){var scene=SceneManager.GetActiveScene();var b=new StringBuilder();foreach(var t in Terrain.activeTerrains.Where(t=>t.gameObject.scene==scene)){var d=t.terrainData;b.AppendLine("TERRAIN "+t.name+" pos="+t.GetPosition()+" scale="+t.transform.lossyScale+" size="+d.size+" data="+AssetDatabase.GetAssetPath(d)+" resolution="+d.detailWidth+"x"+d.detailHeight+" density="+t.detailObjectDensity+" wind="+d.wavingGrassAmount+","+d.wavingGrassSpeed+","+d.wavingGrassStrength);var pos=new Vector3(-117.9f,0,351.78f)-t.GetPosition();int cx=Mathf.Clamp((int)(pos.x/d.size.x*d.detailWidth),0,d.detailWidth-1),cz=Mathf.Clamp((int)(pos.z/d.size.z*d.detailHeight),0,d.detailHeight-1);for(int i=0;i<d.detailPrototypes.Length;i++){var p=d.detailPrototypes[i];b.AppendLine("LAYER "+i+" prefab="+AssetDatabase.GetAssetPath(p.prototype)+" tex="+AssetDatabase.GetAssetPath(p.prototypeTexture)+" mode="+p.renderMode+" width="+p.minWidth+"-"+p.maxWidth+" height="+p.minHeight+"-"+p.maxHeight);int startX=Mathf.Max(0,cx-120),startZ=Mathf.Max(0,cz-120),w=Mathf.Min(240,d.detailWidth-startX),h=Mathf.Min(240,d.detailHeight-startZ);var values=d.GetDetailLayer(startX,startZ,w,h,i);var all=values.Cast<int>().ToArray();b.AppendLine("DENSITIES "+string.Join(" ",all.GroupBy(n=>n).OrderBy(g=>g.Key).Select(g=>g.Key+":"+g.Count())));}}
 foreach(var r in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Renderer>(true)).Where(r=>r.name.IndexOf("grama",StringComparison.OrdinalIgnoreCase)>=0||r.name.IndexOf("grass",StringComparison.OrdinalIgnoreCase)>=0))b.AppendLine("GRASS OBJECT "+r.name+" p="+r.transform.position+" bounds="+r.bounds+" mats="+string.Join("|",r.sharedMaterials.Select(m=>m?m.shader.name:"null")));
 File.WriteAllText(Out+"grass-inspect.txt",b.ToString());}
}



