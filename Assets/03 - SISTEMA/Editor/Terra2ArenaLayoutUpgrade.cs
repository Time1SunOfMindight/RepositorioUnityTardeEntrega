using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

[InitializeOnLoad]
public static class Terra2ArenaLayoutUpgrade
{
    static double ready;
    const string Folder="Assets/02 - CENARIOS/Terra2/ArenaUpgrade";
    static Terra2ArenaLayoutUpgrade(){ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(!File.Exists("Logs/Terra2ArenaLayout.request")){EditorApplication.update-=Poll;return;}
        if(EditorApplication.timeSinceStartup<ready||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        EditorApplication.update-=Poll;File.Delete("Logs/Terra2ArenaLayout.request");try{Build();}catch(Exception ex){File.WriteAllText("Logs/Terra2ArenaLayout-report.txt",ex.ToString());Debug.LogException(ex);}
    }
    static float Radius(MeshFilter filter,Vector3 center){float radius=0;foreach(var v in filter.sharedMesh.vertices){var p=filter.transform.TransformPoint(v)-center;p.y=0;radius=Mathf.Max(radius,p.magnitude);}return radius;}
    static void Label(string value,Transform parent,Vector3 pos)
    {
        var g=new GameObject("Indicação do puzzle superior",typeof(TextMeshPro),typeof(Terra2FacingCamera));g.transform.SetParent(parent,false);g.transform.position=pos;g.transform.rotation=Camera.main.transform.rotation;var t=g.GetComponent<TextMeshPro>();t.font=Resources.Load<TMP_FontAsset>("Fonts/Basic SDF");t.text=value;t.fontSize=1.6f;t.alignment=TextAlignmentOptions.Center;t.rectTransform.sizeDelta=new Vector2(6,2);t.color=Color.white;
    }
    static void Build()
    {
        Directory.CreateDirectory(Folder);var scene=EditorSceneManager.OpenScene("Assets/Scenes/FaseTerra2.unity");var puzzle=UnityEngine.Object.FindAnyObjectByType<Terra2MoleculePuzzle>();var zone=UnityEngine.Object.FindAnyObjectByType<Terra2InfectedZone>();var field=UnityEngine.Object.FindAnyObjectByType<Terra2NeutralizationField>();
        puzzle.transform.position=new Vector3(-29,8,57);EditorUtility.SetDirty(puzzle.transform);
        var layout=scene.GetRootGameObjects().First(g=>g.name=="Percurso / plataformas da referência");var marker=layout.transform.Find("Marco 1");if(marker!=null)marker.position=new Vector3(-29,8.09f,54);
        foreach(var old in scene.GetRootGameObjects().Where(g=>g.name=="Indicação do puzzle superior"||g.name=="Checkpoint / puzzle superior"))UnityEngine.Object.DestroyImmediate(old);
        Label("PUZZLE NA PLATAFORMA SUPERIOR\nSiga a passarela até os pilares",null,new Vector3(-29,7,37.5f));
        var checkpoint=new GameObject("Checkpoint / puzzle superior",typeof(BoxCollider),typeof(Terra2Checkpoint));checkpoint.transform.position=new Vector3(-29,9,54);checkpoint.GetComponent<BoxCollider>().isTrigger=true;checkpoint.GetComponent<BoxCollider>().size=new Vector3(6,3,5);checkpoint.GetComponent<Terra2Checkpoint>().safePosition=new Vector3(-29,8.12f,54);
        var center=zone.transform.position;var floor=layout.GetComponentsInChildren<MeshFilter>().First(f=>f.name=="Plataforma-2 / piso");float oldRadius=Radius(floor,center);float factor=13/oldRadius;
        foreach(var filter in layout.GetComponentsInChildren<MeshFilter>().Where(f=>f.name=="Plataforma-2 / piso"||f.name=="Plataforma-2 / rocha"))
        {
            var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);mesh.name=filter.name+" / arena ampliada";var vertices=mesh.vertices;
            for(int i=0;i<vertices.Length;i++){var p=filter.transform.TransformPoint(vertices[i]);p.x=center.x+(p.x-center.x)*factor;p.z=center.z+(p.z-center.z)*factor;vertices[i]=filter.transform.InverseTransformPoint(p);}
            mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateBounds();var path=AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+(filter.name.EndsWith("piso")?"Piso":"Rocha")+".asset");AssetDatabase.CreateAsset(mesh,path);filter.sharedMesh=mesh;var collider=filter.GetComponent<MeshCollider>();if(collider!=null){collider.sharedMesh=null;collider.sharedMesh=mesh;}
        }
        foreach(Transform border in layout.transform.Cast<Transform>().Where(t=>t.name=="Plataforma-2 / borda")){var p=border.position;p.x=center.x+(p.x-center.x)*factor;p.z=center.z+(p.z-center.z)*factor;border.position=p;var size=border.localScale;size.z*=factor;border.localScale=size;}
        foreach(Transform rail in layout.transform.Cast<Transform>().ToArray())
        {
            bool bridge=(rail.name.StartsWith("1-2 /")||rail.name.StartsWith("2-3 /"))&&(rail.name.EndsWith("guarda-corpo")||rail.name.EndsWith("poste"));var offset=rail.position-center;offset.y=0;if(bridge&&offset.magnitude<12.8f)UnityEngine.Object.DestroyImmediate(rail.gameObject);
        }
        var exit=layout.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("2-3 / travessia do rio / tablado ")).OrderBy(t=>Vector2.Distance(new Vector2(t.position.x,t.position.z),new Vector2(center.x,center.z))).First(t=>Vector2.Distance(new Vector2(t.position.x,t.position.z),new Vector2(center.x,center.z))>15);
        zone.exitBarrier.transform.SetPositionAndRotation(exit.position+Vector3.up*2.1f,exit.rotation);
        var checkpoint2=layout.GetComponentsInChildren<Terra2Checkpoint>().First(c=>Vector3.Distance(c.safePosition,center)<1);checkpoint2.safePosition=center+new Vector3(-9,.12f,-2);checkpoint2.GetComponent<BoxCollider>().size=new Vector3(22,3,22);EditorUtility.SetDirty(checkpoint2);
        field.transform.position=center+new Vector3(7.5f,0,-1.5f);field.radius=3.7f;field.chargeDuration=1.05f;field.automaticPulses=true;field.pulseInterval=6;field.cooldown=4;
        var line=(LineRenderer)field.ring;for(int i=0;i<line.positionCount;i++){float a=i*Mathf.PI*2/line.positionCount;line.SetPosition(i,new Vector3(Mathf.Cos(a)*field.radius,0,Mathf.Sin(a)*field.radius));}
        var electricity=field.fieldCenter.GetComponent<Terra2ElectricalShock>();if(electricity==null)electricity=field.fieldCenter.gameObject.AddComponent<Terra2ElectricalShock>();electricity.field=field;
        var offsets=new[]{new Vector3(-6,0,3),new Vector3(6,0,3),new Vector3(0,0,-6.5f)};
        for(int i=0;i<zone.enemies.Length;i++){var enemy=zone.enemies[i];enemy.transform.position=center+offsets[i]+Vector3.up*.12f;enemy.home=enemy.transform.position;enemy.patrolA=enemy.home;enemy.patrolB=center+Quaternion.Euler(0,25,0)*offsets[i]*.85f+Vector3.up*.12f;enemy.arenaRadius=11;enemy.detectionRange=16;EditorUtility.SetDirty(enemy);}
        foreach(Transform decoration in zone.corruption.transform.Cast<Transform>()){var p=decoration.localPosition;p.x*=factor;p.z*=factor;decoration.localPosition=p;}
        foreach(var label in field.GetComponentsInChildren<TMP_Text>(true)){label.text="CAMPO ELETRIFICADO\nAmarelo: aviso | Azul: choque\nQ: esquiva | E: antecipar descarga";label.rectTransform.sizeDelta=new Vector2(7,2.4f);label.fontSize=1.3f;EditorUtility.SetDirty(label);}
        Physics.SyncTransforms();foreach(var p in new[]{puzzle.transform.position,center+new Vector3(10,.12f,0),center+new Vector3(-10,.12f,0),center+new Vector3(0,.12f,10),center+new Vector3(0,.12f,-10)})if(!Physics.Raycast(p+Vector3.up*.4f,Vector3.down,.8f,1,QueryTriggerInteraction.Ignore))throw new Exception("Área sem chão em "+p);
        EditorUtility.SetDirty(field);EditorUtility.SetDirty(zone);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        File.WriteAllText("Logs/Terra2ArenaLayout-report.txt","SUCCESS\nPuzzle movido para a plataforma superior com pilares.\nArena 2 ampliada de raio "+oldRadius.ToString("F1")+"m para 13m; bordas, saída, checkpoint e patrulhas ajustados.\nÁrea elétrica: aviso amarelo, descarga azul com raios/som/clarão, dano ao jogador, proteção pela esquiva, neutralização dos inimigos e pulsos a cada 6 segundos.");
    }
}
