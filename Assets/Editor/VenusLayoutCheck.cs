using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class VenusLayoutCheck
{
    [MenuItem("Tools/Venus/Finalizar e conferir layout")]
    public static void Check()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var layout=scene.GetRootGameObjects().Single(g=>g.name=="Venus - Layout da referencia");
        var portal=scene.GetRootGameObjects().FirstOrDefault(g=>g.name.StartsWith("Portal /"));
        if(portal)
        {
            Undo.RecordObject(portal.transform,"Dimensionar portal na entrada");
            var rr=portal.GetComponentsInChildren<Renderer>();
            if(rr.Length>0)
            {
                var b=rr[0].bounds; foreach(var r in rr.Skip(1)) b.Encapsulate(r.bounds);
                portal.transform.localScale*=Mathf.Min(4.5f/Mathf.Max(b.size.x,b.size.z),6/b.size.y);
                b=rr[0].bounds;foreach(var r in rr.Skip(1)) b.Encapsulate(r.bounds);
                portal.transform.position+=new Vector3(-7-b.center.x,2.05f-b.min.y,-63-b.center.z);
            }
        }
        Physics.SyncTransforms();
        var problems=new List<string>();int checkedPoints=0;
        foreach(Transform bridge in layout.transform)
        {
            if(!bridge.name.StartsWith("Ponte -"))continue;
            var deck=bridge.Find("Passagem 8m");
            for(int i=0;i<=20;i++)
            {
                var p=bridge.TransformPoint(new Vector3(0,1,Mathf.Lerp(-deck.localScale.z*.5f,deck.localScale.z*.5f,i/20f)));
                checkedPoints++;
                if(!Physics.Raycast(p,Vector3.down,out var hit,2f,~0,QueryTriggerInteraction.Ignore)) problems.Add(bridge.name+" sem piso no ponto "+i);
            }
        }
        var stairs=layout.transform.Find("Escadaria - Inicio para Torre");
        var ramp=stairs.Find("Colisao continua da escada");
        var rampCollider=ramp.GetComponent<BoxCollider>();
        for(int i=0;i<=30;i++)
        {
            var p=ramp.TransformPoint(new Vector3(0,1,Mathf.Lerp(-rampCollider.size.z*.48f,rampCollider.size.z*.48f,i/30f)));
            checkedPoints++; if(!Physics.Raycast(p,Vector3.down,out var hit,2,~0,QueryTriggerInteraction.Ignore))problems.Add("Escada sem apoio no ponto "+i);
        }
        var player=scene.GetRootGameObjects().FirstOrDefault(g=>g.name.StartsWith("Player /"));
        if(player)
        {
            var p=player.transform.position+Vector3.up*3;
            var hits=Physics.RaycastAll(p,Vector3.down,12,~0,QueryTriggerInteraction.Ignore).Where(h=>!h.collider.transform.IsChildOf(player.transform)).OrderBy(h=>h.distance).ToArray();
            if(hits.Length==0 || !hits.Any(h=>h.collider.name=="00 - Inicio"))problems.Add("Inicio sem plataforma abaixo do jogador.");
            Debug.Log("Inicio Venus: jogador="+player.transform.position+"; componentes="+string.Join(",",player.GetComponentsInChildren<MonoBehaviour>().Where(m=>m).Select(m=>m.GetType().Name)));
        }
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Debug.Log("Conferencia layout Venus: "+checkedPoints+" pontos de apoio, "+problems.Count+" falhas. "+string.Join("; ",problems));
        if(problems.Count>0)throw new InvalidOperationException(string.Join("; ",problems));
    }
}
