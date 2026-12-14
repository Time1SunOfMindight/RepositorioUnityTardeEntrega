using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class VenusAssetColors
{
    const string Work="C:/Users/49958944898/Documents/Codex/2026-10-22/qu/work/venus-bridges/";
    const string Pack="Assets/Gridness Studios/Elementary Dungeon Pack Lite";
    const string Target="Assets/Scenes/VenusInteriores/Venus_Fortaleza.unity";
    static VenusAssetColors(){if(File.Exists(Work+"asset-colors.pending"))EditorApplication.delayCall+=Run;}
    static void Run()
    {
        if(!File.Exists(Work+"asset-colors.pending"))return;
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.delayCall+=Run;return;}
        File.Delete(Work+"asset-colors.pending");
        try
        {
            var previous=SceneManager.GetActiveScene();if(previous.isDirty)EditorSceneManager.SaveScene(previous);
            File.Copy(Target,Work+"Venus_Fortaleza-before-original-colors.unity",true);
            var scene=previous.path==Target?previous:EditorSceneManager.OpenScene(Target,OpenSceneMode.Single);
            var demo=EditorSceneManager.OpenScene(Pack+"/Demo Scene/DungeonLiteScene-FPS.unity",OpenSceneMode.Additive);
            SceneManager.SetActiveScene(demo);
            var ambient=RenderSettings.ambientLight;var sky=RenderSettings.ambientSkyColor;var equator=RenderSettings.ambientEquatorColor;var ground=RenderSettings.ambientGroundColor;var ambientMode=RenderSettings.ambientMode;float ambientIntensity=RenderSettings.ambientIntensity;
            bool fog=RenderSettings.fog;var fogColor=RenderSettings.fogColor;float fogDensity=RenderSettings.fogDensity;var fogMode=RenderSettings.fogMode;
            var demoSun=demo.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Light>()).Single(l=>l.type==LightType.Directional);
            Color sunColor=demoSun.color;float sunIntensity=demoSun.intensity;Quaternion sunRotation=demoSun.transform.rotation;
            EditorSceneManager.CloseScene(demo,true);SceneManager.SetActiveScene(scene);
            RenderSettings.ambientMode=ambientMode;RenderSettings.ambientLight=ambient;RenderSettings.ambientSkyColor=sky;RenderSettings.ambientEquatorColor=equator;RenderSettings.ambientGroundColor=ground;RenderSettings.ambientIntensity=ambientIntensity;
            RenderSettings.fog=fog;RenderSettings.fogColor=fogColor;RenderSettings.fogDensity=fogDensity;RenderSettings.fogMode=fogMode;
            var sun=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Light>()).First(l=>l.type==LightType.Directional);
            sun.color=sunColor;sun.intensity=sunIntensity;sun.transform.rotation=sunRotation;sun.useColorTemperature=false;RenderSettings.sun=sun;
            foreach(var lamp in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Light>()).Where(l=>l.name=="Luz quente da tocha"))lamp.enabled=false;
            int materials=0;
            foreach(var source in AssetDatabase.FindAssets("t:Material",new[]{Pack+"/Materials"}).Select(g=>AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))))
            {
                string path="Assets/02 - CENARIOS/Venus/FortalezaDungeon/"+source.name+" - URP.mat";var converted=AssetDatabase.LoadAssetAtPath<Material>(path);if(!converted)continue;
                converted.SetTexture("_BaseMap",source.GetTexture("_MainTex"));converted.SetTextureScale("_BaseMap",source.GetTextureScale("_MainTex"));converted.SetTextureOffset("_BaseMap",source.GetTextureOffset("_MainTex"));
                converted.SetColor("_BaseColor",source.HasProperty("_Color")?source.GetColor("_Color"):Color.white);
                converted.SetFloat("_Smoothness",source.HasProperty("_Glossiness")?source.GetFloat("_Glossiness"):0);converted.SetFloat("_Metallic",source.HasProperty("_Metallic")?source.GetFloat("_Metallic"):0);
                converted.DisableKeyword("_EMISSION");EditorUtility.SetDirty(converted);materials++;
            }
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject=null;if(SceneView.lastActiveSceneView){SceneView.lastActiveSceneView.LookAt(new Vector3(0,2,2),Quaternion.Euler(55,-25,0),31,true);SceneView.lastActiveSceneView.Focus();}
            File.WriteAllText(Work+"asset-colors-result.txt","OK: "+materials+" materiais com texturas, cores e brilho originais; iluminacao ambiente, luz principal e neblina copiadas da demo do pacote. Luzes extras de tonalizacao desativadas.");
            Debug.Log("Cores originais Gridness aplicadas e iluminacao da demonstracao restaurada.");
        }
        catch(System.Exception error){File.WriteAllText(Work+"asset-colors-result.txt","FALHA: "+error);Debug.LogException(error);}
    }
}
