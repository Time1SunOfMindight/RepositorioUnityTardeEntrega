using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class VenusFortressKeySetup
{
    const string Work="C:/Users/49958944898/Documents/Codex/2026-10-22/qu/work/venus-bridges/";
    const string State="Venus.ChestTest.";
    static VenusFortressKeySetup(){if(File.Exists(Work+"fortress-key.pending"))EditorApplication.delayCall+=Build;EditorApplication.update+=Test;}
    static void Build()
    {
        if(!File.Exists(Work+"fortress-key.pending"))return;
        if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Build;return;}
        File.Delete(Work+"fortress-key.pending");
        try
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Editor em Play.");
            var scene=SceneManager.GetActiveScene();if(scene.isDirty)EditorSceneManager.SaveScene(scene);
            if(scene.name!="Venus_Fortaleza")scene=EditorSceneManager.OpenScene("Assets/Scenes/VenusInteriores/Venus_Fortaleza.unity");
            if(UnityEngine.Object.FindAnyObjectByType<VenusFortressChest>())throw new InvalidOperationException("Chave ja configurada.");
            var dungeon=scene.GetRootGameObjects().Single(g=>g.name=="Fortaleza - Dungeon Gridness").transform;
            var table=dungeon.Find("Table.003 - Gridness");var lid=dungeon.Find("SquareChest_Top - Gridness");var chest=dungeon.Find("SquareChest_Bottom - Gridness");
            if(!table||!lid||!chest)throw new InvalidOperationException("Mesa ou bau nao encontrado.");
            var puzzle=new GameObject("Fortaleza - Chave da mesa e bau");var controller=puzzle.AddComponent<VenusFortressChest>();
            var gold=new Material(Shader.Find("Universal Render Pipeline/Lit"));gold.name="Chave do bau - dourado";gold.SetColor("_BaseColor",new Color(1,.66f,.10f));gold.SetFloat("_Metallic",.65f);gold.SetFloat("_Smoothness",.4f);gold.EnableKeyword("_EMISSION");gold.SetColor("_EmissionColor",new Color(.36f,.17f,.015f));
            const string folder="Assets/02 - CENARIOS/Venus/FortalezaDungeon";AssetDatabase.CreateAsset(gold,folder+"/Chave do bau.mat");
            var key=new GameObject("Chave do bau - sobre a mesa dos livros");key.transform.SetParent(puzzle.transform,false);key.transform.position=new Vector3(-14.5f,1.82f,11.3f);
            // A golden ring and toothed shaft make the collectible readable from third person.
            for(int i=0;i<16;i++)
            {
                float angle=i*Mathf.PI*2/16;var segment=Cube(key.transform,"Anel da chave",new Vector3(-.24f+Mathf.Cos(angle)*.21f,0,Mathf.Sin(angle)*.21f),new Vector3(.10f,.07f,.065f),gold);segment.transform.localRotation=Quaternion.Euler(0,-angle*Mathf.Rad2Deg+90,0);
            }
            Cube(key.transform,"Haste",new Vector3(.14f,0,0),new Vector3(.6f,.075f,.075f),gold);
            Cube(key.transform,"Dente",new Vector3(.27f,0,-.075f),new Vector3(.085f,.075f,.2f),gold);
            Cube(key.transform,"Dente",new Vector3(.42f,0,-.075f),new Vector3(.085f,.075f,.2f),gold);
            var hinge=new GameObject("Dobradica da tampa do bau").transform;hinge.SetParent(puzzle.transform,false);hinge.position=new Vector3(0,1.30f,17.95f);lid.SetParent(hinge,true);
            foreach(var transform in lid.GetComponentsInChildren<Transform>())GameObjectUtility.SetStaticEditorFlags(transform.gameObject,0);
            var padlock=Cube(puzzle.transform,"Fechadura do bau",new Vector3(0,.92f,16.01f),new Vector3(.34f,.42f,.10f),gold);
            controller.keyVisual=key;controller.lockVisual=padlock;controller.lidHinge=hinge;controller.keyPosition=key.transform.position;controller.chestPosition=new Vector3(0,.7f,17);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            File.WriteAllText(Work+"fortress-key-result.txt","OK: chave sobre mesa dos livros; bau com fechadura e tampa articulada. Sem alteracoes ao laboratorio.");
            SessionState.SetString(State+"phase","start");SessionState.SetFloat(State+"time",(float)EditorApplication.timeSinceStartup);EditorApplication.isPlaying=true;
        }
        catch(Exception e){File.WriteAllText(Work+"fortress-key-result.txt","FALHA: "+e);Debug.LogException(e);}
    }
    static GameObject Cube(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
    {var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=position;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=material;UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());return g;}
    static void Test()
    {
        string phase=SessionState.GetString(State+"phase","");if(phase==""||!EditorApplication.isPlaying)return;
        float elapsed=(float)EditorApplication.timeSinceStartup-SessionState.GetFloat(State+"time",0);if(elapsed<2)return;
        try
        {
            var puzzle=UnityEngine.Object.FindAnyObjectByType<VenusFortressChest>();if(!puzzle){if(elapsed>35)throw new Exception("Puzzle ausente.");return;}
            if(phase=="start")
            {
                Move(new Vector3(0,.2f,14.5f));if(puzzle.TryOpenChest()||VenusFortressChest.ChestOpened)throw new Exception("Bau abriu sem chave.");
                if(puzzle.TryCollectKey())throw new Exception("Chave coletada de longe.");
                Move(new Vector3(-12.6f,.2f,10));if(!puzzle.TryCollectKey()||puzzle.keyVisual.activeSelf)throw new Exception("Falha ao coletar chave.");
                Move(new Vector3(0,.2f,14.5f));if(!puzzle.TryOpenChest())throw new Exception("Bau nao abriu com chave.");
                SessionState.SetString(State+"phase","animate");SessionState.SetFloat(State+"time",(float)EditorApplication.timeSinceStartup);
            }
            else
            {
                if(!VenusFortressChest.ChestOpened||puzzle.lockVisual.activeSelf||Quaternion.Angle(puzzle.lidHinge.localRotation,Quaternion.Euler(105,0,0))>2)throw new Exception("Tampa nao terminou de abrir.");
                Finish("PASSOU: bau bloqueado sem chave, coleta exige proximidade, chave coletada, fechadura removida e tampa aberta.");
            }
        }
        catch(Exception e){Finish("FALHA: "+e.Message);}
    }
    static void Move(Vector3 pos){var p=UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();var c=p.GetComponent<CharacterController>();c.enabled=false;p.transform.position=pos;c.enabled=true;Physics.SyncTransforms();}
    static void Finish(string result){File.WriteAllText(Work+"fortress-key-test.txt",result);Debug.Log(result);SessionState.SetString(State+"phase","");EditorApplication.isPlaying=false;}
}
