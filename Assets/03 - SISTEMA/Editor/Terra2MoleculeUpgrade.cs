using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using StarterAssets;
using TMPro;

[InitializeOnLoad]
public static class Terra2MoleculeUpgrade
{
    const string Folder="Assets/02 - CENARIOS/Terra2/Purifier";
    static double ready;
    static Terra2MoleculeUpgrade(){ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(!File.Exists("Logs/Terra2MoleculeUpgrade.request")){EditorApplication.update-=Poll;return;}
        if(EditorApplication.timeSinceStartup<ready||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        EditorApplication.update-=Poll;File.Delete("Logs/Terra2MoleculeUpgrade.request");try{Build();}catch(Exception ex){File.WriteAllText("Logs/Terra2MoleculeUpgrade-report.txt",ex.ToString());Debug.LogException(ex);}
    }
    static Material Mat(string name,Color color)
    {
        var path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.4f);m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*.15f);EditorUtility.SetDirty(m);return m;
    }
    static void Label(string value,Transform parent,Vector3 pos,float size)
    {
        var g=new GameObject(value,typeof(TextMeshPro),typeof(Terra2FacingCamera));g.transform.SetParent(parent,false);g.transform.localPosition=pos;var t=g.GetComponent<TextMeshPro>();t.font=Resources.Load<TMP_FontAsset>("Fonts/Basic SDF");t.text=value;t.fontSize=size;t.alignment=TextAlignmentOptions.Center;t.rectTransform.sizeDelta=new Vector2(6,2);t.color=Color.white;
    }
    static void Part(string name,Transform parent,Vector3 pos,Vector3 scale,Material material)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=material;UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
    }
    static void Build()
    {
        Directory.CreateDirectory(Folder);var scene=EditorSceneManager.OpenScene("Assets/Scenes/FaseTerra2.unity");
        var puzzle=UnityEngine.Object.FindAnyObjectByType<Terra2MoleculePuzzle>();var zone=UnityEngine.Object.FindAnyObjectByType<Terra2InfectedZone>();if(puzzle==null||zone==null)throw new Exception("Puzzle ou zona infectada ausente.");
        puzzle.bonds=new[]{4,5,6,3,7,7,4,6};puzzle.energy=new[]{2,4,3,2,3,3,4,1};puzzle.residue=new[]{0,0,0,1,2,0,0,0};puzzle.filterSignatures=new[]{3,5,2,4};EditorUtility.SetDirty(puzzle);
        var player=UnityEngine.Object.FindAnyObjectByType<ThirdPersonController>();if(player.GetComponent<Terra2Dodge>()==null)player.gameObject.AddComponent<Terra2Dodge>();
        foreach(var enemy in zone.enemies){var label=enemy.GetComponentInChildren<TMP_Text>(true);if(label!=null){label.text="CORROMPIDO";EditorUtility.SetDirty(label);}}
        foreach(var old in scene.GetRootGameObjects().Where(g=>g.name=="Campo de neutralização / zona 2"||g.name=="Purificador / número 3"))UnityEngine.Object.DestroyImmediate(old);
        var cyan=Mat("Campo ciano",new Color(.2f,.8f,.85f));var dark=Mat("Console",new Color(.1f,.15f,.2f));
        var fieldRoot=new GameObject("Campo de neutralização / zona 2");fieldRoot.transform.position=zone.transform.position;
        var center=new GameObject("Centro do campo").transform;center.SetParent(fieldRoot.transform,false);center.localPosition=Vector3.up*.08f;
        var ring=new GameObject("Círculo de neutralização",typeof(LineRenderer));ring.transform.SetParent(center,false);var line=ring.GetComponent<LineRenderer>();line.useWorldSpace=false;line.loop=true;line.positionCount=64;line.startWidth=line.endWidth=.12f;line.sharedMaterial=cyan;
        for(int i=0;i<64;i++){float a=i*Mathf.PI*2/64;line.SetPosition(i,new Vector3(Mathf.Cos(a)*2.7f,0,Mathf.Sin(a)*2.7f));}
        var console=new GameObject("Console / E para neutralizar",typeof(Terra2NeutralizationField));console.transform.SetParent(fieldRoot.transform,false);console.transform.localPosition=new Vector3(4.5f,0,-1);
        Part("Base",console.transform,new Vector3(0,.5f,0),new Vector3(.9f,1,.7f),dark);Part("Botão ciano",console.transform,new Vector3(0,1.1f,0),new Vector3(.6f,.12f,.5f),cyan);
        var trap=console.GetComponent<Terra2NeutralizationField>();trap.zone=zone;trap.fieldCenter=center;trap.ring=line;Label("CAMPO DE NEUTRALIZAÇÃO\nE · Ativar | Q · Esquivar",console.transform,new Vector3(0,2.35f,0),1.2f);
        string modelPath=Folder+"/purificador.fbx";var importer=(ModelImporter)AssetImporter.GetAtPath(modelPath);if(importer==null)throw new Exception("Modelo do purificador não importado.");importer.isReadable=true;importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;importer.SaveAndReimport();
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);if(asset==null)throw new Exception("Purificador inválido.");
        var device=new GameObject("Purificador / número 3",typeof(Terra2Purifier));device.transform.position=new Vector3(29.5f,9,13.5f);var purifier=device.GetComponent<Terra2Purifier>();purifier.zone=zone;zone.purifier=purifier;
        var model=(GameObject)PrefabUtility.InstantiatePrefab(asset,scene);model.name="purificador.fbx / modelo enviado";model.transform.SetParent(device.transform,false);
        var renderers=model.GetComponentsInChildren<Renderer>();if(renderers.Length==0)throw new Exception("Purificador sem geometria.");var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
        float scale=Mathf.Min(3.4f/Mathf.Max(.01f,bounds.size.y),5.5f/Mathf.Max(.01f,bounds.size.x),5.5f/Mathf.Max(.01f,bounds.size.z));model.transform.localScale*=scale;
        bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);model.transform.position+=device.transform.position-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        foreach(var r in renderers)
        {
            r.sharedMaterials=r.sharedMaterials.Select((old,index)=>{if(old==null)return dark;Color color=old.HasProperty("_BaseColor")?old.GetColor("_BaseColor"):old.HasProperty("_Color")?old.GetColor("_Color"):new Color(.65f,.68f,.72f);if(color.maxColorComponent<.03f)color=new Color(.3f,.35f,.4f);var path=Folder+"/Modelo-material-"+old.name.Replace("/","_").Replace(":","_")+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",.38f);AssetDatabase.CreateAsset(material,path);}return material;}).ToArray();
        }
        bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
        var collider=device.AddComponent<BoxCollider>();collider.center=device.transform.InverseTransformPoint(bounds.center);collider.size=bounds.size;
        var glow=new GameObject("Indicador do purificador",typeof(Light));glow.transform.SetParent(device.transform,false);glow.transform.localPosition=new Vector3(0,bounds.size.y+.35f,0);purifier.indicator=glow.GetComponent<Light>();purifier.indicator.type=LightType.Point;purifier.indicator.color=new Color(.45f,.7f,1);purifier.indicator.intensity=1;purifier.indicator.range=6;Label("3 · PURIFICADOR\nE · Estabilizar moléculas",device.transform,new Vector3(0,bounds.size.y+.9f,0),1.5f);
        Physics.SyncTransforms();if(!Physics.Raycast(device.transform.position+Vector3.up*.15f,Vector3.down,.6f,1,QueryTriggerInteraction.Ignore))throw new Exception("Purificador sem plataforma.");
        EditorUtility.SetDirty(zone);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        File.WriteAllText("Logs/Terra2MoleculeUpgrade-report.txt","SUCCESS\nPuzzle: análise por ligações/energia/resíduo + conexão de 4 filtros compatíveis.\nAtaque do jogador removido; Q/botão direito para esquiva, invulnerabilidade breve e recarga.\nZona 2: atrair inimigos ao círculo e ativar neutralização com E; sem atacar.\nPurificador FBX enviado instalado no número 3, dimensionado e com materiais URP; E conclui a purificação.");
    }
}
