using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class PortalLeverSurvey30
{
 const string B="VenusPolishBackups/Nov30/";
 static PortalLeverSurvey30(){EditorApplication.delayCall+=Run;}
 static void Run(){if(EditorApplication.isPlayingOrWillChangePlaymode||File.Exists(B+"portal-lever-survey.txt"))return;var report=new StringBuilder();
 foreach(string path in new[]{"Assets/Scenes/Lobby.unity","Assets/Scenes/VenusInteriores/Venus_TorreCentral.unity"}){
 var scene=SceneManager.GetSceneByPath(path);bool close=!scene.isLoaded;if(close)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
 try{
 var roots=scene.GetRootGameObjects();report.AppendLine(path);
 foreach(var p in roots.SelectMany(g=>g.GetComponentsInChildren<Portal>(true))){report.AppendLine("PORTAL "+p.name+" -> "+p.nomeDaCena+" entrance="+(p.walkingEntrance?p.walkingEntrance.position.ToString():"none"));foreach(var r in p.GetComponentsInChildren<Renderer>(true)){report.AppendLine(" renderer "+r.name+" bounds="+r.bounds);foreach(var m in r.sharedMaterials)if(m){report.AppendLine(" material="+AssetDatabase.GetAssetPath(m)+" shader="+m.shader.name+" tex="+(m.mainTexture?AssetDatabase.GetAssetPath(m.mainTexture):"none")+" scale="+m.mainTextureScale+" offset="+m.mainTextureOffset);}var f=r.GetComponent<MeshFilter>();if(f&&f.sharedMesh){var uv=f.sharedMesh.uv;report.AppendLine(" mesh="+AssetDatabase.GetAssetPath(f.sharedMesh)+" vertices="+f.sharedMesh.vertexCount+" uv="+(uv.Length>0?uv.Aggregate(Vector2.Min).ToString()+" to "+uv.Aggregate(Vector2.Max).ToString():"none"));}}}
 foreach(var seq in roots.SelectMany(g=>g.GetComponentsInChildren<VenusCoreSequence19>(true))){report.AppendLine("LEVER stand="+seq.standPoint.position+" grip="+seq.grip.position+" core="+seq.core.position);foreach(var c in roots.SelectMany(g=>g.GetComponentsInChildren<Collider>(true)).Where(c=>c.enabled&&!c.isTrigger&&Vector3.Distance(c.bounds.ClosestPoint(seq.standPoint.position+Vector3.up),seq.standPoint.position+Vector3.up)<3))report.AppendLine(" COLLIDER "+c.name+" type="+c.GetType().Name+" bounds="+c.bounds+" renderer="+(c.GetComponent<Renderer>()?c.GetComponent<Renderer>().enabled.ToString():"none"));}
 }finally{if(close)EditorSceneManager.CloseScene(scene,true);}}
 File.WriteAllText(B+"portal-lever-survey.txt",report.ToString());}
}
