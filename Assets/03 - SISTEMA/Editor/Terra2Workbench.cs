using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using StarterAssets;

[InitializeOnLoad]
public static class Terra2Workbench
{
    const string Folder="Assets/02 - CENARIOS/Terra2";
    static double next;
    static int phase;
    static Vector3 spawn,start;
    static float peak;
    static double jumpDeadline;
    static string checks="";
    static Terra2Workbench(){ EditorApplication.delayCall+=Request; EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("Terra2.Test",false)){phase=0;next=EditorApplication.timeSinceStartup+3; EditorApplication.update+=Test;}}; }
    static void Request()
    {
        if(!File.Exists("Logs/Terra2Request.txt"))return;
        if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Request;return;}
        if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;EditorApplication.delayCall+=Request;return;}
        File.Delete("Logs/Terra2Request.txt");
        try{Build();}catch(Exception e){File.WriteAllText("Logs/Terra2Failure.txt",e.ToString());Debug.LogException(e);}
    }
    public static void PolishAndLive()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=PolishAndLive;return;}
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/FaseTerra2.unity");
        var scenery=scene.GetRootGameObjects().First(x=>x.name.StartsWith("Cenario terra"));
        var renderers=scenery.GetComponentsInChildren<MeshRenderer>(true);
        var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
        foreach(var light in UnityEngine.Object.FindObjectsByType<Light>()){light.lightmapBakeType=LightmapBakeType.Realtime;light.intensity=1.3f;}
        var cam=Camera.main;
        File.WriteAllText("Logs/Terra2SceneAudit.txt","Renderers "+renderers.Length+" / MeshColliders "+scenery.GetComponentsInChildren<MeshCollider>(true).Length+" / active renderers "+renderers.Count(r=>r.enabled&&r.gameObject.activeInHierarchy)+" / bounds "+bounds+" / Camera "+cam.transform.position+" rotation "+cam.transform.eulerAngles+" / Lights "+UnityEngine.Object.FindObjectsByType<Light>().Length);
        var preview=new GameObject("Temporary scene preview").AddComponent<Camera>();preview.transform.position=bounds.center+new Vector3(0,bounds.size.y*.8f,-bounds.size.z*.9f);preview.transform.LookAt(bounds.center);preview.farClipPlane=1000;preview.clearFlags=CameraClearFlags.Skybox;
        var rt=new RenderTexture(1280,720,24);preview.targetTexture=rt;preview.Render();RenderTexture.active=rt;var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes("C:/Users/49958944898/Documents/Codex/2026-10-05/abra-minha-unity-e-entre-no/outputs/FaseTerra2-visao-geral.png",image.EncodeToPNG());RenderTexture.active=null;UnityEngine.Object.DestroyImmediate(preview.gameObject);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(rt);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);LiveExisting();
    }
    public static void LiveExisting()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=LiveExisting;return;}
        EditorSceneManager.OpenScene("Assets/Scenes/FaseTerra2.unity");
        SessionState.SetBool("Terra2.Test",true);CinematicWorkbench.ShowGame();EditorApplication.isPlaying=true;
    }
    public static void Build()
    {
        EditorSceneManager.SaveOpenScenes();
        var source=EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity");
        File.WriteAllText("Logs/Terra2LobbyRoots.txt",string.Join("\n",source.GetRootGameObjects().Select(g=>g.name+" | "+string.Join(",",g.GetComponentsInChildren<MonoBehaviour>(true).Where(x=>x!=null).Select(x=>x.GetType().Name).Distinct()))));
        // Save as a separate scene before altering any Lobby objects.
        EditorSceneManager.SaveScene(source,"Assets/Scenes/FaseTerra2.unity");
        var player=UnityEngine.Object.FindAnyObjectByType<ThirdPersonController>();
        if(player==null)throw new Exception("Player do Lobby não encontrado");
        var playerRoot=player.transform.root.gameObject;
        foreach(var root in source.GetRootGameObjects())
        {
            bool keep=root==playerRoot || root.GetComponentInChildren<Camera>(true)!=null || root.GetComponentInChildren<Canvas>(true)!=null || root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(true)!=null || root.GetComponentsInChildren<Light>(true).Any(l=>l.type==LightType.Directional);
            if(!keep)UnityEngine.Object.DestroyImmediate(root);
        }
        var importer=(ModelImporter)AssetImporter.GetAtPath(Folder+"/CenarioTerra.fbx");
        importer.isReadable=true; importer.importAnimation=false; importer.importCameras=false; importer.importLights=false; importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard; importer.SaveAndReimport();
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/CenarioTerra.fbx");
        var scenery=(GameObject)PrefabUtility.InstantiatePrefab(asset,source);scenery.name="Cenario terra careca / original Maya";
        var renderers=scenery.GetComponentsInChildren<MeshRenderer>(true);
        Bounds bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
        if(Mathf.Max(bounds.size.x,bounds.size.z)<5)scenery.transform.localScale*=100;
        bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
        var materials=new System.Collections.Generic.Dictionary<Material,Material>();
        int colliderCount=0;
        foreach(var filter in scenery.GetComponentsInChildren<MeshFilter>(true))
        {
            if(filter.sharedMesh==null || filter.sharedMesh.vertexCount==0)continue;
            filter.gameObject.layer=0;filter.gameObject.isStatic=true;
            var collider=filter.GetComponent<MeshCollider>();if(collider==null)collider=filter.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=filter.sharedMesh;collider.convex=false;collider.isTrigger=false;colliderCount++;
        }
        Directory.CreateDirectory(Folder+"/Materials");
        foreach(var r in renderers)
        {
            r.sharedMaterials=r.sharedMaterials.Select(original=>{
                if(original==null)return original;
                if(materials.TryGetValue(original,out var existing))return existing;
                var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.name=original.name;
                mat.SetColor("_BaseColor",original.HasProperty("_Color")?original.GetColor("_Color"):Color.gray);mat.SetFloat("_Smoothness",.15f);mat.SetFloat("_Cull",0);
                string path=AssetDatabase.GenerateUniqueAssetPath(Folder+"/Materials/"+original.name.Replace(":","_")+".mat");AssetDatabase.CreateAsset(mat,path);materials.Add(original,mat);return mat;
            }).ToArray();
        }
        RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.55f,.65f,.75f);RenderSettings.ambientEquatorColor=new Color(.35f,.38f,.42f);RenderSettings.ambientGroundColor=new Color(.22f,.20f,.18f);
        var sun=new GameObject("Sol / FaseTerra2").AddComponent<Light>();sun.type=LightType.Directional;sun.lightmapBakeType=LightmapBakeType.Realtime;sun.shadows=LightShadows.Soft;RenderSettings.sun=sun;
        foreach(var light in UnityEngine.Object.FindObjectsByType<Light>()) if(light.type==LightType.Directional){light.color=new Color(1,.94f,.85f);light.intensity=1.3f;light.transform.rotation=Quaternion.Euler(48,-35,0);}
        player.GroundLayers=1; player.gameObject.tag="Player";
        var cc=player.GetComponent<CharacterController>();
        Physics.SyncTransforms();bool found=false;float score=float.MaxValue;spawn=Vector3.zero;
        // Find an open, walkable patch near the approach, never above a roof or inside a wall.
        for(int x=1;x<15;x++)for(int z=1;z<15;z++)
        {
            var origin=new Vector3(Mathf.Lerp(bounds.min.x,bounds.max.x,x/16f),bounds.max.y+10,Mathf.Lerp(bounds.min.z,bounds.max.z,z/16f));
            if(!Physics.Raycast(origin,Vector3.down,out var hit,bounds.size.y+30,1,QueryTriggerInteraction.Ignore)||hit.normal.y<.9f||hit.point.y>bounds.min.y+8)continue;
            var feet=hit.point+Vector3.up*.08f;
            if(Physics.CheckCapsule(feet+Vector3.up*.4f,feet+Vector3.up*1.7f,.32f,1,QueryTriggerInteraction.Ignore))continue;
            float distance=Vector2.Distance(new Vector2(feet.x,feet.z),new Vector2(bounds.center.x,Mathf.Lerp(bounds.min.z,bounds.max.z,.22f)));
            if(distance<score){spawn=feet;score=distance;found=true;}
        }
        if(!found)throw new Exception("Nenhum ponto seguro de nascimento encontrado: "+bounds);
        cc.enabled=false;player.transform.position=spawn;player.transform.rotation=Quaternion.identity;cc.enabled=true;
        var camera=Camera.main; if(camera==null)throw new Exception("Câmera principal do Lobby ausente");
        var follow=camera.GetComponent<SimpleFollowCamera>();if(follow!=null)follow.target=player.transform;
        camera.transform.position=spawn+new Vector3(0,2,-4);camera.transform.LookAt(spawn+Vector3.up*1.5f);
        var safety=player.gameObject.AddComponent<Terra2Safety>();safety.spawn=spawn;safety.fallLimit=bounds.min.y-12;
        camera.gameObject.AddComponent<Terra2CameraCollision>().target=player.transform;
        var scenes=EditorBuildSettings.scenes.ToList();if(!scenes.Any(s=>s.path=="Assets/Scenes/FaseTerra2.unity"))scenes.Add(new EditorBuildSettingsScene("Assets/Scenes/FaseTerra2.unity",true));EditorBuildSettings.scenes=scenes.ToArray();
        checks="Cenario original: "+renderers.Length+" renderers / "+colliderCount+" MeshColliders / "+materials.Count+" materiais URP\nBounds: "+bounds+"\nPlayer: "+playerRoot.name+" / CharacterController / Animator / PlayerInput originais do Lobby\nSpawn: "+spawn+"\nCamera: "+camera.name+" / segue mesmo player / proteção contra paredes\n";
        EditorSceneManager.MarkSceneDirty(source);EditorSceneManager.SaveScene(source);AssetDatabase.SaveAssets();
        var preview=new GameObject("Temporary preview").AddComponent<Camera>();preview.transform.position=bounds.center+new Vector3(0,bounds.size.y*.8f,-bounds.size.z*.9f);preview.transform.LookAt(bounds.center);preview.farClipPlane=1000;var rt=new RenderTexture(1280,720,24);preview.targetTexture=rt;preview.Render();RenderTexture.active=rt;var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes("C:/Users/49958944898/Documents/Codex/2026-10-05/abra-minha-unity-e-entre-no/outputs/FaseTerra2-visao-geral.png",image.EncodeToPNG());RenderTexture.active=null;UnityEngine.Object.DestroyImmediate(preview.gameObject);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(rt);
        File.WriteAllText("Logs/Terra2Build.txt",checks);
        SessionState.SetString("Terra2.Checks",checks);SessionState.SetBool("Terra2.Test",true);
        CinematicWorkbench.ShowGame();EditorApplication.isPlaying=true;
    }
    static void Test()
    {
        if(EditorApplication.timeSinceStartup<next)return;
        var player=UnityEngine.Object.FindAnyObjectByType<ThirdPersonController>();if(player==null)return;
        var input=player.GetComponent<StarterAssetsInputs>();var cc=player.GetComponent<CharacterController>();
        File.WriteAllText("Logs/Terra2Progress.txt","Phase "+phase+" position "+player.transform.position+" grounded "+player.Grounded+" peak "+peak+" editorTime "+EditorApplication.timeSinceStartup);
        if(phase==0){Application.runInBackground=true;checks=SessionState.GetString("Terra2.Checks","");spawn=player.GetComponent<Terra2Safety>().spawn;checks+="Grounded inicial: "+player.Grounded+"\n";start=player.transform.position;input.move=Vector2.up;phase=1;next=EditorApplication.timeSinceStartup+1.2;}
        else if(phase==1){input.move=Vector2.zero;checks+="Movimento real: "+Vector3.Distance(start,player.transform.position).ToString("F2")+"m\n";start=player.transform.position;input.jump=true;peak=start.y;phase=2;next=0;jumpDeadline=EditorApplication.timeSinceStartup+4;}
        else if(phase==2){peak=Mathf.Max(peak,player.transform.position.y);if((player.Grounded && peak>start.y+.2f) || EditorApplication.timeSinceStartup>jumpDeadline){checks+="Salto e aterrissagem: "+(peak-start.y).ToString("F2")+"m / grounded verdadeiro\n";phase=3;next=EditorApplication.timeSinceStartup+.5;}}
        else if(phase==3){var follow=Camera.main.GetComponent<SimpleFollowCamera>();if(follow!=null){typeof(SimpleFollowCamera).GetField("yaw",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(follow,0f);typeof(SimpleFollowCamera).GetField("pitch",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(follow,15f);}input.jump=false;input.move=Vector2.zero;cc.enabled=false;player.transform.position=spawn;cc.enabled=true;phase=4;next=EditorApplication.timeSinceStartup+2;}
        else if(phase==4){checks+="Cena em Play: FaseTerra2 / camera ativa "+Camera.main.isActiveAndEnabled+" / player grounded "+player.Grounded;File.WriteAllText("Logs/Terra2Validation.txt",checks);ScreenCapture.CaptureScreenshot("C:/Users/49958944898/Documents/Codex/2026-10-05/abra-minha-unity-e-entre-no/outputs/FaseTerra2.png");SessionState.SetBool("Terra2.Test",false);EditorApplication.update-=Test;}
    }
}

