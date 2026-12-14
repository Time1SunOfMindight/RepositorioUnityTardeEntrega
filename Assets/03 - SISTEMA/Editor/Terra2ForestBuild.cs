using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;

[InitializeOnLoad]
public static class Terra2ForestBuild
{
    static double ready;
    const string Folder="Assets/02 - CENARIOS/Terra2/Forest";
    static Terra2ForestBuild(){ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(!File.Exists("Logs/Terra2Forest.request")){EditorApplication.update-=Poll;return;}
        if(EditorApplication.timeSinceStartup<ready||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        EditorApplication.update-=Poll;File.Delete("Logs/Terra2Forest.request");try{Build();}catch(Exception ex){File.WriteAllText("Logs/Terra2Forest-report.txt",ex.ToString());Debug.LogException(ex);}
    }
    static Material Mat(string name,Color color)
    {
        var path=Folder+"/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}mat.SetColor("_BaseColor",color);mat.SetFloat("_Smoothness",.28f);EditorUtility.SetDirty(mat);return mat;
    }
    static GameObject Part(string name,PrimitiveType shape,Transform parent,Vector3 pos,Vector3 size,Material mat,bool solid=true)
    {
        var g=GameObject.CreatePrimitive(shape);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=mat;if(!solid)UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());return g;
    }
    static void Build()
    {
        Directory.CreateDirectory(Folder);
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/FaseTerra2.unity",OpenSceneMode.Single);
        foreach(var previous in scene.GetRootGameObjects().Where(g=>g.name=="Bosque de outono / árvores do Lobby"||g.name=="Alavanca / visão das ruínas"||g.name=="Luzes do percurso")) UnityEngine.Object.DestroyImmediate(previous);
        var layout=scene.GetRootGameObjects().First(g=>g.name=="Percurso / plataformas da referência");
        foreach(Transform t in layout.transform.Cast<Transform>().ToArray())if(t.name.StartsWith("Árvore /"))UnityEngine.Object.DestroyImmediate(t.gameObject);
        var lobby=EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity",OpenSceneMode.Additive);
        var original=lobby.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).First(t=>t.name.StartsWith("CommonTree_Autumn_2",StringComparison.OrdinalIgnoreCase)&&t.GetComponentsInChildren<Renderer>().Length>0);
        SceneManager.SetActiveScene(scene);
        var template=UnityEngine.Object.Instantiate(original.gameObject);template.name="Árvore de outono / Lobby";template.transform.SetParent(null,true);template.transform.position=Vector3.zero;template.transform.rotation=original.rotation;template.transform.localScale=original.lossyScale;
        foreach(var c in template.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
        var prefab=PrefabUtility.SaveAsPrefabAsset(template,Folder+"/Arvore-do-Lobby.prefab");UnityEngine.Object.DestroyImmediate(template);EditorSceneManager.CloseScene(lobby,true);
        var forest=new GameObject("Bosque de outono / árvores do Lobby").transform;
        Physics.SyncTransforms();var random=new System.Random(73);var planted=new List<Vector3>();int attempts=0;
        while(planted.Count<58&&attempts++<6000)
        {
            float x=(float)(random.NextDouble()*125-65),z=(float)(random.NextDouble()*125-59);var origin=new Vector3(x,40,z);
            if(!Physics.Raycast(origin,Vector3.down,out var hit,70,1,QueryTriggerInteraction.Ignore)||hit.normal.y<.72f)continue;
            if(hit.collider.transform.IsChildOf(layout.transform)||planted.Any(p=>Vector2.Distance(new Vector2(p.x,p.z),new Vector2(x,z))<4.8f))continue;
            if(InWater(hit.point,layout))continue;
            // Keep the approaches to the platforms and the player's view clear.
            if(Vector3.Distance(hit.point,new Vector3(-54,0,34))<9)continue;
            var tree=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);tree.transform.SetParent(forest,true);tree.transform.position=hit.point;
            var renderers=tree.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            float height=7.5f+(float)random.NextDouble()*4.5f;tree.transform.localScale*=height/Mathf.Max(.1f,bounds.size.y);tree.transform.rotation=Quaternion.Euler(0,(float)random.NextDouble()*360,0)*prefab.transform.rotation;
            bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);tree.transform.position+=Vector3.up*(hit.point.y-bounds.min.y);
            var trunkObject=new GameObject("Tronco / colisão");trunkObject.transform.position=hit.point+Vector3.up*1.4f;trunkObject.transform.SetParent(tree.transform,true);var trunk=trunkObject.AddComponent<CapsuleCollider>();trunk.height=2.8f;trunk.radius=.45f;tree.name="Árvore do Lobby "+(planted.Count+1);planted.Add(hit.point);
        }
        if(planted.Count<20)throw new Exception("Pouco terreno livre para o bosque: "+planted.Count);
        var bronze=Mat("Bronze envelhecido",new Color(.43f,.29f,.14f));var dark=Mat("Pedestal",new Color(.19f,.23f,.22f));var crystal=Mat("Cristal lilás",new Color(.65f,.49f,.95f));crystal.EnableKeyword("_EMISSION");crystal.SetColor("_EmissionColor",new Color(.3f,.15f,.65f));EditorUtility.SetDirty(crystal);
        var lever=new GameObject("Alavanca / visão das ruínas",typeof(Terra2LeverCutscene));lever.transform.position=new Vector3(-51.7f,4,35.6f);
        Part("Pedestal de pedra",PrimitiveType.Cube,lever.transform,new Vector3(0,.35f,0),new Vector3(1.15f,.7f,1.15f),dark);
        Part("Eixo",PrimitiveType.Cylinder,lever.transform,new Vector3(0,.9f,0),new Vector3(.35f,.25f,.35f),bronze);
        var pivot=new GameObject("Braço articulado").transform;pivot.SetParent(lever.transform,false);pivot.localPosition=new Vector3(0,1,0);pivot.localRotation=Quaternion.Euler(25,0,0);
        Part("Haste da alavanca",PrimitiveType.Cylinder,pivot,new Vector3(0,.55f,0),new Vector3(.13f,.55f,.13f),bronze,false);
        Part("Manopla de cristal",PrimitiveType.Sphere,pivot,new Vector3(0,1.12f,0),new Vector3(.32f,.32f,.32f),crystal,false);
        var cutscene=lever.GetComponent<Terra2LeverCutscene>();cutscene.handle=pivot;cutscene.shots=new[]{new Vector3(-44,10,44),new Vector3(-13,17,45),new Vector3(35,22,25),new Vector3(40,17,-25)};cutscene.lookTargets=new[]{new Vector3(-29,5,34),new Vector3(-7,6,28),new Vector3(28,9,12),new Vector3(24,7,-28)};
        var label=new GameObject("Alavanca / título",typeof(TextMeshPro));label.transform.SetParent(lever.transform,false);label.transform.localPosition=new Vector3(0,2.65f,0);label.transform.rotation=Camera.main.transform.rotation;label.AddComponent<Terra2FacingCamera>();var text=label.GetComponent<TextMeshPro>();text.font=Resources.Load<TMP_FontAsset>("Fonts/Basic SDF");text.text="ALAVANCA\n<size=70%>E · Revelar percurso";text.fontSize=1.8f;text.alignment=TextAlignmentOptions.Center;text.rectTransform.sizeDelta=new Vector2(4,1.5f);text.color=Color.white;
        var lights=new GameObject("Luzes do percurso").transform;
        foreach(var pos in new[]{new Vector3(-54,4,34),new Vector3(-29,5,34),new Vector3(-7,6,28),new Vector3(28,9,12),new Vector3(24,7,-28),new Vector3(-29,8,59)})
        {
            var lantern=new GameObject("Marco luminoso").transform;lantern.SetParent(lights,false);lantern.position=pos+new Vector3(-3,0,2);
            Part("Base",PrimitiveType.Cylinder,lantern,new Vector3(0,.5f,0),new Vector3(.28f,.5f,.28f),dark);
            Part("Cristal",PrimitiveType.Sphere,lantern,new Vector3(0,1.15f,0),Vector3.one*.4f,crystal,false);
            var light=lantern.gameObject.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(.70f,.57f,1);light.intensity=2;light.range=5;light.shadows=LightShadows.None;
        }
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=new Color(.45f,.55f,.65f);RenderSettings.fogStartDistance=95;RenderSettings.fogEndDistance=230;
        foreach(var sun in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Light>()).Where(l=>l.type==LightType.Directional)){sun.color=new Color(1,.88f,.72f);sun.intensity=1.25f;}
        Physics.SyncTransforms();if(!Physics.Raycast(lever.transform.position+Vector3.up*.15f,Vector3.down,.5f,1,QueryTriggerInteraction.Ignore))throw new Exception("Alavanca sem plataforma");
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        File.WriteAllText("Logs/Terra2Forest-report.txt","SUCCESS\nPlataformas e passarelas originais restauradas.\n"+planted.Count+" árvores do Lobby, com variação de escala e rotação.\nAlavanca no início: E, cutscene de 8 segundos, Espaço pula; câmera e controle restaurados ao terminar.\n6 marcos lilás e luz de fim de tarde.");
    }
    static bool InWater(Vector3 p,GameObject layout)
    {
        foreach(var filter in layout.GetComponentsInChildren<MeshFilter>())
        {
            if(!filter.name.StartsWith("Rio /"))continue;var mesh=filter.sharedMesh;var v=mesh.vertices;var ids=mesh.triangles;
            for(int i=0;i<ids.Length;i+=3)
            {
                var a=filter.transform.TransformPoint(v[ids[i]]);var b=filter.transform.TransformPoint(v[ids[i+1]]);var c=filter.transform.TransformPoint(v[ids[i+2]]);
                float Cross(Vector3 u,Vector3 w)=>u.x*w.z-u.z*w.x;float d=Cross(b-a,c-a);if(Mathf.Abs(d)<.0001f)continue;float u=Cross(p-a,c-a)/d,w=Cross(b-a,p-a)/d;if(u>=0&&w>=0&&u+w<=1)return true;
            }
        }
        return false;
    }
}
