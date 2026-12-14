using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class VenusBubbleRestore
{
    const string Flag="C:/Users/49958944898/Documents/Codex/2026-10-22/qu/work/venus-bridges/restore-bubble.pending";
    const string Report="C:/Users/49958944898/Documents/Codex/2026-10-22/qu/work/venus-bridges/bubble-restore-report.txt";
    static VenusBubbleRestore(){if(File.Exists(Flag))EditorApplication.delayCall+=Run;}
    static void Run()
    {
        if(!File.Exists(Flag))return;
        if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Run;return;}
        File.Delete(Flag);
        try
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Encerre Play para restaurar a bolha.");
            var scene=SceneManager.GetActiveScene();if(scene.name!="FaseVenus")throw new InvalidOperationException("Abra FaseVenus.");
            EditorSceneManager.SaveScene(scene);
            File.Copy(scene.path,"C:/Users/49958944898/Documents/Codex/2026-10-22/qu/work/venus-bridges/FaseVenus-before-bubble.unity",true);
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/02 - CENARIOS/Venus/Materiais/Cupula ambar.mat");
            var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)).ToArray();
            var candidates=all.Where(r=>r.sharedMaterials.Contains(material)).ToArray();
            File.WriteAllText(Report,"Candidatos: "+string.Join("; ",candidates.Select(r=>r.name+" ativo="+r.gameObject.activeSelf+" limites="+BoundsOf(r))));
            if(candidates.Length!=1)throw new InvalidOperationException("Esperada uma cupula original; encontradas: "+candidates.Length);
            var bubble=candidates[0];Undo.RecordObject(bubble.gameObject,"Restaurar bolha original");Undo.RecordObject(bubble.transform,"Ajustar cupula ao mapa");
            bubble.gameObject.SetActive(true);bubble.enabled=true;
            var bounds=BoundsOf(bubble);float scale=200f/Mathf.Max(bounds.size.x,bounds.size.z);
            bubble.transform.localScale*=scale;bounds=BoundsOf(bubble);
            bubble.transform.position+=new Vector3(-bounds.center.x,5-bounds.center.y,-8-bounds.center.z);
            foreach(var collider in bubble.GetComponents<Collider>()){Undo.RecordObject(collider,"Cupula visual sem bloquear passagem");collider.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(collider);}
            bubble.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            PrefabUtility.RecordPrefabInstancePropertyModifications(bubble.gameObject);PrefabUtility.RecordPrefabInstancePropertyModifications(bubble.transform);PrefabUtility.RecordPrefabInstancePropertyModifications(bubble);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            File.AppendAllText(Report,"\nOK: bolha original restaurada; material="+material.name+"; limites="+BoundsOf(bubble)+"; alpha="+material.GetColor("_BaseColor").a);
            Debug.Log("Bolha original de Venus restaurada e ajustada para envolver as plataformas.");
        }
        catch(Exception error){File.AppendAllText(Report,"\nFALHA: "+error);Debug.LogException(error);}
    }
    static Bounds BoundsOf(MeshRenderer r)
    {
        var mesh=r.GetComponent<MeshFilter>().sharedMesh.bounds;var b=new Bounds(r.transform.TransformPoint(mesh.center),Vector3.zero);
        for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)b.Encapsulate(r.transform.TransformPoint(mesh.center+Vector3.Scale(mesh.extents,new Vector3(x,y,z))));return b;
    }
}
