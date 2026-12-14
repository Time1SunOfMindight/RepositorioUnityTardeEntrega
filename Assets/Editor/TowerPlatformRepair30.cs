using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class TowerPlatformRepair30
{
 const string B="VenusPolishBackups/Nov30/";
 static TowerPlatformRepair30(){EditorApplication.delayCall+=Run;}
 static void Run(){if(EditorApplication.isPlayingOrWillChangePlaymode||File.Exists(B+"tower-platform-fixed.txt"))return;
 string path="Assets/Scenes/VenusInteriores/Venus_TorreCentral.unity";var scene=SceneManager.GetSceneByPath(path);bool close=!scene.isLoaded;if(close)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
 try{EditorSceneManager.SaveScene(scene,B+"Tower-before-platform-collider.unity",true);var platform=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).First(t=>t.name=="Plataforma do nucleo");var mesh=platform.GetComponent<MeshFilter>().sharedMesh;foreach(var c in platform.GetComponents<Collider>())UnityEngine.Object.DestroyImmediate(c);var precise=platform.gameObject.AddComponent<MeshCollider>();precise.sharedMesh=mesh;precise.convex=false;Physics.SyncTransforms();
 var seq=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<VenusCoreSequence19>(true)).Single();
 var test=new GameObject("Temporary lever approach test");SceneManager.MoveGameObjectToScene(test,scene);var cc=test.AddComponent<CharacterController>();cc.height=1.8f;cc.center=Vector3.up*.9f;cc.radius=.3f;cc.stepOffset=.35f;cc.skinWidth=.02f;cc.enabled=false;test.transform.position=new Vector3(seq.standPoint.position.x,.05f,.5f);cc.enabled=true;Physics.SyncTransforms();
 float distance;Vector3 reached;try{for(int i=0;i<100;i++){var delta=Vector3.ProjectOnPlane(seq.standPoint.position-test.transform.position,Vector3.up);if(delta.magnitude>.04f)cc.Move(Vector3.ClampMagnitude(delta,.06f)+Vector3.down*.03f);else cc.Move(Vector3.down*.03f);}reached=test.transform.position;distance=Vector3.ProjectOnPlane(reached-seq.standPoint.position,Vector3.up).magnitude;}finally{UnityEngine.Object.DestroyImmediate(test);}
 EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(B+"tower-platform-fixed.txt","Platform collider: exact mesh, top 1m. Removed oversized 10m capsule.\nLever approach distance="+distance+" reached="+reached+" target="+seq.standPoint.position+"\nPASS="+(distance<.35f));
 }finally{if(close)EditorSceneManager.CloseScene(scene,true);}}
}
