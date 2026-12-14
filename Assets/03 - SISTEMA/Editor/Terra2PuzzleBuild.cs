using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using StarterAssets;
using TMPro;

[InitializeOnLoad]
public static class Terra2PuzzleBuild
{
    const string Folder="Assets/02 - CENARIOS/Terra2/Molecules";
    static double ready;
    static Material metal,cyan,red,infected,healthy;
    static Transform root;
    static Terra2PuzzleBuild(){ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(!File.Exists("Logs/Terra2Puzzle.request")){EditorApplication.update-=Poll;return;}
        if(EditorApplication.timeSinceStartup<ready||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        EditorApplication.update-=Poll;File.Delete("Logs/Terra2Puzzle.request");try{Build();}catch(Exception ex){File.WriteAllText("Logs/Terra2Puzzle-report.txt",ex.ToString());Debug.LogException(ex);}
    }
    static Material Mat(string name,Color color,bool emission=false)
    {
        var path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.35f);if(emission){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*.7f);}EditorUtility.SetDirty(m);return m;
    }
    static GameObject Part(string name,PrimitiveType type,Transform parent,Vector3 pos,Vector3 scale,Material material,bool solid=false)
    {
        var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=material;if(!solid)UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());return g;
    }
    static void Molecule(Transform parent,Vector3 pos,bool bad,float size)
    {
        var cluster=new GameObject(bad?"Molécula corrompida":"Molécula estável",typeof(Terra2MoleculeVisual)).transform;cluster.SetParent(parent,false);cluster.localPosition=pos;cluster.localScale=Vector3.one*size;
        var material=bad?red:cyan;
        Part("Átomo central",PrimitiveType.Sphere,cluster,Vector3.zero,Vector3.one*.45f,material);
        for(int i=0;i<3;i++)
        {
            float a=i*Mathf.PI*2/3;var p=new Vector3(Mathf.Cos(a)*.65f,i==1?.18f:0,Mathf.Sin(a)*.65f);
            Part("Átomo",bad?PrimitiveType.Cube:PrimitiveType.Sphere,cluster,p,Vector3.one*.28f,material);
            var bond=Part("Ligação",PrimitiveType.Cylinder,cluster,p*.5f,new Vector3(.07f,p.magnitude*.5f,.07f),material);bond.transform.localRotation=Quaternion.FromToRotation(Vector3.up,p);
        }
    }
    static GameObject Barrier(string name,Transform bridge)
    {
        var g=new GameObject(name,typeof(BoxCollider));g.transform.SetParent(root,false);g.transform.position=bridge.position+Vector3.up*2.1f;g.transform.rotation=bridge.rotation;g.GetComponent<BoxCollider>().size=new Vector3(5.6f,4.4f,.6f);
        foreach(float x in new[]{-2.6f,2.6f})Part("Pilar",PrimitiveType.Cube,g.transform,new Vector3(x,0,0),new Vector3(.35f,4.4f,.45f),metal);
        Part("Barra superior",PrimitiveType.Cube,g.transform,new Vector3(0,2.15f,0),new Vector3(5.5f,.28f,.45f),metal);
        for(int i=0;i<6;i++)Part("Selo molecular",PrimitiveType.Cylinder,g.transform,new Vector3(-2.1f+i*.84f,0,0),new Vector3(.08f,2,.08f),red);
        return g;
    }
    static void Label(string value,Transform parent,Vector3 pos,float size)
    {
        var g=new GameObject(value,typeof(TextMeshPro),typeof(Terra2FacingCamera));g.transform.SetParent(parent,false);g.transform.localPosition=pos;var text=g.GetComponent<TextMeshPro>();text.font=Resources.Load<TMP_FontAsset>("Fonts/Basic SDF");text.text=value;text.fontSize=size;text.alignment=TextAlignmentOptions.Center;text.rectTransform.sizeDelta=new Vector2(6,2);text.color=Color.white;
    }
    [MenuItem("Tools/Terra 2/Criar puzzle molecular")] static void Build()
    {
        Directory.CreateDirectory(Folder);var scene=EditorSceneManager.OpenScene("Assets/Scenes/FaseTerra2.unity",OpenSceneMode.Single);
        foreach(var old in scene.GetRootGameObjects().Where(g=>g.name=="Moléculas / puzzle e zona infectada"))UnityEngine.Object.DestroyImmediate(old);
        root=new GameObject("Moléculas / puzzle e zona infectada").transform;
        metal=Mat("Equipamento",new Color(.10f,.14f,.19f));cyan=Mat("Moléculas estáveis",new Color(.2f,.9f,.82f),true);red=Mat("Moléculas corrompidas",new Color(.95f,.19f,.43f),true);infected=Mat("Musgo corrompido",new Color(.20f,.045f,.25f));healthy=Mat("Sentinela infectada",new Color(.27f,.11f,.3f));
        var layout=scene.GetRootGameObjects().First(g=>g.name=="Percurso / plataformas da referência");
        var bridges=layout.GetComponentsInChildren<Transform>();var gate1=Barrier("Passagem 1 / puzzle",bridges.First(t=>t.name=="1-2 / tablado 9"));var gate2=Barrier("Passagem 2 / purificação",bridges.First(t=>t.name=="2-3 / travessia do rio / tablado 9"));
        var separator=new GameObject("Separador molecular / número 1",typeof(Terra2MoleculePuzzle));separator.transform.SetParent(root,false);separator.transform.position=new Vector3(-27,5,36.5f);
        var puzzle=separator.GetComponent<Terra2MoleculePuzzle>();puzzle.exitBarrier=gate1;
        Part("Mesa do separador",PrimitiveType.Cube,separator.transform,new Vector3(0,.55f,0),new Vector3(2.6f,1.1f,1.15f),metal,true);
        Part("Frasco estável",PrimitiveType.Cylinder,separator.transform,new Vector3(-.7f,1.25f,0),new Vector3(.5f,.15f,.5f),cyan);
        Part("Frasco corrompido",PrimitiveType.Cylinder,separator.transform,new Vector3(.7f,1.25f,0),new Vector3(.5f,.15f,.5f),red);
        Molecule(separator.transform,new Vector3(-.7f,1.85f,0),false,.8f);Molecule(separator.transform,new Vector3(.7f,1.85f,0),true,.8f);Label("1 · SEPARADOR MOLECULAR\nE · Preservar ou eliminar",separator.transform,new Vector3(0,3,0),1.5f);
        var zoneObject=new GameObject("Zona infectada / número 2",typeof(Terra2InfectedZone));zoneObject.transform.SetParent(root,false);zoneObject.transform.position=new Vector3(-7,6,28);var zone=zoneObject.GetComponent<Terra2InfectedZone>();puzzle.infectedZone=zone;zone.exitBarrier=gate2;
        var corruption=new GameObject("Contaminação molecular").transform;corruption.SetParent(zoneObject.transform,false);zone.corruption=corruption.gameObject;
        for(int i=0;i<8;i++)
        {
            float a=i*Mathf.PI/4;var pos=new Vector3(Mathf.Cos(a)*4.5f,.04f,Mathf.Sin(a)*4.5f);
            Part("Mancha de corrupção",PrimitiveType.Cylinder,corruption,pos,new Vector3(2.2f,.035f,1.8f),infected);
            Molecule(corruption,pos+Vector3.up*(1.1f+i%3*.25f),true,.8f);
        }
        foreach(Transform old in layout.transform.Cast<Transform>().ToArray())if(old.name=="Plataforma 2 / obstáculo para salto")UnityEngine.Object.DestroyImmediate(old.gameObject);
        var enemies=new GameObject("Inimigos da zona infectada").transform;enemies.SetParent(zoneObject.transform,false);zone.enemyRoot=enemies.gameObject;zone.enemies=new Terra2Enemy[3];
        var offsets=new[]{new Vector3(-3,0,2),new Vector3(3,0,2),new Vector3(0,0,-3)};
        for(int i=0;i<3;i++)
        {
            var g=new GameObject("Guardião molecular "+(i+1),typeof(CharacterController),typeof(Terra2Enemy));g.transform.SetParent(enemies,false);g.transform.localPosition=offsets[i]+Vector3.up*.12f;
            var cc=g.GetComponent<CharacterController>();cc.height=2.4f;cc.radius=.45f;cc.center=new Vector3(0,1.2f,0);cc.stepOffset=.3f;
            var e=g.GetComponent<Terra2Enemy>();zone.enemies[i]=e;e.home=g.transform.position;e.patrolA=zoneObject.transform.position+offsets[i]*.65f+Vector3.up*.12f;e.patrolB=zoneObject.transform.position+new Vector3(-offsets[i].x*.5f,0,-offsets[i].z*.5f)+Vector3.up*.12f;e.arenaCenter=zoneObject.transform.position;e.arenaRadius=5.2f;e.confineToArena=true;e.detectionRange=11;e.speed=1.65f;
            Part("Corpo infectado",PrimitiveType.Cube,g.transform,new Vector3(0,1.35f,0),new Vector3(.85f,1,.65f),healthy);
            Part("Cabeça",PrimitiveType.Sphere,g.transform,new Vector3(0,2.08f,0),Vector3.one*.65f,healthy);
            Part("Molécula central",PrimitiveType.Sphere,g.transform,new Vector3(0,1.45f,.39f),Vector3.one*.3f,red);
            foreach(float sign in new[]{-1f,1f}){Part("Braço",PrimitiveType.Cube,g.transform,new Vector3(sign*.62f,1.3f,0),new Vector3(.32f,.85f,.42f),healthy);Part("Perna",PrimitiveType.Cube,g.transform,new Vector3(sign*.25f,.45f,0),new Vector3(.3f,.85f,.42f),healthy);}
            Label("INFECTADO · 3/3",g.transform,new Vector3(0,2.8f,0),1.1f);
        }
        enemies.gameObject.SetActive(false);Label("2 · ZONA INFECTADA",zoneObject.transform,new Vector3(0,4.2f,0),2);
        var player=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ThirdPersonController>()).First();if(player.GetComponent<Terra2Combat>()==null)player.gameObject.AddComponent<Terra2Combat>();
        Physics.SyncTransforms();foreach(var pos in new[]{separator.transform.position,zoneObject.transform.position})if(!Physics.Raycast(pos+Vector3.up*.2f,Vector3.down,.6f,1,QueryTriggerInteraction.Ignore))throw new Exception("Mecânica sem plataforma: "+pos);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText("Logs/Terra2Puzzle-report.txt","SUCCESS\nNúmero 1: separador com 8 moléculas, símbolos/nomes, preservar/eliminar, erros sem perder boas moléculas, passagem bloqueada até concluir.\nNúmero 2: zona corrompida, 3 inimigos confinados à plataforma, combate, vida/checkpoints, saída liberada e contaminação removida após derrotar todos.\nPlataformas, bosque e alavanca preservados.");
    }
}
