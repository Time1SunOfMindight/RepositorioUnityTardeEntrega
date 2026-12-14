using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class VenusFortressPreview
{
    const string Flag="C:/Users/49958944898/Documents/Codex/2026-10-22/qu/work/venus-bridges/fortress-preview.pending";
    static VenusFortressPreview(){if(File.Exists(Flag))EditorApplication.delayCall+=Run;}
    static void Run()
    {
        if(!File.Exists(Flag))return;
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.delayCall+=Run;return;}
        File.Delete(Flag);
        var previous=SceneManager.GetActiveScene();if(previous.isDirty)EditorSceneManager.SaveScene(previous);
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/VenusInteriores/Venus_Fortaleza.unity",OpenSceneMode.Single);
        var active=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Renderer>()).ToArray();
        var missing=active.Where(r=>r.sharedMaterials.Any(m=>!m||!m.shader||m.shader.name.Contains("InternalError"))).Select(r=>r.name).ToArray();
        File.WriteAllText(Flag.Replace("fortress-preview.pending","fortress-visual-check.txt"),"Renderizadores: "+active.Length+"; materiais ausentes/incompativeis: "+missing.Length+"; "+string.Join(",",missing));
        Selection.activeGameObject=null;
        if(SceneView.lastActiveSceneView){SceneView.lastActiveSceneView.LookAt(new Vector3(0,1.5f,2),Quaternion.Euler(55,-25,0),31,true);SceneView.lastActiveSceneView.Focus();}
    }
}
