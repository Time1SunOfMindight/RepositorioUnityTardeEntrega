using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class VenusChestSeal
{
    const string Work="C:/Users/49958944898/Documents/Codex/2026-10-22/qu/work/venus-bridges/";
    static VenusChestSeal(){if(File.Exists(Work+"chest-seal.pending"))EditorApplication.delayCall+=Run;}
    static void Run()
    {
        if(!File.Exists(Work+"chest-seal.pending"))return;
        if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Run;return;}
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.isPlaying=false;EditorApplication.delayCall+=Run;return;}
        File.Delete(Work+"chest-seal.pending");
        try
        {
            var scene=SceneManager.GetActiveScene();if(scene.isDirty)EditorSceneManager.SaveScene(scene);
            if(scene.name!="Venus_Fortaleza")scene=EditorSceneManager.OpenScene("Assets/Scenes/VenusInteriores/Venus_Fortaleza.unity");
            var chest=UnityEngine.Object.FindAnyObjectByType<VenusFortressChest>();
            chest.lidHinge.localRotation=Quaternion.identity;
            var lid=chest.lidHinge.GetComponentsInChildren<Renderer>();var bounds=lid[0].bounds;foreach(var r in lid.Skip(1))bounds.Encapsulate(r.bounds);
            // The imported body has a recessed front rim: seat the cover into
            // that rim instead of aligning it to the body's highest corners.
            chest.lidHinge.position+=Vector3.up*(.94f-bounds.min.y);
            chest.lockVisual.SetActive(true);
            if(chest.laboratoryKeyVisual){chest.laboratoryKeyVisual.transform.position=new Vector3(0,.84f,16.9f);chest.laboratoryKeyVisual.SetActive(false);}
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject=chest.gameObject;
            if(SceneView.lastActiveSceneView){SceneView.lastActiveSceneView.LookAt(new Vector3(0,1,17),Quaternion.Euler(12,0,0),4,false);SceneView.lastActiveSceneView.Focus();}
            File.WriteAllText(Work+"chest-seal-result.txt","OK: tampa encaixada no aro rebaixado do bau (base em 0.94 m), fechadura ativa, chave branca escondida no interior.");
        }
        catch(System.Exception e){File.WriteAllText(Work+"chest-seal-result.txt","FALHA: "+e);Debug.LogException(e);}
    }
}
