using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CorePhysicalCollision30
{
    const string B="VenusPolishBackups/Nov30/";
    static CorePhysicalCollision30(){if(File.Exists(B+"core-collision.request"))EditorApplication.delayCall+=Apply;}
    static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||File.Exists(B+"core-collision-complete.txt"))return;
        string path="Assets/Scenes/VenusInteriores/Venus_TorreCentral.unity";
        var scene=SceneManager.GetSceneByPath(path);bool close=!scene.isLoaded;
        if(close)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
        try
        {
            EditorSceneManager.SaveScene(scene,B+"Tower-before-physical-barriers.unity",true);
            var roots=scene.GetRootGameObjects();var report=new StringBuilder();
            foreach(var filter in roots.SelectMany(g=>g.GetComponentsInChildren<MeshFilter>(true)))
            {
                if(filter.name!="Nucleo da torre"&&!filter.name.Contains("contencao"))continue;
                if(!filter.sharedMesh||!filter.GetComponent<Renderer>())continue;
                foreach(var c in filter.GetComponents<Collider>())UnityEngine.Object.DestroyImmediate(c);
                var collider=filter.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=filter.sharedMesh;collider.convex=false;
                report.AppendLine("Solid collision: "+filter.name);
            }
            var seq=roots.SelectMany(g=>g.GetComponentsInChildren<VenusCoreSequence19>(true)).Single();
            foreach(var c in seq.GetComponentsInChildren<Collider>())if(!c.transform.IsChildOf(seq.leverPivot))c.enabled=true;
            Physics.SyncTransforms();
            var g=new GameObject("Temporary physical access verification");SceneManager.MoveGameObjectToScene(g,scene);
            var cc=g.AddComponent<CharacterController>();cc.height=1.8f;cc.center=Vector3.up*.9f;cc.radius=.3f;cc.stepOffset=.35f;cc.skinWidth=.02f;
            cc.enabled=false;g.transform.position=new Vector3(seq.standPoint.position.x,.05f,.5f);cc.enabled=true;Physics.SyncTransforms();
            float approach;Vector3 blocked;
            try{
                for(int i=0;i<100;i++){var delta=Vector3.ProjectOnPlane(seq.standPoint.position-g.transform.position,Vector3.up);cc.Move(Vector3.ClampMagnitude(delta,.06f)+Vector3.down*.03f);}
                approach=Vector3.ProjectOnPlane(g.transform.position-seq.standPoint.position,Vector3.up).magnitude;
                for(int i=0;i<40;i++)cc.Move(Vector3.forward*.05f+Vector3.down*.03f);
                blocked=g.transform.position;
            }finally{UnityEngine.Object.DestroyImmediate(g);}
            report.AppendLine("Lever accessible="+(approach<.35f)+" distance="+approach);
            report.AppendLine("Lever column blocks passage="+(blocked.z<seq.grip.position.z)+" stopped="+blocked);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            File.WriteAllText(B+"core-collision-complete.txt",report.ToString());
        }finally{if(close)EditorSceneManager.CloseScene(scene,true);}
    }
}
