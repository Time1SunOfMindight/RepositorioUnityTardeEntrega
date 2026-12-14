using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class VenusFortressDungeon
{
    const string Pack="Assets/Gridness Studios/Elementary Dungeon Pack Lite";
    const string Target="Assets/Scenes/VenusInteriores/Venus_Fortaleza.unity";
    const string Materials="Assets/02 - CENARIOS/Venus/FortalezaDungeon";
    const string Work="C:/Users/49958944898/Documents/Codex/2026-10-22/qu/work/venus-bridges/";
    static readonly Dictionary<Material,Material> Converted=new Dictionary<Material,Material>();
    static Transform dungeon;
    static int instances;
    static VenusFortressDungeon(){if(File.Exists(Work+"fortress-dungeon.pending"))EditorApplication.delayCall+=Run;}
    static void Run()
    {
        if(!File.Exists(Work+"fortress-dungeon.pending"))return;
        if(EditorApplication.isUpdating||EditorApplication.isCompiling){EditorApplication.delayCall+=Run;return;}
        File.Delete(Work+"fortress-dungeon.pending");
        try {Build();File.WriteAllText(Work+"fortress-dungeon-result.txt","OK: "+instances+" instancias de prefabs Gridness, materiais URP e colisoes verificadas.");EditorApplication.delayCall+=VenusInteriorSmokeCheck.StartFortressCheck;}
        catch(Exception ex){File.WriteAllText(Work+"fortress-dungeon-result.txt","FALHA: "+ex);Debug.LogException(ex);}
    }
    [MenuItem("Tools/Venus/Montar dungeon Gridness na Fortaleza")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Encerre Play.");
        foreach(var required in new[]{"Floor_Flat","Wall_Chiseled","Wall_DoorStand","Column_Half","Torch.001","Table.003","Barrel_C","SquareChest_Bottom","SquareChest_Top"})
            if(!AssetDatabase.LoadAssetAtPath<GameObject>(Pack+"/Prefabs/"+required+".prefab"))throw new InvalidOperationException("Prefab ausente: "+required);
        var main=SceneManager.GetActiveScene();if(main.isDirty)EditorSceneManager.SaveScene(main);
        File.Copy(Target,Work+"Venus_Fortaleza-before-Gridness.unity",true);
        var scene=EditorSceneManager.OpenScene(Target,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
        try
        {
            if(scene.GetRootGameObjects().Any(g=>g.name=="Fortaleza - Dungeon Gridness"))throw new InvalidOperationException("Dungeon ja montada.");
            var prototype=scene.GetRootGameObjects().Single(g=>g.name=="Fortaleza - Interior");
            foreach(Transform child in prototype.transform)if(!child.GetComponent<VenusStructureDoor>())child.gameObject.SetActive(false);
            if(!AssetDatabase.IsValidFolder(Materials))AssetDatabase.CreateFolder("Assets/02 - CENARIOS/Venus","FortalezaDungeon");
            dungeon=new GameObject("Fortaleza - Dungeon Gridness").transform;instances=0;Converted.Clear();
            for(int x=-18;x<=18;x+=4)for(int z=-15;z<=21;z+=4)
            {
                var tile=Asset("Floor_Flat",new Vector3(x,-.30f,z),new Vector3(4,.3f,4));
                var support=tile.gameObject.AddComponent<BoxCollider>();support.center=new Vector3(0,.15f,0);support.size=new Vector3(4,.3f,4);
            }
            for(int x=-18;x<=18;x+=4)
            {
                Asset("Wall_Chiseled",new Vector3(x,0,21),new Vector3(4,5.5f,.85f));
                Asset("Wall_Chiseled",new Vector3(x,0,-17),new Vector3(4,5.5f,.85f),180);
                if(Mathf.Abs(x)>3)Asset("Wall_Chiseled",new Vector3(x,0,1),new Vector3(4,5.5f,.85f));
            }
            for(int z=-15;z<=21;z+=4)
            {
                Asset("Wall_Chiseled",new Vector3(-20,0,z),new Vector3(4,5.5f,.85f),90);
                Asset("Wall_Chiseled",new Vector3(20,0,z),new Vector3(4,5.5f,.85f),270);
            }
            Asset("Wall_DoorStand",new Vector3(0,0,1),new Vector3(8,5.5f,1));
            for(int side=-1;side<=1;side+=2)
            {
                for(int z=7;z<=19;z+=4)Asset("Wall_Chiseled",new Vector3(side*9,0,z),new Vector3(4,5.5f,.85f),side>0?90:270);
                foreach(int z in new[]{-15,-1,19})Asset("Column_Half",new Vector3(side*18.8f,0,z),new Vector3(1.3f,5.9f,1.3f),side>0?270:90);
                foreach(int z in new[]{-11,-3,9,17})Torch(new Vector3(side*19.2f,2.5f,z),side>0?270:90);
                Asset("Flag.004",new Vector3(side*5.5f,2.4f,20.45f),new Vector3(2.1f,2.6f,.15f));
                Asset("Barrel_C",new Vector3(side*14,0,-7),new Vector3(1.5f,1.9f,1.5f));
                Asset("Barrel_C",new Vector3(side*16,0,-9),new Vector3(1.4f,1.7f,1.4f));
                Asset("Pot",new Vector3(side*15,0,-11),new Vector3(.9f,1.1f,.9f));
            }
            Asset("Table.003",new Vector3(-14,0,12),new Vector3(5,1.5f,3));
            Asset("Chair_Small.001",new Vector3(-14,0,9),new Vector3(1.1f,1.6f,1.1f));
            Asset("Book_Holy_C",new Vector3(-14.8f,1.52f,12),new Vector3(1,.2f,1.2f));
            Asset("Potion_Red",new Vector3(-12.8f,1.52f,12),new Vector3(.4f,.7f,.4f));
            Asset("Potion_Blue",new Vector3(-13.4f,1.52f,12.4f),new Vector3(.4f,.7f,.4f));
            Asset("Cauldron",new Vector3(14,0,12),new Vector3(3,2.4f,3));
            Asset("Shelf_Framed",new Vector3(17.8f,0,16),new Vector3(3,3.8f,1.2f),270);
            Asset("SquareChest_Bottom",new Vector3(0,0,17),new Vector3(2.8f,1.3f,1.9f));
            Asset("SquareChest_Top",new Vector3(0,1.3f,17),new Vector3(2.8f,.55f,1.9f));
            Asset("Sewer_Square",new Vector3(14,.015f,6),new Vector3(2,.06f,2));
            Asset("Chain_Metal",new Vector3(17.5f,2,10),new Vector3(.3f,2.6f,.3f));
            var keyLight=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Light>()).FirstOrDefault(l=>l.type==LightType.Directional);
            if(keyLight){keyLight.intensity=.65f;keyLight.color=new Color(.68f,.77f,1);}
            RenderSettings.ambientLight=new Color(.28f,.32f,.40f);RenderSettings.fog=false;
            var player=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<StarterAssets.ThirdPersonController>()).Single();
            var cc=player.GetComponent<CharacterController>();bool enabled=cc.enabled;cc.enabled=false;player.transform.SetPositionAndRotation(new Vector3(0,.18f,-10),Quaternion.identity);cc.enabled=enabled;
            var marker=scene.GetRootGameObjects().Single(g=>g.name=="InicioInterior");marker.transform.position=new Vector3(0,.18f,-10);
            Physics.SyncTransforms();
            var exit=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<VenusStructureDoor>()).Single(d=>d.isReturn);
            if(exit.destinationScene!="FaseVenus"||exit.arrivalMarker!="Retorno - Venus_Fortaleza")throw new InvalidOperationException("Retorno da Fortaleza alterado.");
            var groundPoints=new[]{new Vector3(0,1,-10),new Vector3(-4,1,-13),new Vector3(0,1,-4),new Vector3(0,1,3),new Vector3(0,1,9),new Vector3(0,1,14),new Vector3(-14,1,5),new Vector3(14,1,5)};
            foreach(var p in groundPoints)if(!Physics.Raycast(p,Vector3.down,2,~0,QueryTriggerInteraction.Ignore))throw new InvalidOperationException("Piso ausente em "+p);
            // Confirm the central doorway is tall and wide enough for the player.
            foreach(float x in new[]{-.8f,0,.8f})
                if(Physics.Raycast(new Vector3(x,1,-1),Vector3.forward,4,~0,QueryTriggerInteraction.Ignore))throw new InvalidOperationException("Portal central obstruido em x="+x);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Debug.Log("Fortaleza Gridness: "+instances+" prefabs instalados, piso e passagem central verificados, retorno preservado.");
        }
        finally {EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(main);}
    }
    static Transform Asset(string name,Vector3 basePoint,Vector3 size,float yaw=0)
    {
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(Pack+"/Prefabs/"+name+".prefab");if(!source)throw new InvalidOperationException("Prefab ausente: "+name);
        var anchor=new GameObject(name+" - Gridness").transform;anchor.SetParent(dungeon,false);
        var obj=(GameObject)PrefabUtility.InstantiatePrefab(source,anchor);
        var renderers=obj.GetComponentsInChildren<MeshRenderer>();var bounds=BoundsOf(renderers);
        obj.transform.localScale=Vector3.Scale(obj.transform.localScale,new Vector3(size.x/Mathf.Max(.001f,bounds.size.x),size.y/Mathf.Max(.001f,bounds.size.y),size.z/Mathf.Max(.001f,bounds.size.z)));
        bounds=BoundsOf(renderers);obj.transform.position+=new Vector3(-bounds.center.x,-bounds.min.y,-bounds.center.z);
        foreach(var renderer in renderers)renderer.sharedMaterials=renderer.sharedMaterials.Select(Convert).ToArray();
        foreach(var filter in obj.GetComponentsInChildren<MeshFilter>())
        {if(!filter.sharedMesh)continue;var collider=filter.GetComponent<Collider>();if(!collider)filter.gameObject.AddComponent<MeshCollider>().sharedMesh=filter.sharedMesh;}
        anchor.SetPositionAndRotation(basePoint,Quaternion.Euler(0,yaw,0));instances++;return anchor;
    }
    static Bounds BoundsOf(MeshRenderer[] rr)
    {
        bool first=true;Bounds result=default;
        foreach(var r in rr){var b=r.GetComponent<MeshFilter>().sharedMesh.bounds;
            for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
            {var p=r.transform.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z)));if(first){result=new Bounds(p,Vector3.zero);first=false;}else result.Encapsulate(p);}}
        return result;
    }
    static Material Convert(Material source)
    {
        if(!source)return null;if(Converted.TryGetValue(source,out var cached))return cached;
        string path=Materials+"/"+source.name+" - URP.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        var texture=source.HasProperty("_MainTex")?source.GetTexture("_MainTex"):source.mainTexture;
        m.SetTexture("_BaseMap",texture);m.SetColor("_BaseColor",source.HasProperty("_Color")?source.GetColor("_Color"):Color.white);m.SetFloat("_Smoothness",.1f);m.SetFloat("_Metallic",0);
        EditorUtility.SetDirty(m);Converted[source]=m;return m;
    }
    static void Torch(Vector3 position,float yaw)
    {
        var torch=Asset("Torch.001",position,new Vector3(.5f,1.2f,.65f),yaw);
        var lamp=new GameObject("Luz quente da tocha").AddComponent<Light>();lamp.transform.SetParent(torch,false);lamp.transform.localPosition=new Vector3(0,1.2f,-.2f);lamp.type=LightType.Point;lamp.color=new Color(1,.48f,.15f);lamp.intensity=2.5f;lamp.range=8;lamp.shadows=LightShadows.None;
        var flamePrefab=AssetDatabase.LoadAssetAtPath<GameObject>(Pack+"/VFX/Fire_Effect.prefab");
        if(flamePrefab)
        {
            var flame=(GameObject)PrefabUtility.InstantiatePrefab(flamePrefab,torch);flame.transform.localPosition=new Vector3(0,1.1f,0);flame.transform.localScale=Vector3.one*.55f;
            foreach(var r in flame.GetComponentsInChildren<ParticleSystemRenderer>())
            {
                var original=r.sharedMaterial;if(!original)continue;
                string path=Materials+"/Fogo - URP.mat";var fire=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!fire)
                {
                    fire=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                    fire.SetTexture("_BaseMap",original.HasProperty("_MainTex")?original.GetTexture("_MainTex"):original.mainTexture);
                    fire.SetColor("_BaseColor",Color.white);fire.SetFloat("_Surface",1);fire.SetFloat("_Blend",2);fire.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);fire.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.One);fire.SetFloat("_ZWrite",0);fire.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");fire.renderQueue=3000;AssetDatabase.CreateAsset(fire,path);
                }
                r.sharedMaterial=fire;
            }
        }
    }
}

