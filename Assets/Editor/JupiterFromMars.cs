#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class JupiterFromMars
{
    static JupiterFromMars() { EditorApplication.delayCall += AutoBuild; }
    static void AutoBuild() { string marker = "Logs/JupiterFromMars.run"; if (!File.Exists(marker)) return; File.Delete(marker); Build(); }
    const string SourceScene="Assets/Scenes/FaseMarte.unity", TargetScene="Assets/Scenes/FaseJupiter 1.unity", CanonicalScene="Assets/Scenes/FaseJupiter.unity", StagePrefab="Assets/02 - CENARIOS/Jupiter/Cenario jupiter.fbx";
    [MenuItem("Tools/Jupiter/Build Jupiter from Mars scene")]
    static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(SourceScene)||!AssetDatabase.LoadAssetAtPath<GameObject>(StagePrefab))throw new Exception("FaseMarte ou palco de Júpiter não encontrado.");
        Directory.CreateDirectory("Logs");
        if(File.Exists(TargetScene))File.Copy(TargetScene,"Logs/FaseJupiter-before-Mars-duplicate.unity",true);
        File.Copy(SourceScene,TargetScene,true); AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var scene=EditorSceneManager.OpenScene(TargetScene,OpenSceneMode.Single); SceneManager.SetActiveScene(scene);
        var center=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="Arena fortificada - 240 metros");
        Vector3 pos=center?center.transform.position:new Vector3(8.550951f,-25.293835f,-112.31069f);
        Quaternion rot=center?center.transform.rotation:Quaternion.identity;
        string[] remove={"Arena fortificada - 240 metros","Arena circular grande - 240 metros","Patamares internos - arena compacta"};
        foreach(var old in scene.GetRootGameObjects().Where(g=>remove.Contains(g.name)).ToArray())UnityEngine.Object.DestroyImmediate(old);
        var stage=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(StagePrefab),scene);
        stage.name="Palco principal - Júpiter (gelo e lava)"; stage.transform.SetPositionAndRotation(pos,rot); stage.transform.localScale=Vector3.one; ApplyStageMaterials(stage);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); File.Copy(TargetScene,CanonicalScene,true);
        var builds=EditorBuildSettings.scenes.ToList(); int index=builds.FindIndex(s=>s.path==CanonicalScene);
        if(index<0)builds.Add(new EditorBuildSettingsScene(CanonicalScene,true));else builds[index]=new EditorBuildSettingsScene(CanonicalScene,true); EditorBuildSettings.scenes=builds.ToArray();
        var view=SceneView.lastActiveSceneView;if(view!=null){view.pivot=pos+Vector3.up*22f;view.rotation=Quaternion.Euler(24f,0f,0f);view.size=280f;view.Repaint();}
        File.WriteAllText("Logs/Jupiter-from-Mars-report.txt","SUCCESS\nFaseMarte duplicada para FaseJupiter 1.\nArena central e patamares internos removidos.\nPalco Cenario jupiter.fbx colocado no centro original da arena.\nSerras, portão, iluminação e restante cenário Marte preservados.\nCena de build atualizada: "+CanonicalScene);
    }
    static void ApplyStageMaterials(GameObject stage)
    {
        var purple=AssetDatabase.LoadAssetAtPath<Material>("Assets/01 - ARTE E CEU/Materiais/New Material 1.mat");if(purple)Emission(purple,new Color(.48f,.055f,1f),2.4f);
        var cache=new Dictionary<Material,Material>();
        foreach(var r in stage.GetComponentsInChildren<Renderer>(true)){
            var mats=r.sharedMaterials;
            for(int i=0;i<mats.Length;i++){var src=mats[i];if(!src)continue;if(!cache.TryGetValue(src,out var mat)){
                string safe=string.Concat(src.name.Select(c=>char.IsLetterOrDigit(c)||c=='_'?c:'_'));string path="Assets/02 - CENARIOS/Jupiter/Materials/JupiterMars_"+safe+".mat";mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat){mat=new Material(src){name="JupiterMars_"+safe};AssetDatabase.CreateAsset(mat,path);}
                string n=src.name.ToLowerInvariant();if(n.Contains("cristal_de_dentro")||n.Contains("crystal_inside"))Emission(mat,new Color(.16f,.72f,1f),2.4f);else if(n.Contains("cristal")||n.Contains("crystal"))Emission(mat,new Color(.10f,.42f,.95f),1.1f);cache[src]=mat;}mats[i]=mat;}
            r.sharedMaterials=mats;if(purple&&(r.name.IndexOf("sphere",StringComparison.OrdinalIgnoreCase)>=0||r.name.IndexOf("orb",StringComparison.OrdinalIgnoreCase)>=0))r.sharedMaterial=purple;
        }
    }
    static void Emission(Material m,Color c,float intensity){if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);if(m.HasProperty("_Color"))m.SetColor("_Color",c);if(m.HasProperty("_EmissionColor"))m.SetColor("_EmissionColor",c*intensity);m.EnableKeyword("_EMISSION");EditorUtility.SetDirty(m);}
}
#endif



