using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

public static class VenusInteriorBuilder
{
    const string Folder = "Assets/Scenes/VenusInteriores";
    const string Materials = "Assets/02 - CENARIOS/Venus/InterioresMateriais";
    static Material floor, wall, metal, light, copper, glass, red;
    static TMP_FontAsset font;
    struct Spec
    {
        public string title, scene; public Vector3 entrance; public float yaw;
        public Spec(string title,string scene,Vector3 entrance,float yaw) {this.title=title;this.scene=scene;this.entrance=entrance;this.yaw=yaw;}
    }
    static readonly Spec[] Specs = {
        new Spec("Mina","Venus_Mina",new Vector3(-44,5,25),0),
        new Spec("Usina","Venus_Usina",new Vector3(44,5,25),0),
        new Spec("Laboratório","Venus_Laboratorio",new Vector3(-34,5,-30),-90),
        new Spec("Fortaleza","Venus_Fortaleza",new Vector3(34,5,-29),90),
        new Spec("Torre central","Venus_TorreCentral",new Vector3(0,5,-7),0)
    };

    [MenuItem("Tools/Venus/Criar entradas e cenas internas")]
    public static void Build()
    {
        var main=SceneManager.GetActiveScene();
        if(main.name!="FaseVenus")throw new InvalidOperationException("Abra FaseVenus.");
        if(main.GetRootGameObjects().Any(g=>g.name=="Entradas das estruturas"))throw new InvalidOperationException("Entradas ja criadas.");
        foreach(var spec in Specs)if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Folder+"/"+spec.scene+".unity"))throw new InvalidOperationException("Cena ja existente: "+spec.scene);
        var sourcePlayer=UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>().transform.root.gameObject;
        var sourceCamera=main.GetRootGameObjects().Single(g=>g.GetComponent<SimpleFollowCamera>());
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Scenes","VenusInteriores");
        if(!AssetDatabase.IsValidFolder(Materials))AssetDatabase.CreateFolder("Assets/02 - CENARIOS/Venus","InterioresMateriais");
        floor=Material("Piso - basalto",new Color(.20f,.23f,.25f));
        wall=Material("Paredes - concreto",new Color(.32f,.35f,.37f));
        metal=Material("Metal escuro",new Color(.075f,.10f,.13f));
        copper=Material("Cobre de Venus",new Color(.65f,.31f,.11f));
        glass=Material("Vidros - azul",new Color(.035f,.28f,.38f),new Color(.015f,.11f,.16f));
        light=Material("Telas e botoes",new Color(.05f,.65f,.48f),new Color(.08f,.8f,.65f));
        red=Material("Sinalizacao - vermelho",new Color(.60f,.075f,.035f));
        font=TMP_Settings.defaultFontAsset;
        if(!font)font=AssetDatabase.FindAssets("t:TMP_FontAsset").Select(g=>AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault();
        var entries=new GameObject("Entradas das estruturas");Undo.RegisterCreatedObjectUndo(entries,"Criar entradas das estruturas");
        foreach(var spec in Specs)
        {
            Terminal(entries.transform,"Entrada - "+spec.title,spec.entrance,spec.yaw,spec.title,spec.scene,"InicioInterior",false);
            Vector3 towardHub=new Vector3(-spec.entrance.x,0,-spec.entrance.z).normalized;
            if(spec.scene=="Venus_TorreCentral")towardHub=Vector3.back;
            var arrival=new GameObject("Retorno - "+spec.scene);arrival.transform.SetParent(entries.transform,false);
            arrival.transform.position=spec.entrance+towardHub*3.8f+Vector3.up*.15f;
            arrival.transform.rotation=Quaternion.LookRotation(towardHub);
        }
        ImproveLaboratory(main);
        EditorSceneManager.MarkSceneDirty(main);EditorSceneManager.SaveScene(main);
        var paths=new List<string>();
        foreach(var spec in Specs)
        {
            Scene interior=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            SceneManager.SetActiveScene(interior);
            try
            {
                RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight=new Color(.38f,.42f,.46f);RenderSettings.fog=false;
                var root=new GameObject(spec.title+" - Interior").transform;
                Room(root,spec);
                var player=UnityEngine.Object.Instantiate(sourcePlayer);player.name="Player / Sol";SceneManager.MoveGameObjectToScene(player,interior);
                var controller=player.GetComponentInChildren<StarterAssets.ThirdPersonController>();
                var cc=controller.GetComponent<CharacterController>();bool enabled=cc.enabled;cc.enabled=false;
                controller.transform.SetPositionAndRotation(new Vector3(0,.15f,-10),Quaternion.identity);cc.enabled=enabled;
                var camera=UnityEngine.Object.Instantiate(sourceCamera);camera.name="MainCamera";SceneManager.MoveGameObjectToScene(camera,interior);
                camera.GetComponent<SimpleFollowCamera>().target=controller.transform;
                camera.transform.SetPositionAndRotation(new Vector3(0,2.2f,-14),Quaternion.Euler(15,0,0));
                var lens=camera.GetComponent<Camera>();lens.backgroundColor=new Color(.025f,.035f,.055f);lens.clearFlags=CameraClearFlags.SolidColor;lens.farClipPlane=180;
                var marker=new GameObject("InicioInterior");marker.transform.position=new Vector3(0,.15f,-10);
                Terminal(root,"Saida - "+spec.title,new Vector3(-4,0,-13),0,spec.title,"FaseVenus","Retorno - "+spec.scene,true);
                Label(root,spec.title.ToUpperInvariant(),new Vector3(0,5.5f,18.7f),0,12,2,8);
                var sun=new GameObject("Luz interna principal").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.05f;sun.color=new Color(.80f,.88f,1f);sun.transform.rotation=Quaternion.Euler(55,-25,0);sun.shadows=LightShadows.Soft;
                var path=Folder+"/"+spec.scene+".unity";
                if(!EditorSceneManager.SaveScene(interior,path))throw new InvalidOperationException("Falha ao salvar "+path);
                paths.Add(path);
            }
            finally { EditorSceneManager.CloseScene(interior,true);SceneManager.SetActiveScene(main); }
        }
        var build=EditorBuildSettings.scenes.ToList();
        foreach(string path in paths)if(!build.Any(s=>s.path==path))build.Add(new EditorBuildSettingsScene(path,true));
        EditorBuildSettings.scenes=build.ToArray();
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(main);
        Selection.activeGameObject=entries;
        Debug.Log("Venus interiores: cinco entradas por E, cinco novas cenas jogaveis, retorno por entrada e laboratorio aprimorado. Cenas incluidas na lista de build.");
    }
    static Material Material(string name,Color color,Color emission=default)
    {
        var path=Materials+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.3f);
        if(emission.maxColorComponent>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",emission);}
        EditorUtility.SetDirty(m);return m;
    }
    static GameObject Shape(Transform parent,string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material)
    {
        var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=position;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=material;return g;
    }
    static GameObject Box(Transform parent,string name,Vector3 position,Vector3 scale,Material material)=>Shape(parent,name,PrimitiveType.Cube,position,scale,material);
    static GameObject Cylinder(Transform parent,string name,Vector3 position,Vector3 scale,Material material)=>Shape(parent,name,PrimitiveType.Cylinder,position,scale,material);
    static void Label(Transform parent,string text,Vector3 pos,float yaw,float width=5,float height=1.2f,float size=4)
    {
        var obj=new GameObject("Placa - "+text);obj.transform.SetParent(parent,false);obj.transform.localPosition=pos;obj.transform.localRotation=Quaternion.Euler(0,yaw,0);
        var label=obj.AddComponent<TextMeshPro>();label.font=font;label.text=text;label.fontSize=size;label.alignment=TextAlignmentOptions.Center;label.color=new Color(.75f,1,.95f);label.rectTransform.sizeDelta=new Vector2(width,height);label.textWrappingMode=TextWrappingModes.Normal;
    }
    static void Terminal(Transform parent,string name,Vector3 position,float yaw,string title,string destination,string marker,bool returning)
    {
        var t=new GameObject(name).transform;t.SetParent(parent,false);t.position=position;t.rotation=Quaternion.Euler(0,yaw,0);
        Box(t,"Base do terminal",new Vector3(0,.12f,0),new Vector3(1.3f,.24f,1),metal);
        Box(t,"Coluna",new Vector3(0,.75f,0),new Vector3(.46f,1.3f,.5f),copper);
        Box(t,"Painel",new Vector3(0,1.7f,0),new Vector3(1.1f,.85f,.36f),metal);
        Box(t,"Tela",new Vector3(-.12f,1.86f,-.19f),new Vector3(.65f,.32f,.035f),glass);
        var button=Cylinder(t,"Botao de acesso",new Vector3(.30f,1.52f,-.21f),new Vector3(.25f,.035f,.25f),light);button.transform.localRotation=Quaternion.Euler(90,0,0);
        Label(t,returning?"SAÍDA":title.ToUpperInvariant(),new Vector3(0,2.6f,0),0,5,1,4);
        var door=t.gameObject.AddComponent<VenusStructureDoor>();door.structureName=title;door.destinationScene=destination;door.arrivalMarker=marker;door.isReturn=returning;door.buttonRenderer=button.GetComponent<Renderer>();door.interactionRadius=3.2f;
    }
    static void Room(Transform root,Spec spec)
    {
        Box(root,"Piso principal",new Vector3(0,-.5f,2),new Vector3(40,1,38),floor);
        Box(root,"Parede esquerda",new Vector3(-20,4,2),new Vector3(1,8,39),wall);
        Box(root,"Parede direita",new Vector3(20,4,2),new Vector3(1,8,39),wall);
        Box(root,"Parede de fundo",new Vector3(0,4,21),new Vector3(40,8,1),wall);
        Box(root,"Parede da entrada",new Vector3(0,4,-17),new Vector3(40,8,1),wall);
        // Open ceiling keeps the existing third-person camera usable in every room.
        for(int side=-1;side<=1;side+=2)
        {
            Box(root,"Faixa de orientacao",new Vector3(side*2,.025f,-4),new Vector3(.10f,.05f,22),light);
            Box(root,"Rodape luminoso",new Vector3(side*19.4f,.35f,2),new Vector3(.10f,.12f,36),light);
        }
        if(spec.scene=="Venus_Mina") Mine(root);
        if(spec.scene=="Venus_Usina") Power(root);
        if(spec.scene=="Venus_Laboratorio") Laboratory(root);
        if(spec.scene=="Venus_Fortaleza") Fortress(root);
        if(spec.scene=="Venus_TorreCentral") Tower(root);
    }
    static void Mine(Transform p)
    {
        for(int z=-3;z<=17;z+=10)
        {
            Box(p,"Suporte da galeria",new Vector3(-14,3.7f,z),new Vector3(.8f,7.4f,.8f),copper);
            Box(p,"Suporte da galeria",new Vector3(14,3.7f,z),new Vector3(.8f,7.4f,.8f),copper);
            Box(p,"Travessa",new Vector3(0,7.3f,z),new Vector3(28.8f,.7f,.8f),copper);
        }
        for(int side=-1;side<=1;side+=2)
        {
            Box(p,"Trilho",new Vector3(side*.9f,.12f,6),new Vector3(.14f,.24f,24),metal);
            for(int i=0;i<4;i++)
            {
                var rock=Shape(p,"Rocha da galeria",PrimitiveType.Sphere,new Vector3(side*(16+i%2),2, -4+i*7),new Vector3(5,5+i%2,5),wall);rock.transform.rotation=Quaternion.Euler(15*i,25*i,10);
                var ore=Box(p,"Veio de minerio",new Vector3(side*13.6f,1.2f, -3+i*7),new Vector3(.8f,2.4f,.8f),light);ore.transform.rotation=Quaternion.Euler(20,25,side*18);
            }
        }
        Box(p,"Vagoneta de minerio",new Vector3(0,.9f,13),new Vector3(2.4f,1.8f,3),metal);
        Shape(p,"Carga de minerio",PrimitiveType.Sphere,new Vector3(0,1.8f,13),new Vector3(2.1f,1,2.7f),copper);
    }
    static void Power(Transform p)
    {
        for(int x=-12;x<=12;x+=12)
        {
            Cylinder(p,"Base do gerador",new Vector3(x,.5f,8),new Vector3(7,.5f,7),metal);
            Cylinder(p,"Gerador",new Vector3(x,3.2f,8),new Vector3(4,2.7f,4),wall);
            Cylinder(p,"Anel de energia",new Vector3(x,3.4f,8),new Vector3(4.2f,.2f,4.2f),light);
            Cylinder(p,"Tampa do gerador",new Vector3(x,6,8),new Vector3(4.7f,.25f,4.7f),copper);
            var pipe=Cylinder(p,"Tubulacao superior",new Vector3(x,6.5f,14),new Vector3(.6f,5,.6f),metal);pipe.transform.localRotation=Quaternion.Euler(90,0,0);
            Box(p,"Quadro eletrico",new Vector3(x,1.8f,18),new Vector3(4,3.6f,1),metal);
            Box(p,"Tela de controle",new Vector3(x,2.3f,17.45f),new Vector3(2.6f,1.4f,.1f),light);
        }
        Label(p,"GERADORES",new Vector3(0,7,19.4f),0,14,1,5);
    }
    static void Laboratory(Transform p)
    {
        for(int side=-1;side<=1;side+=2)for(int z=-1;z<=13;z+=7)
        {
            Box(p,"Bancada de pesquisa",new Vector3(side*12,.7f,z),new Vector3(7,1.4f,3),wall);
            Box(p,"Tampo da bancada",new Vector3(side*12,1.46f,z),new Vector3(7.2f,.12f,3.2f),metal);
            Box(p,"Monitor",new Vector3(side*12,2.15f,z+.9f),new Vector3(2.1f,1.2f,.15f),glass);
            for(int i=0;i<3;i++)Cylinder(p,"Amostra de pesquisa",new Vector3(side*12-2+i*.6f,1.85f,z-.7f),new Vector3(.32f,.35f,.32f),i==1?copper:light);
        }
        Cylinder(p,"Camara de analise - base",new Vector3(0,.3f,9),new Vector3(5,.3f,5),metal);
        Cylinder(p,"Camara de analise",new Vector3(0,2.5f,9),new Vector3(3.3f,2,3.3f),glass);
        Cylinder(p,"Amostra energetica",new Vector3(0,2.5f,9),new Vector3(1,1.8f,1),light);
        Cylinder(p,"Camara de analise - cobertura",new Vector3(0,4.8f,9),new Vector3(5,.3f,5),metal);
        for(int i=-1;i<=1;i++)Box(p,"Armario de amostras",new Vector3(i*5,2.2f,18.5f),new Vector3(4,4.4f,1.4f),wall);
    }
    static void Fortress(Transform p)
    {
        Box(p,"Mesa de estrategia",new Vector3(0,1,7),new Vector3(10,2,7),metal);
        Box(p,"Mapa tatico",new Vector3(0,2.05f,7),new Vector3(8,.1f,5),glass);
        for(int i=0;i<6;i++)Box(p,"Marcador tatico",new Vector3(-3+i*1.1f,2.25f,6+i%2),new Vector3(.45f,.3f,.45f),copper);
        for(int side=-1;side<=1;side+=2)for(int z=-3;z<=17;z+=10)
        {
            Box(p,"Coluna fortificada",new Vector3(side*16,3.5f,z),new Vector3(2,7,2),metal);
            Box(p,"Estandarte",new Vector3(side*15.8f,4.4f,z-.99f),new Vector3(2.1f,3,.06f),red);
            Box(p,"Caixa de suprimentos",new Vector3(side*12,.8f,z),new Vector3(3,1.6f,2.5f),copper);
        }
        Box(p,"Painel de comando",new Vector3(0,4,20.3f),new Vector3(12,4,.3f),glass);
    }
    static void Tower(Transform p)
    {
        Cylinder(p,"Plataforma do nucleo",new Vector3(0,.5f,8),new Vector3(10,.5f,10),metal);
        Cylinder(p,"Nucleo da torre",new Vector3(0,3.5f,8),new Vector3(3.2f,3,3.2f),light);
        Cylinder(p,"Cinta de contencao",new Vector3(0,3.5f,8),new Vector3(5,.28f,5),copper);
        for(int i=0;i<6;i++)
        {
            float angle=i*Mathf.PI/3;
            Vector3 pos=new Vector3(Mathf.Cos(angle)*12,3.3f,8+Mathf.Sin(angle)*10);
            Box(p,"Pilar de controle",pos,new Vector3(1.8f,6.6f,1.8f),metal);
            Box(p,"Indicador do nucleo",pos+Vector3.back,new Vector3(.5f,4,.08f),light);
        }
        Label(p,"NÚCLEO DE VÊNUS",new Vector3(0,7.3f,20.3f),0,18,1,5);
    }
    static void ImproveLaboratory(Scene scene)
    {
        var layout=scene.GetRootGameObjects().Single(g=>g.name=="Venus - Layout da referencia");
        var lab=layout.transform.Find("04 - Laboratorio");
        var detail=new GameObject("Laboratorio - fachada aprimorada").transform;detail.SetParent(lab,false);
        Undo.RegisterCreatedObjectUndo(detail.gameObject,"Melhorar laboratorio");
        // Entrance faces the connecting bridge on the east side of the island.
        Box(detail,"Portal de entrada",new Vector3(8.85f,2,0),new Vector3(.9f,4.1f,4.4f),metal);
        Box(detail,"Porta de acesso",new Vector3(9.33f,1.8f,0),new Vector3(.08f,3.6f,2.8f),glass);
        for(int sign=-1;sign<=1;sign+=2)Box(detail,"Guia luminosa da porta",new Vector3(9.4f,1.9f,sign*1.55f),new Vector3(.1f,3.8f,.12f),light);
        for(int i=1;i<8;i++)
        {
            float a=i*Mathf.PI/4;var pos=new Vector3(Mathf.Cos(a)*8.6f,2.45f,Mathf.Sin(a)*8.6f);
            var window=Box(detail,"Janela de observacao",pos,new Vector3(4.7f,1.4f,.16f),glass);window.transform.localRotation=Quaternion.Euler(0,90-i*45,0);
        }
        Cylinder(detail,"Cobertura tecnica",new Vector3(0,5,0),new Vector3(12,.28f,12),wall);
        Cylinder(detail,"Anel de energia superior",new Vector3(0,5.35f,0),new Vector3(11,.10f,11),light);
        for(int i=-1;i<=1;i++)
        {
            Box(detail,"Ventilacao superior",new Vector3(i*3,5.8f,0),new Vector3(2,1,3),metal);
            for(int j=-1;j<=1;j++)Box(detail,"Grelha",new Vector3(i*3,6.32f,j*.7f),new Vector3(1.6f,.06f,.15f),wall);
        }
        Cylinder(detail,"Antena de pesquisa",new Vector3(-3,7.2f,2),new Vector3(.18f,1.6f,.18f),metal);
        Shape(detail,"Sinalizador",PrimitiveType.Sphere,new Vector3(-3,8.9f,2),new Vector3(.45f,.45f,.45f),light);
        for(int i=0;i<2;i++)
        {
            Cylinder(detail,"Reservatorio cientifico",new Vector3(-10-i*3,2.1f,5),new Vector3(2,2.1f,2),wall);
            Cylinder(detail,"Faixa do reservatorio",new Vector3(-10-i*3,2.8f,5),new Vector3(2.1f,.18f,2.1f),light);
        }
        var approach=Box(detail,"Passarela de entrada",new Vector3(10.5f,.08f,0),new Vector3(3,.16f,4),floor);
        Label(detail,"LABORATÓRIO",new Vector3(9.5f,4.65f,0),-90,7,1,4);
    }
}
