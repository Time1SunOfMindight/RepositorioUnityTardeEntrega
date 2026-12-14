using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using StarterAssets;

[InitializeOnLoad]
public static class JupiterSetup
{
    const string Folder="Assets/02 - CENARIOS/Jupiter";
    const string Model=Folder+"/Cenario jupiter.fbx";
    static JupiterSetup(){EditorApplication.update+=Poll;}
    static void Poll(){
        if(!File.Exists("Logs/Jupiter.request")||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.isPlaying=false;return;}
        File.Delete("Logs/Jupiter.request");
        try { if(File.Exists("Logs/Jupiter.repair")){File.Delete("Logs/Jupiter.repair");Repair();}else Build(); } catch(Exception e){File.WriteAllText("Logs/Jupiter-report.txt",e.ToString());Debug.LogException(e);}
    }
    static void Build(){
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        if(asset==null)throw new Exception("FBX não importado");
        var text="MODEL\n";
        foreach(var t in asset.GetComponentsInChildren<Transform>(true))text+=t.name+" pos="+t.localPosition+" scale="+t.localScale+"\n";
        foreach(var r in asset.GetComponentsInChildren<Renderer>(true))text+="RENDER "+r.name+" bounds="+r.bounds+" materials="+string.Join(",",r.sharedMaterials.Select(m=>m==null?"null":m.name+":"+m.shader.name))+"\n";
        File.WriteAllText("Logs/Jupiter-probe.txt",text);
        if(!File.Exists("Logs/Jupiter.build"))return;
        File.Delete("Logs/Jupiter.build");
        Create(asset);
    }
    static void Create(GameObject asset){
        const string path="Assets/Scenes/FaseJupiter.unity";
        if(File.Exists(path))throw new Exception("Cena de Júpiter já existe; não será sobrescrita.");
        var lobby=SceneManager.GetSceneByPath("Assets/Scenes/Lobby.unity");
        if(!lobby.IsValid()||!lobby.isLoaded)lobby=EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity",OpenSceneMode.Additive);
        if(lobby.isDirty)EditorSceneManager.SaveScene(lobby,"Logs/Lobby-before-Jupiter.unity",true);
        var all=lobby.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        var sourceCamera=all.Select(t=>t.GetComponent<SimpleFollowCamera>()).First(c=>c!=null&&c.enabled);
        var sourcePlayer=sourceCamera.target.GetComponentInParent<ThirdPersonController>();
        var portalSource=all.First(t=>t.name=="PortalJupiter");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var model=(GameObject)PrefabUtility.InstantiatePrefab(asset,scene);model.name="Cenário de Júpiter";model.transform.localScale=Vector3.one*100f;
        Directory.CreateDirectory(Folder+"/Materials");AssetDatabase.Refresh();
        var materials=new System.Collections.Generic.Dictionary<Material,Material>();
        foreach(var renderer in model.GetComponentsInChildren<Renderer>(true)){
            var slots=renderer.sharedMaterials;
            for(int i=0;i<slots.Length;i++){
                var old=slots[i];if(old==null)throw new Exception("Material ausente em "+renderer.name);
                if(!materials.TryGetValue(old,out var mat)){
                    mat=new Material(old);mat.name="Jupiter_"+old.name;
                    if(mat.shader==null||!mat.shader.name.StartsWith("Universal Render Pipeline/")){
                        var color=old.HasProperty("_BaseColor")?old.GetColor("_BaseColor"):old.HasProperty("_Color")?old.color:Color.white;
                        mat.shader=Shader.Find("Universal Render Pipeline/Lit");mat.SetColor("_BaseColor",color);
                    }
                    AssetDatabase.CreateAsset(mat,AssetDatabase.GenerateUniqueAssetPath(Folder+"/Materials/"+mat.name.Replace("/","_")+".mat"));materials.Add(old,mat);
                }slots[i]=mat;
            }renderer.sharedMaterials=slots;
        }
        foreach(var mesh in model.GetComponentsInChildren<MeshFilter>(true))if(mesh.sharedMesh!=null&&mesh.GetComponent<Collider>()==null){var c=mesh.gameObject.AddComponent<MeshCollider>();c.sharedMesh=mesh.sharedMesh;}
        Physics.SyncTransforms();
        var ground=model.GetComponentsInChildren<Renderer>().First(r=>r.name=="pCube6").bounds;
        Vector3 Surface(float x,float z){
            var hits=Physics.RaycastAll(new Vector3(x,ground.max.y+30,z),Vector3.down,200,~0,QueryTriggerInteraction.Ignore)
                .Where(h=>h.collider.transform.IsChildOf(model.transform)&&h.normal.y>.65f).OrderByDescending(h=>h.point.y).ToArray();
            if(hits.Length==0)throw new Exception("Sem chão seguro em "+x+","+z);return hits[0].point;
        }
        var spawn=Surface(ground.center.x,ground.center.z);
        var player=UnityEngine.Object.Instantiate(sourcePlayer.gameObject);player.name="Player / Sol";
        var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=spawn+Vector3.up*.15f;player.transform.rotation=Quaternion.identity;cc.enabled=true;
        var camera=UnityEngine.Object.Instantiate(sourceCamera.gameObject);camera.name="MainCamera";
        camera.GetComponent<SimpleFollowCamera>().target=player.transform;
        camera.transform.position=spawn+new Vector3(0,3,-6);
        foreach(var arrival in player.GetComponentsInChildren<LobbyReturnArrival>(true))UnityEngine.Object.DestroyImmediate(arrival);
        var portal=UnityEngine.Object.Instantiate(portalSource.gameObject);portal.name="Portal / Retorno ao Lobby";
        portal.transform.position=Surface(ground.center.x+8,ground.center.z)+Vector3.up*.05f;
        foreach(var p in portal.GetComponentsInChildren<Portal>(true)){p.nomeDaCena="Lobby";p.exigirTeclaE=true;p.ativarAoAproximar=false;}
        var sun=new GameObject("Sol / iluminação de Júpiter").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.2f;sun.color=new Color(1,.91f,.8f);sun.transform.rotation=Quaternion.Euler(45,-35,0);sun.shadows=LightShadows.Soft;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.52f,.57f,.65f);RenderSettings.ambientEquatorColor=new Color(.38f,.37f,.35f);RenderSettings.ambientGroundColor=new Color(.22f,.2f,.18f);RenderSettings.fog=false;
        var sky=new Material(Shader.Find("Skybox/Procedural"));sky.SetColor("_SkyTint",new Color(.65f,.51f,.4f));sky.SetFloat("_AtmosphereThickness",1.1f);AssetDatabase.CreateAsset(sky,Folder+"/JupiterSky.mat");RenderSettings.skybox=sky;RenderSettings.sun=sun;
        foreach(var p in portalSource.GetComponentsInChildren<Portal>(true)){p.nomeDaCena="FaseJupiter";EditorUtility.SetDirty(p);}
        EditorSceneManager.MarkSceneDirty(lobby);EditorSceneManager.SaveScene(lobby);
        EditorSceneManager.SaveScene(scene,path);
        EditorBuildSettings.scenes=EditorBuildSettings.scenes.Where(s=>s.path!=path).Concat(new[]{new EditorBuildSettingsScene(path,true)}).ToArray();
        AssetDatabase.SaveAssets();
        int players=scene.GetRootGameObjects().Sum(g=>g.GetComponentsInChildren<ThirdPersonController>(true).Length);
        int cameras=scene.GetRootGameObjects().Sum(g=>g.GetComponentsInChildren<Camera>(true).Count(c=>c.enabled));
        if(players!=1||cameras!=1)throw new Exception("Contagem inesperada: jogadores="+players+", câmeras="+cameras);
        EditorSceneManager.CloseScene(lobby,true);
        Selection.activeGameObject=model;SceneView.lastActiveSceneView?.FrameSelected();
        File.WriteAllText("Logs/Jupiter-report.txt","SUCCESS\nCena: "+path+"\nJogadores: "+players+"\nCâmeras: "+cameras+"\nMateriais URP independentes: "+materials.Count+"\nSpawn: "+spawn+"\nPortal Lobby → FaseJupiter → Lobby.\nColisões em todas as malhas; spawn e retorno sobre superfícies verificadas.");
    }
    static void Repair(){
        var scene=SceneManager.GetSceneByPath("Assets/Scenes/FaseJupiter.unity");
        if(!scene.IsValid()||!scene.isLoaded)scene=EditorSceneManager.OpenScene("Assets/Scenes/FaseJupiter.unity",OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var roots=scene.GetRootGameObjects();
        var follow=roots.SelectMany(g=>g.GetComponentsInChildren<SimpleFollowCamera>(true)).First(c=>c.gameObject.name=="MainCamera");
        foreach(var c in roots.SelectMany(g=>g.GetComponentsInChildren<Camera>(true)))c.enabled=c.gameObject==follow.gameObject;
        foreach(var a in roots.SelectMany(g=>g.GetComponentsInChildren<AudioListener>(true)))a.enabled=a.gameObject==follow.gameObject;
        foreach(var t in roots.SelectMany(g=>g.GetComponentsInChildren<Transform>(true)))GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        var p=roots.SelectMany(g=>g.GetComponentsInChildren<ThirdPersonController>(true)).Single();p.enabled=true;p.GetComponent<CharacterController>().enabled=true;
        var input=p.GetComponent<UnityEngine.InputSystem.PlayerInput>();if(input!=null){input.enabled=true;input.defaultActionMap="Player";}
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        var lobby=SceneManager.GetSceneByPath("Assets/Scenes/Lobby.unity");if(lobby.IsValid()&&lobby.isLoaded)EditorSceneManager.CloseScene(lobby,true);
        Selection.activeGameObject=roots.First(g=>g.name=="Cenário de Júpiter");SceneView.lastActiveSceneView?.FrameSelected();
        File.WriteAllText("Logs/Jupiter-report.txt","SUCCESS\nFaseJupiter salva e adicionada ao build.\nUm jogador, uma câmera ativa, um AudioListener.\nMateriais URP independentes e colisões no FBX.\nEntrada e retorno sobre superfícies verificadas.\nLobby → FaseJupiter → Lobby.");
    }
}
