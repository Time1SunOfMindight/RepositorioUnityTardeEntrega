using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using StarterAssets;
using TMPro;

[InitializeOnLoad]
public static class Terra2GroundBuild
{
    const string Folder="Assets/02 - CENARIOS/Terra2/GroundRoute";
    static double ready;
    static readonly List<Vector3> points=new List<Vector3>();
    static Material soil,grass,stone,enemyStone,core;
    static Transform root;
    static Terra2GroundBuild() { ready=EditorApplication.timeSinceStartup+3; EditorApplication.update+=Poll; }
    static void Poll()
    {
        if(!File.Exists("Logs/Terra2Ground.request")) {EditorApplication.update-=Poll;return;}
        if(EditorApplication.timeSinceStartup<ready||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        EditorApplication.update-=Poll;File.Delete("Logs/Terra2Ground.request");
        try {Build();} catch(Exception ex){File.WriteAllText("Logs/Terra2Ground-report.txt",ex.ToString());Debug.LogException(ex);}
    }
    static Material Mat(string name,Color color)
    {
        string path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.1f);m.EnableKeyword("_EMISSION");EditorUtility.SetDirty(m);return m;
    }
    static Vector3 Curve(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t) { return .5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t); }
    static Vector3 Side(int i) { var delta=points[Mathf.Min(points.Count-1,i+1)]-points[Mathf.Max(0,i-1)];return new Vector3(delta.z,0,-delta.x).normalized; }
    static void Build()
    {
        Directory.CreateDirectory(Folder);
        var scene=SceneManager.GetSceneByPath("Assets/Scenes/FaseTerra2.unity");if(!scene.IsValid()||!scene.isLoaded)scene=EditorSceneManager.OpenScene("Assets/Scenes/FaseTerra2.unity",OpenSceneMode.Single);
        foreach(var old in scene.GetRootGameObjects().Where(g=>g.name=="Percurso / plataformas da referência"||g.name=="Percurso terrestre / Terra 2"))
        {
            foreach(Transform child in old.transform.Cast<Transform>().ToArray()) if(child.name.StartsWith("Rio /")||child.name.StartsWith("Árvore /"))child.SetParent(null,true);
            UnityEngine.Object.DestroyImmediate(old);
        }
        root=new GameObject("Percurso terrestre / Terra 2").transform;
        soil=Mat("Trilha de terra",new Color(.36f,.25f,.15f));grass=Mat("Encostas verdes",new Color(.25f,.37f,.19f));stone=Mat("Pedras",new Color(.32f,.35f,.30f));enemyStone=Mat("Sentinelas",new Color(.22f,.28f,.26f));core=Mat("Núcleo coral",new Color(.95f,.25f,.12f));core.SetColor("_EmissionColor",new Color(.65f,.09f,.025f));
        Vector3[] controls={new Vector3(-54,3.3f,34),new Vector3(-30,3.7f,43),new Vector3(-3,4.1f,43),new Vector3(26,4.4f,31),new Vector3(39,4.1f,10),new Vector3(35,3.4f,-11),new Vector3(24,3.1f,-29)};
        points.Clear();
        for(int i=0;i<controls.Length-1;i++)for(int j=0;j<16;j++)points.Add(Curve(controls[Mathf.Max(0,i-1)],controls[i],controls[i+1],controls[Mathf.Min(controls.Length-1,i+2)],j/16f));points.Add(controls.Last());
        var vertices=new List<Vector3>();var dirtIndices=new List<int>();var grassIndices=new List<int>();
        float[] offsets={-20,-12,-6,-3,3,6,12,20};
        Vector3 Vertex(int i,int lane)
        {
            var p=points[i]+Side(i)*offsets[lane];float edge=Mathf.Abs(offsets[lane]);
            p.y-=edge>12?(edge-12)*.48f:edge>6?(edge-6)*.04f:0;
            if(edge>3)p.y+=.13f*Mathf.Sin(i*.47f+lane*1.3f);return p;
        }
        void Triangle(Vector3 a,Vector3 b,Vector3 c,bool dirt) {int n=vertices.Count;vertices.AddRange(new[]{a,b,c});(dirt?dirtIndices:grassIndices).AddRange(new[]{n,n+1,n+2});}
        for(int i=0;i<points.Count-1;i++)for(int lane=0;lane<offsets.Length-1;lane++)
        {
            var a=Vertex(i,lane);var b=Vertex(i,lane+1);var c=Vertex(i+1,lane);var d=Vertex(i+1,lane+1);
            Triangle(a,c,b,lane==3);Triangle(b,c,d,lane==3);
        }
        // Rounded earth at both ends connects the trail to the surrounding terrain.
        foreach(int i in new[]{0,points.Count-1}) for(int j=0;j<32;j++)
        {
            float a=j*Mathf.PI*2/32,b=(j+1)*Mathf.PI*2/32;var center=points[i];
            var edgeA=center+new Vector3(Mathf.Cos(a)*17,-3,Mathf.Sin(a)*17);var edgeB=center+new Vector3(Mathf.Cos(b)*17,-3,Mathf.Sin(b)*17);
            Triangle(center,edgeB,edgeA,false);
        }
        var mesh=new Mesh();mesh.name="Terreno contínuo";mesh.SetVertices(vertices);mesh.subMeshCount=2;mesh.SetTriangles(dirtIndices,0);mesh.SetTriangles(grassIndices,1);mesh.RecalculateNormals();mesh.RecalculateBounds();
        string meshPath=Folder+"/Terreno-continuo.asset";if(AssetDatabase.LoadAssetAtPath<Mesh>(meshPath)!=null)meshPath=AssetDatabase.GenerateUniqueAssetPath(meshPath);AssetDatabase.CreateAsset(mesh,meshPath);
        var land=new GameObject("Chão contínuo / trilha e encostas",typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));land.transform.SetParent(root,false);land.GetComponent<MeshFilter>().sharedMesh=mesh;land.GetComponent<MeshRenderer>().sharedMaterials=new[]{soil,grass};land.GetComponent<MeshCollider>().sharedMesh=mesh;land.isStatic=true;
        Physics.SyncTransforms();
        for(int i=0;i<points.Count;i+=24)Checkpoint(points[i]);
        var p2=points[points.Count/2];Sign("PARTE II",p2+Side(points.Count/2)*7+Vector3.up*2,"As sentinelas da trilha");
        Sign("TRILHA DA TERRA",points[5]+Side(5)*7+Vector3.up*2,"Siga o caminho de terra");
        for(int i=5;i<points.Count;i+=8)
        {
            float side=i%2==0?1:-1;var pos=points[i]+Side(i)*10*side;
            var rock=Primitive("Pedra da encosta",PrimitiveType.Sphere,pos+Vector3.up*.45f,new Vector3(1.6f,1.1f,1.2f),stone,root);rock.isStatic=true;
        }
        var encounters=new GameObject("Parte II / inimigos").transform;encounters.SetParent(root,false);
        for(int n=0;n<6;n++)
        {
            int i=points.Count/2+7+n*7;var position=points[i]+Side(i)*(n%2==0?3.5f:-3.5f)+Vector3.up*.12f;
            var g=new GameObject("Sentinela terrestre "+(n+1),typeof(CharacterController),typeof(Terra2Enemy));g.transform.SetParent(encounters,false);g.transform.position=position;
            var cc=g.GetComponent<CharacterController>();cc.height=2.7f;cc.center=new Vector3(0,1.35f,0);cc.radius=.55f;cc.stepOffset=.35f;
            var enemy=g.GetComponent<Terra2Enemy>();enemy.home=position;enemy.patrolA=points[i-3]+Side(i)*3+Vector3.up*.12f;enemy.patrolB=points[i+3]-Side(i)*3+Vector3.up*.12f;
            Primitive("Corpo de pedra",PrimitiveType.Cube,new Vector3(0,1.5f,0),new Vector3(1.15f,1.15f,.65f),enemyStone,g.transform,true);
            Primitive("Cabeça",PrimitiveType.Sphere,new Vector3(0,2.38f,0),new Vector3(.72f,.65f,.65f),stone,g.transform,true);
            Primitive("Núcleo",PrimitiveType.Sphere,new Vector3(0,1.63f,.39f),Vector3.one*.38f,core,g.transform,true);
            foreach(float side in new[]{-1f,1f}) {Primitive("Braço",PrimitiveType.Cube,new Vector3(side*.84f,1.42f,0),new Vector3(.42f,1.05f,.55f),enemyStone,g.transform,true);Primitive("Perna",PrimitiveType.Cube,new Vector3(side*.32f,.5f,0),new Vector3(.42f,.9f,.48f),enemyStone,g.transform,true);}
        }
        var player=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ThirdPersonController>(true)).First();var controller=player.GetComponent<CharacterController>();controller.enabled=false;player.transform.position=points[2]+Vector3.up*.12f;player.transform.rotation=Quaternion.LookRotation(points[3]-points[2]);controller.enabled=true;
        var safety=player.GetComponent<Terra2Safety>();safety.spawn=player.transform.position;safety.fallLimit=-10;if(player.GetComponent<Terra2Combat>()==null)player.gameObject.AddComponent<Terra2Combat>();
        var camera=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>(true)).First(c=>c.CompareTag("MainCamera"));camera.transform.position=player.transform.position+new Vector3(-4,2,-2);camera.transform.LookAt(player.transform.position+Vector3.up*1.4f);
        Physics.SyncTransforms();int supported=0;
        foreach(var p in points) {if(!Physics.Raycast(p+Vector3.up,Vector3.down,out var hit,2,1,QueryTriggerInteraction.Ignore))throw new Exception("Falta chão em "+p);if(hit.normal.y<.75f)throw new Exception("Inclinação excessiva em "+p);supported++;}
        foreach(var enemy in root.GetComponentsInChildren<Terra2Enemy>())if(!Physics.Raycast(enemy.home+Vector3.up,Vector3.down,2,1,QueryTriggerInteraction.Ignore))throw new Exception("Inimigo fora do terreno");
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        File.WriteAllText("Logs/Terra2Ground-report.txt","SUCCESS\n"+supported+" pontos de trilha contínua com colisão e inclinação verificados.\n6 inimigos na segunda metade; checkpoints; ataque com clique esquerdo; vida e retorno ao checkpoint.\nPlataformas e passarelas removidas.");
        Debug.Log("FaseTerra2: trilha terrestre e 6 inimigos criados.");
    }
    static GameObject Primitive(string name,PrimitiveType type,Vector3 pos,Vector3 scale,Material material,Transform parent,bool local=false)
    {
        var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent,false);if(local)g.transform.localPosition=pos;else g.transform.position=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=material;
        if(local)UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());return g;
    }
    static void Checkpoint(Vector3 p) {var g=new GameObject("Checkpoint da trilha",typeof(BoxCollider),typeof(Terra2Checkpoint));g.transform.SetParent(root,false);g.transform.position=p+Vector3.up;var c=g.GetComponent<BoxCollider>();c.isTrigger=true;c.size=new Vector3(12,3,12);g.GetComponent<Terra2Checkpoint>().safePosition=p+Vector3.up*.12f;}
    static void Sign(string heading,Vector3 pos,string subtitle)
    {
        var g=new GameObject("Marco "+heading,typeof(TextMeshPro));g.transform.SetParent(root,false);g.transform.position=pos;g.transform.rotation=Quaternion.Euler(0,230,0);
        var text=g.GetComponent<TextMeshPro>();text.font=Resources.Load<TMP_FontAsset>("Fonts/Romanus SDF");text.text=heading+"\n<size=60%>"+subtitle; text.fontSize=3;text.alignment=TextAlignmentOptions.Center;text.rectTransform.sizeDelta=new Vector2(10,3);text.color=Color.white;
    }
}
