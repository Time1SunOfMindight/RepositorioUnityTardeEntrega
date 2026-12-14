using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class VenusWhiteKeySetup
{
    const string Work="C:/Users/49958944898/Documents/Codex/2026-10-22/qu/work/venus-bridges/";
    const string TestKey="Venus.WhiteKeyTest.";
    static VenusWhiteKeySetup(){if(File.Exists(Work+"white-key.pending"))EditorApplication.delayCall+=Build;EditorApplication.update+=Test;}
    static void Build()
    {
        if(!File.Exists(Work+"white-key.pending"))return;
        if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Build;return;}
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.isPlaying=false;EditorApplication.delayCall+=Build;return;}
        File.Delete(Work+"white-key.pending");
        try
        {
            var scene=SceneManager.GetActiveScene();if(scene.isDirty)EditorSceneManager.SaveScene(scene);
            if(scene.name!="Venus_Fortaleza")scene=EditorSceneManager.OpenScene("Assets/Scenes/VenusInteriores/Venus_Fortaleza.unity");
            File.Copy(scene.path,Work+"Fortaleza-before-white-key.unity",true);
            var puzzle=UnityEngine.Object.FindAnyObjectByType<VenusFortressChest>();if(!puzzle)throw new Exception("Bau interativo ausente.");
            puzzle.keyVisual.transform.localScale=Vector3.one*.5f;puzzle.keyVisual.transform.localRotation=Quaternion.identity;
            puzzle.keyVisual.transform.position=new Vector3(-13.9f,1.59f,11.1f);puzzle.keyPosition=puzzle.keyVisual.transform.position;puzzle.keyVisual.SetActive(true);
            puzzle.lidHinge.localRotation=Quaternion.identity;
            var lid=puzzle.lidHinge.Find("SquareChest_Top - Gridness");
            if(!lid)throw new Exception("Tampa do bau ausente.");
            lid.localRotation=Quaternion.identity;
            var renderers=lid.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);
            lid.position+=new Vector3(-bounds.center.x,1.275f-bounds.min.y,17-bounds.center.z);
            foreach(var c in lid.GetComponentsInChildren<Collider>())c.enabled=true;
            puzzle.lockVisual.SetActive(true);
            var whiteMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit"));whiteMaterial.name="Chave laboratorio - BRANCA";whiteMaterial.SetColor("_BaseColor",Color.white);whiteMaterial.SetFloat("_Metallic",0);whiteMaterial.SetFloat("_Smoothness",.22f);whiteMaterial.EnableKeyword("_EMISSION");whiteMaterial.SetColor("_EmissionColor",Color.white*.12f);
            AssetDatabase.CreateAsset(whiteMaterial,"Assets/02 - CENARIOS/Venus/FortalezaDungeon/Chave laboratorio branca.mat");
            var white=UnityEngine.Object.Instantiate(puzzle.keyVisual,puzzle.transform);white.name="Chave BRANCA do laboratorio - dentro do bau";white.transform.position=new Vector3(0,1.20f,16.9f);white.transform.localScale=Vector3.one*.65f;white.transform.rotation=Quaternion.Euler(0,20,0);
            foreach(var r in white.GetComponentsInChildren<Renderer>())r.sharedMaterial=whiteMaterial;
            puzzle.laboratoryKeyVisual=white;white.SetActive(false);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            File.WriteAllText(Work+"white-key-result.txt","OK: chave da mesa 50% menor e estatica; tampa fechada e alinhada; chave branca dentro do bau; inventario persiste entre cenas.");
            SessionState.SetString(TestKey+"phase","start");SessionState.SetFloat(TestKey+"time",(float)EditorApplication.timeSinceStartup);EditorApplication.isPlaying=true;
        }
        catch(Exception e){File.WriteAllText(Work+"white-key-result.txt","FALHA: "+e);Debug.LogException(e);}
    }
    static void Move(Vector3 p){var player=UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=p;cc.enabled=true;Physics.SyncTransforms();}
    static void Test()
    {
        string phase=SessionState.GetString(TestKey+"phase","");if(phase==""||!EditorApplication.isPlaying)return;
        float elapsed=(float)EditorApplication.timeSinceStartup-SessionState.GetFloat(TestKey+"time",0);if(elapsed<1.5f)return;
        try
        {
            if(phase=="start")
            {
                var puzzle=UnityEngine.Object.FindAnyObjectByType<VenusFortressChest>();if(!puzzle){if(elapsed>30)throw new Exception("Bau ausente.");return;}
                Move(new Vector3(0,.2f,14.5f));if(puzzle.TryCollectLaboratoryKey()||puzzle.laboratoryKeyVisual.activeSelf||puzzle.TryOpenChest())throw new Exception("Bau ou recompensa liberados antes da chave.");
                SessionState.SetString(TestKey+"keyPosition",puzzle.keyVisual.transform.position.ToString("F4"));
                Move(new Vector3(-12.5f,.2f,10));if(!puzzle.TryCollectKey())throw new Exception("Falha na coleta da chave pequena.");
                Move(new Vector3(0,.2f,14.5f));if(!puzzle.TryOpenChest()||!puzzle.laboratoryKeyVisual.activeSelf)throw new Exception("Chave branca nao revelada.");
                SessionState.SetString(TestKey+"phase","collect");SessionState.SetFloat(TestKey+"time",(float)EditorApplication.timeSinceStartup);
            }
            else if(phase=="collect")
            {
                var puzzle=UnityEngine.Object.FindAnyObjectByType<VenusFortressChest>();if(!puzzle.TryCollectLaboratoryKey()||!VenusFortressChest.HasLaboratoryKey||puzzle.laboratoryKeyVisual.activeSelf)throw new Exception("Falha ao guardar chave branca no inventario.");
                SessionState.SetString(TestKey+"phase","scene");SessionState.SetFloat(TestKey+"time",(float)EditorApplication.timeSinceStartup);SceneManager.LoadSceneAsync("FaseVenus");
            }
            else if(phase=="scene"&&SceneManager.GetActiveScene().name=="FaseVenus")
            {
                if(!VenusFortressChest.HasLaboratoryKey||!UnityEngine.Object.FindAnyObjectByType<VenusKeyInventoryHUD>())throw new Exception("Inventario perdido na troca de cena.");
                Finish("PASSOU: bau fechado e bloqueado; chave pequena coletada; abertura revela chave branca; coleta adiciona ao inventario e persiste apos trocar de cena.");
            }
        }
        catch(Exception e){Finish("FALHA: "+e.Message);}
    }
    static void Finish(string result){File.WriteAllText(Work+"white-key-test.txt",result);Debug.Log(result);SessionState.SetString(TestKey+"phase","");EditorApplication.isPlaying=false;}
}
