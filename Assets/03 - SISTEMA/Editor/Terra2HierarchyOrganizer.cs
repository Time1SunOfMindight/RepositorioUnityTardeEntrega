using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class Terra2HierarchyOrganizer
{
    const string ScenePath="Assets/Scenes/FaseTerra2.unity";
    const string Request="Logs/Terra2HierarchyOrganizer.request";
    const string Report="Logs/Terra2HierarchyOrganizer-report.txt";
    static readonly string[] Categories={"01 - JOGADOR E CAMERAS","02 - CENARIO E NATUREZA","03 - PLATAFORMAS E PONTES","04 - DESAFIOS E PORTOES","05 - NPCS E CUTSCENES","06 - ILUMINACAO E EFEITOS","07 - INTERFACE E SISTEMAS","08 - COLISOES E CHECKPOINTS","09 - OUTROS OBJETOS"};
    static Terra2HierarchyOrganizer(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(!File.Exists(Request)){EditorApplication.update-=Poll;return;}
        if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)return;
        var scene=SceneManager.GetSceneByPath(ScenePath);if(!scene.IsValid() || !scene.isLoaded)return;
        try{Organize(scene);File.Delete(Request);}
        catch(Exception e){File.WriteAllText(Report,"FAILURE\n"+e);File.Delete(Request);Debug.LogException(e);}
    }
    [MenuItem("Tools/Terra 2/Organizar Hierarchy")]
    public static void OrganizeOpenScene()
    {
        var scene=SceneManager.GetSceneByPath(ScenePath);
        if(!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode){Debug.LogWarning("Abra a FaseTerra2 fora do Play para organizar a Hierarchy.");return;}
        Organize(scene);
    }
    static Transform Group(Scene scene,string name,Transform parent,List<GameObject> created)
    {
        Transform found=parent==null?scene.GetRootGameObjects().Where(g=>g.name==name).Select(g=>g.transform).FirstOrDefault():parent.Cast<Transform>().FirstOrDefault(t=>t.name==name);
        if(found!=null)return found;
        var go=new GameObject(name);SceneManager.MoveGameObjectToScene(go,scene);Undo.RegisterCreatedObjectUndo(go,"Organizar Hierarchy");
        if(parent!=null)go.transform.SetParent(parent,false);
        created.Add(go);return go.transform;
    }
    static void Move(Transform child,Transform parent)
    {
        if(child.parent==parent)return;
        Undo.SetTransformParent(child,parent,"Organizar Hierarchy");
        EditorUtility.SetDirty(child);
    }
    static int Category(GameObject g)
    {
        string n=g.name.ToLowerInvariant();
        if(n.Contains("checkpoint") || n.Contains("bordas invis") || n.Contains("colis"))return 7;
        if(n.Contains("alavanca") || n.Contains("npc") || n.Contains("guardião") || n.Contains("cutscene"))return 4;
        if(g.GetComponent<Camera>()!=null || g.CompareTag("Player") || n.Contains("playerarmature"))return 0;
        if(g.GetComponent<Canvas>()!=null || g.GetComponent<UnityEngine.EventSystems.EventSystem>()!=null || n.Contains("ui_") || n.Contains("input") || n.Contains("accessib") || n.Contains("acessib"))return 6;
        if(n.Contains("moléculas / puzzle") || n.Contains("campo de neutral") || n.Contains("purificador") || n.StartsWith("passagem") || g.GetComponent<Portal>()!=null || n.Contains("portal do templo"))return 3;
        if(n.Contains("percurso /") || n.Contains("ponte final"))return 2;
        if(g.GetComponent<Light>()!=null || n.Contains("lighting") || n.Contains("luzes") || n.Contains("efeito"))return 5;
        if(n.Contains("terrain") || n.Contains("chao de preenchimento") || n.Contains("chão") || n.Contains("bosque") || n.Contains("ilhas") || n.Contains("oceano") || n.Contains("floresta") || n.Contains("montanh") || n.Contains("templo"))return 1;
        if(g.GetComponentsInChildren<Renderer>(true).Length>0)return 1;
        return 8;
    }
    static void Organize(Scene scene)
    {
        Directory.CreateDirectory("Logs");
        var roots=scene.GetRootGameObjects();
        var originals=roots.SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        var poses=originals.ToDictionary(t=>t,t=>t.localToWorldMatrix);
        var states=originals.ToDictionary(t=>t,t=>t.gameObject.activeSelf);
        string backup="Logs/FaseTerra2-before-hierarchy-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity";
        if(!EditorSceneManager.SaveScene(scene,backup,true))throw new IOException("Não foi possível salvar a cópia de segurança.");
        Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Organizar Hierarchy / Terra 2");
        var created=new List<GameObject>();
        try
        {
            var groups=Categories.Select(n=>Group(scene,n,null,created)).ToArray();
            var categorySet=new HashSet<string>(Categories);
            foreach(var root in roots)if(!categorySet.Contains(root.name))Move(root.transform,groups[Category(root)]);
            var terrain=Group(scene,"01 - Terreno e preenchimento",groups[1],created);
            var vegetation=Group(scene,"02 - Arvores e ilhas",groups[1],created);
            var scenery=Group(scene,"03 - Agua e construcoes",groups[1],created);
            foreach(var t in groups[1].Cast<Transform>().ToArray())
            {
                if(t==terrain || t==vegetation || t==scenery)continue;
                string n=t.name.ToLowerInvariant();
                Move(t,n.Contains("terrain") || n.Contains("preenchimento")?terrain:n.Contains("bosque") || n.Contains("floresta") || n.Contains("ilhas")?vegetation:scenery);
            }
            var layout=originals.FirstOrDefault(t=>t.name=="Percurso / plataformas da referência");
            if(layout!=null)OrganizeLayout(scene,layout,created);
            for(int i=0;i<groups.Length;i++)groups[i].SetSiblingIndex(i);
            foreach(var t in originals)
            {
                if(t==null)throw new Exception("Um objeto original foi removido.");
                var before=poses[t];var after=t.localToWorldMatrix;
                for(int i=0;i<16;i++)if(Mathf.Abs(before[i]-after[i])>.002f)throw new Exception("Transformação alterada: "+t.name);
                if(t.gameObject.activeSelf!=states[t])throw new Exception("Estado ativo alterado: "+t.name);
            }
            Undo.CollapseUndoOperations(undo);EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException("Não foi possível salvar a cena organizada.");
            File.WriteAllText(Report,"SUCCESS\nObjetos originais preservados: "+originals.Length+"\nGrupos criados: "+created.Count+"\nPosições, rotações, escalas e estados ativos verificados.\nBackup: "+backup+"\n\n"+string.Join("\n",groups.Select(g=>g.name+" ("+g.childCount+")")));
            Selection.activeGameObject=groups[2].gameObject;EditorApplication.RepaintHierarchyWindow();
            Debug.Log("Hierarchy da Terra 2 organizada. "+originals.Length+" objetos preservados; "+created.Count+" grupos. Desfazer disponível com Ctrl+Z.");
        }
        catch{Undo.RevertAllDownToGroup(undo);throw;}
    }
    static void OrganizeLayout(Scene scene,Transform layout,List<GameObject> created)
    {
        string[] labels={"00 - Inicio","01 - Plataforma 1 / puzzle","02 - Plataforma 2 / arena eletrica","03 - Plataforma 3 / purificador","04 - Plataforma 4 / templo","05 - Santuario opcional","06 - Pontes","07 - Marcos e checkpoints","08 - Rio"};
        var before=layout.Cast<Transform>().ToArray();var groups=labels.Select(n=>Group(scene,n,layout,created)).ToArray();
        foreach(var t in before)
        {
            if(labels.Contains(t.name))continue;string n=t.name;
            int group=n.StartsWith("Início /")?0:n.StartsWith("Plataforma-1")?1:n.StartsWith("Plataforma-2")?2:n.StartsWith("Plataforma-3")?3:n.StartsWith("Arena-4")?4:n.StartsWith("Santuário")?5:n.StartsWith("Início-1") || n.StartsWith("1-2 /") || n.StartsWith("2-3 /") || n.StartsWith("3-4 /") || n.StartsWith("1-Santuário")?6:n=="Rio"?8:7;
            Move(t,groups[group]);
        }
        var bridgeNames=new[]{"01 - Inicio ate plataforma 1","02 - Plataforma 1 ate 2","03 - Plataforma 2 ate 3","04 - Plataforma 3 ate 4","05 - Acesso ao santuario"};
        var bridgeItems=groups[6].Cast<Transform>().ToArray();var bridges=bridgeNames.Select(n=>Group(scene,n,groups[6],created)).ToArray();
        foreach(var t in bridgeItems)
        {
            if(bridgeNames.Contains(t.name))continue;string n=t.name;
            int i=n.StartsWith("Início-1")?0:n.StartsWith("1-2 /")?1:n.StartsWith("2-3 /")?2:n.StartsWith("3-4 /")?3:4;Move(t,bridges[i]);
        }
        for(int i=0;i<bridges.Length;i++)
        {
            var items=bridges[i].Cast<Transform>().ToArray();
            var floor=Group(scene,"01 - Tablado",bridges[i],created);var rails=Group(scene,"02 - Guarda-corpos",bridges[i],created);var posts=Group(scene,"03 - Postes",bridges[i],created);
            foreach(var t in items){if(t==floor || t==rails || t==posts)continue;Move(t,t.name.Contains("guarda-corpo")?rails:t.name.Contains("poste")?posts:floor);}
        }
    }
}
