using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// Only static scenery is exported. Never activate a campaign scene during the finale.
internal static class EclipseScenery
{
    const string Folder="Assets/Resources/FinalEclipse/";
    static readonly string[] Scenes={"FaseVenus","TerraCorrigida","Jupiter_Arena","FaseMarte"};

    [MenuItem("Tools/Eclipse/Recriar vistas dos reinos")]
    static void Rebuild(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        foreach(string scene in Scenes)Bake(scene,Folder+"Vista"+scene+".prefab");
    }
    static void Bake(string name,string target){
        var scene=EditorSceneManager.OpenPreviewScene("Assets/Scenes/"+name+".unity");
        try{
            var roots=scene.GetRootGameObjects();
            var root=new GameObject("Vista"+name);
            SceneManager.MoveGameObjectToScene(root,scene);
            var nodes=new Dictionary<Transform,Transform>();
            Transform CopyPath(Transform t){
                if(!t)return root.transform;
                if(nodes.TryGetValue(t,out var existing))return existing;
                var parent=CopyPath(t.parent);
                var node=new GameObject(t.name).transform;
                SceneManager.MoveGameObjectToScene(node.gameObject,scene);
                node.SetParent(parent,false);
                node.localPosition=t.localPosition;
                node.localRotation=t.localRotation;
                node.localScale=t.localScale;
                nodes.Add(t,node);
                return node;
            }
            int count=0;
            foreach(var obj in roots)
            foreach(var src in obj.GetComponentsInChildren<MeshRenderer>(true)){
                if(!src.enabled||!src.gameObject.activeInHierarchy||src.GetComponentInParent<Canvas>()||
                    src.GetComponentInParent<CharacterController>()||src.GetComponentInParent<LODGroup>() is LODGroup lod &&
                    lod.lodCount>0 && Array.IndexOf(lod.GetLODs()[0].renderers,src)<0)continue;
                var filter=src.GetComponent<MeshFilter>();
                if(!filter||!filter.sharedMesh||!src.sharedMaterial||!EditorUtility.IsPersistent(filter.sharedMesh))continue;
                var dest=CopyPath(src.transform).gameObject;
                dest.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
                var r=dest.AddComponent<MeshRenderer>();
                r.sharedMaterials=src.sharedMaterials;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                r.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
                count++;
            }
            if(count<10)throw new InvalidOperationException("Poucos elementos em "+name);
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root,target,out bool saved);
            if(!saved)throw new IOException(target);
            Debug.Log("Eclipse: "+name+" preparado com "+count+" elementos.");
        }catch(Exception e){Debug.LogException(e);}
        finally{EditorSceneManager.ClosePreviewScene(scene);}
    }
}
