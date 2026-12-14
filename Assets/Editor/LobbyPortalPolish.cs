using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class LobbyPortalPolish
{
    const string Out = "C:/Users/49958944898/Documents/Codex/2026-11-13/referenced-chatgpt-conversation-this-is-an/work/";
    static double ready;
    static LobbyPortalPolish() { ready=EditorApplication.timeSinceStartup+3; EditorApplication.update+=Tick; }
    static void Tick() {
        if(SessionState.GetBool("LobbyPolishVerify",false)) {
            if(EditorApplication.isPlaying && Time.realtimeSinceStartup>5 && !SessionState.GetBool("LobbyPolishCaptured",false)) {
                SessionState.SetBool("LobbyPolishCaptured",true);
                try {VerifyRuntime();}catch(Exception e){File.WriteAllText(Out+"runtime.txt",e.ToString());}
                SessionState.SetFloat("LobbyPolishStop",(float)EditorApplication.timeSinceStartup+2);
            }
            if(SessionState.GetBool("LobbyPolishCaptured",false)&&EditorApplication.timeSinceStartup>SessionState.GetFloat("LobbyPolishStop",float.MaxValue)){
                SessionState.SetBool("LobbyPolishVerify",false);SessionState.SetBool("LobbyPolishCaptured",false);EditorApplication.isPlaying=false;
            }
            return;
        }
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.timeSinceStartup<ready)return;
        if(File.Exists(Out+"verify.request")){File.Delete(Out+"verify.request");SessionState.SetBool("LobbyPolishVerify",true);SessionState.SetBool("LobbyPolishCaptured",false);EditorApplication.isPlaying=true;return;}
        if(File.Exists(Out+"apply.request")) {File.Delete(Out+"apply.request");try{Apply();}catch(Exception e){File.WriteAllText(Out+"result.txt",e.ToString());Debug.LogException(e);}return;}
        if(!File.Exists(Out+"inspect.request"))return;
        File.Delete(Out+"inspect.request");
        try { Inspect(); } catch(Exception e){File.WriteAllText(Out+"inspect.txt",e.ToString());}
    }
    static void VerifyRuntime() {
        var scene=SceneManager.GetActiveScene();if(scene.name!="Lobby")throw new Exception("Cena incorreta");
        var root=scene.GetRootGameObjects().Single(g=>g.name=="Lobby / emblemas, neblina e limites");
        var report=new StringBuilder();var test=new GameObject("Teste temporário / colisão");var cc=test.AddComponent<CharacterController>();cc.height=1.8f;cc.radius=.3f;cc.center=Vector3.up*.9f;cc.stepOffset=.25f;cc.skinWidth=.03f;int blocked=0;
        try {
            for(int i=0;i<96;i++){
                float a=(i+.5f)*2*Mathf.PI/96;var edge=Center+new Vector3(Mathf.Cos(a)*48,.1f,Mathf.Sin(a)*60);var outward=new Vector3(Mathf.Cos(a)/48,0,Mathf.Sin(a)/60).normalized;
                cc.enabled=false;test.transform.position=edge-outward*2;cc.enabled=true;Physics.SyncTransforms();var flags=cc.Move(outward*5);var p=test.transform.position-Center;
                float radius=Mathf.Sqrt(p.x*p.x/(48*48)+p.z*p.z/(60*60));if((flags&CollisionFlags.Sides)!=0&&radius<1.01f)blocked++;else report.AppendLine("Falha em "+i+" raio="+radius+" flags="+flags);
            }
        }finally{UnityEngine.Object.DestroyImmediate(test);}
        report.AppendLine("CharacterController bloqueado: "+blocked+"/96 tentativas");
        int badges=root.GetComponentsInChildren<LobbyPlanetEmblem>().Length;report.AppendLine("Medalhões ativos: "+badges);
        int oldVisible=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PortalAccessibility>(true)).Sum(m=>m.GetComponentsInChildren<Renderer>().Count(r=>r.enabled&&r.gameObject.activeInHierarchy));report.AppendLine("Renderizadores dos letreiros antigos visíveis: "+oldVisible);
        var fog=Shader.Find("Lobby/Forest Depth Mist");report.AppendLine("Shader suportado: "+fog.isSupported+" erros="+ShaderUtil.ShaderHasError(fog));
        ScreenCapture.CaptureScreenshot(Out+"runtime-game.png");
        if(blocked!=96||badges!=6||oldVisible!=0||ShaderUtil.ShaderHasError(fog))throw new Exception(report.ToString());
        File.WriteAllText(Out+"runtime.txt","SUCCESS\n"+report);
    }
    const string Folder="Assets/02 - CENARIOS/LobbyPolish";
    static readonly Vector3 Center=new Vector3(-118,0,352);
    static Material MaterialAsset(string name,Color color,Texture texture=null) {
        var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));m.SetColor("_BaseColor",color);m.SetFloat("_Cull",0);
        if(texture)m.SetTexture("_BaseMap",texture);
        AssetDatabase.CreateAsset(m,Folder+"/"+name+".mat");return m;
    }
    static float Noise(float x,float y) {return Mathf.PerlinNoise(x*2.7f+17,y*2.7f+31)*.65f+Mathf.PerlinNoise(x*7+8,y*7+13)*.35f;}
    static Texture2D PlanetTexture(string name) {
        const int N=512;var t=new Texture2D(N,N,TextureFormat.RGBA32,true);var pixels=new Color[N*N];
        for(int y=0;y<N;y++)for(int x=0;x<N;x++) {
            float u=(x+.5f)/N*2-1,v=(y+.5f)/N*2-1,r=u*u+v*v;
            float z=Mathf.Sqrt(Mathf.Max(0,1-r));float lon=Mathf.Atan2(u,z),lat=Mathf.Asin(Mathf.Clamp(v,-1,1));float n=Noise(lon,lat);Color c;
            switch(name) {
                case "Terra":
                    float land=Mathf.Sin(lon*4+Mathf.Sin(lat*5)*1.5f)+Mathf.Cos(lat*6-lon*3)*.6f+(n-.5f)*1.6f;
                    c=land>.45f?Color.Lerp(new Color(.20f,.42f,.22f),new Color(.65f,.68f,.37f),n):Color.Lerp(new Color(.025f,.13f,.36f),new Color(.06f,.43f,.65f),n);
                    if(Mathf.Abs(v)>.88f+(n-.5f)*.12f)c=new Color(.85f,.94f,.94f);
                    float cloud=Mathf.SmoothStep(.72f,.9f,Noise(lon+6,lat+2));c=Color.Lerp(c,new Color(.91f,.96f,1),cloud*.7f);break;
                case "Venus":
                    float swirl=.5f+.5f*Mathf.Sin(lat*21+Mathf.Sin(lon*4)*1.7f+n*5);c=Color.Lerp(new Color(.66f,.35f,.10f),new Color(1,.87f,.57f),swirl*.6f+n*.4f);break;
                case "Marte":
                    c=Color.Lerp(new Color(.46f,.12f,.055f),new Color(.90f,.46f,.22f),n);float crater=Noise(lon*2+5,lat*2+8);if(crater<.34f)c*=.62f;if(v>.91f)c=Color.Lerp(c,new Color(.92f,.84f,.69f),.7f);break;
                case "Jupiter":
                    float bands=.5f+.5f*Mathf.Sin(lat*30+n*2+Mathf.Sin(lon*4)*.7f);c=Color.Lerp(new Color(.54f,.29f,.16f),new Color(.97f,.83f,.62f),bands);
                    if(Mathf.Pow((u-.32f)/.27f,2)+Mathf.Pow((v+.29f)/.12f,2)<1)c=Color.Lerp(new Color(.66f,.20f,.10f),new Color(.87f,.48f,.25f),n);break;
                case "Urano":c=Color.Lerp(new Color(.19f,.57f,.64f),new Color(.64f,.91f,.91f),.55f+n*.25f+Mathf.Sin(lat*19)*.06f);break;
                default:
                    c=Color.Lerp(new Color(.035f,.02f,.08f),new Color(.20f,.09f,.31f),n);if(Mathf.Sqrt(r)>.85f)c=Color.Lerp(new Color(.51f,.25f,.88f),new Color(.91f,.70f,1),n);break;
            }
            float light=.36f+.64f*Mathf.Max(0,Vector3.Dot(new Vector3(u,v,z),new Vector3(-.45f,.55f,.85f).normalized));c*=light;
            float edge=Mathf.Pow(1-z,3)*.35f;c=Color.Lerp(c,name=="Urano"?new Color(.55f,.93f,1):new Color(.63f,.70f,.88f),edge);
            pixels[y*N+x]=new Color(c.r,c.g,c.b,1);
        }
        t.SetPixels(pixels);t.Apply();var path=Folder+"/"+name+".png";File.WriteAllBytes(path,t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.mipmapEnabled=true;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Mesh Disc(string name,float inner,float outer) {
        int steps=128;var mesh=new Mesh{name=name};var vertices=new Vector3[(steps+1)*2];var uv=new Vector2[vertices.Length];var triangles=new int[steps*6];
        for(int i=0;i<=steps;i++){float a=2*Mathf.PI*i/steps;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);vertices[i*2]=d*inner;vertices[i*2+1]=d*outer;uv[i*2]=new Vector2(.5f+d.x*inner*.5f,.5f+d.y*inner*.5f);uv[i*2+1]=new Vector2(.5f+d.x*outer*.5f,.5f+d.y*outer*.5f);if(i<steps){int k=i*6,j=i*2;triangles[k]=j;triangles[k+1]=j+2;triangles[k+2]=j+1;triangles[k+3]=j+1;triangles[k+4]=j+2;triangles[k+5]=j+3;}}
        mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"/"+name+".asset");return mesh;
    }
    static GameObject MeshObject(string name,Transform parent,Mesh mesh,Material mat,Vector3 pos,float size) {
        var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=Vector3.one*size;g.GetComponent<MeshFilter>().sharedMesh=mesh;var r=g.GetComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;return g;
    }
    static void Apply() {
        var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/Lobby.unity")throw new Exception("Abra o Lobby para aplicar.");
        if(scene.GetRootGameObjects().Any(g=>g.name=="Lobby / emblemas, neblina e limites"))throw new Exception("As melhorias já existem.");
        if(!File.Exists(Out+"Lobby-before-polish.unity"))EditorSceneManager.SaveScene(scene,Out+"Lobby-before-polish.unity",true);
        Directory.CreateDirectory(Folder);AssetDatabase.Refresh();Undo.IncrementCurrentGroup();Undo.SetCurrentGroupName("Emblemas e atmosfera do Lobby");int group=Undo.GetCurrentGroup();
        var root=new GameObject("Lobby / emblemas, neblina e limites");Undo.RegisterCreatedObjectUndo(root,"Melhorias do Lobby");
        var face=Disc("Disco",0,1);var ring=Disc("Aro",1.03f,1.12f);var inner=Disc("Filete",.985f,1.005f);
        var gold=MaterialAsset("Bronze claro",new Color(.59f,.43f,.22f));var dark=MaterialAsset("Base de obsidiana",new Color(.025f,.035f,.047f));var accent=MaterialAsset("Filete iluminado",new Color(.94f,.78f,.45f));
        var report=new StringBuilder();
        var markers=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PortalAccessibility>(true)).ToArray();
        foreach(var old in markers){
            Undo.RecordObject(old,"Ocultar letreiro antigo");old.enabled=false;
            foreach(Transform child in old.transform){Undo.RecordObject(child.gameObject,"Ocultar letreiro antigo");child.gameObject.SetActive(false);}
            if(!old.target)continue;var portalRoot=old.target;while(portalRoot.parent)portalRoot=portalRoot.parent;
            var surface=old.target.GetComponent<Renderer>()??old.target.GetComponentInChildren<Renderer>();var bounds=surface.bounds;
            var arch=portalRoot.GetComponentsInChildren<Renderer>().Where(r=>!(r is ParticleSystemRenderer)&&r.bounds.size.magnitude<25).ToArray();
            float top=arch.Length>0?arch.Max(r=>r.bounds.max.y):bounds.max.y;
            top=Mathf.Clamp(top,5.2f,7.5f);
            var badge=new GameObject("Emblema / "+old.destination);badge.transform.SetParent(root.transform);badge.transform.position=new Vector3(bounds.center.x,top+.80f,bounds.center.z);
            var direction=Vector3.ProjectOnPlane(badge.transform.position-Center,Vector3.up).normalized;badge.transform.rotation=Quaternion.LookRotation(direction);badge.transform.position-=direction*.18f;
            const float size=1.05f;
            MeshObject("Medalhão de pedra",badge.transform,face,dark,new Vector3(0,0,.055f),size*1.16f);
            MeshObject("Aro de bronze",badge.transform,ring,gold,Vector3.zero,size);
            MeshObject("Filete dourado",badge.transform,inner,accent,new Vector3(0,0,-.015f),size);
            var texture=PlanetTexture(old.destination);var mat=MaterialAsset("Planeta "+old.destination,Color.white,texture);
            MeshObject("Planeta",badge.transform,face,mat,new Vector3(0,0,-.025f),size*.97f);
            var label=badge.AddComponent<LobbyPlanetEmblem>();label.portal=old.target;label.destination=old.destination=="Boss"?"SANTUÁRIO DO GUARDIÃO":old.destination=="Terra"?"TERRA":old.destination=="Venus"?"VÊNUS":old.destination=="Jupiter"?"JÚPITER":old.destination.ToUpperInvariant();
            report.AppendLine(old.destination+" emblema="+badge.transform.position+" topo="+top);
        }
        var barrier=new GameObject("Limite da clareira / colisão invisível");barrier.transform.SetParent(root.transform);
        const int count=96;
        for(int i=0;i<count;i++){
            float a=i*2*Mathf.PI/count,b=(i+1)*2*Mathf.PI/count;
            var p=Center+new Vector3(Mathf.Cos(a)*48,4,Mathf.Sin(a)*60);var q=Center+new Vector3(Mathf.Cos(b)*48,4,Mathf.Sin(b)*60);
            var segment=new GameObject("Limite "+i.ToString("D2"));segment.transform.SetParent(barrier.transform);segment.transform.position=(p+q)*.5f;segment.transform.rotation=Quaternion.LookRotation(q-p);
            var col=segment.AddComponent<BoxCollider>();col.size=new Vector3(1.2f,16,Vector3.Distance(p,q)+.25f);segment.isStatic=true;
        }
        var fog=GameObject.CreatePrimitive(PrimitiveType.Cube);fog.name="Neblina / profundidade da floresta";fog.transform.SetParent(root.transform);fog.transform.position=Center+Vector3.up*14;fog.transform.localScale=new Vector3(280,30,290);UnityEngine.Object.DestroyImmediate(fog.GetComponent<Collider>());
        var shader=Shader.Find("Lobby/Forest Depth Mist");if(!shader)throw new Exception("Shader de neblina ausente");var fogMat=new Material(shader);AssetDatabase.CreateAsset(fogMat,Folder+"/Neblina.mat");fog.GetComponent<Renderer>().sharedMaterial=fogMat;fog.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        foreach(var cam in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>(true))) {
            Undo.RecordObject(cam,"Profundidade para neblina");cam.depthTextureMode|=DepthTextureMode.Depth;
            var data=cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();if(data){Undo.RecordObject(data,"Profundidade para neblina");data.requiresDepthTexture=true;}
        }
        Physics.SyncTransforms();int hitCount=0;
        for(int i=0;i<count;i++){float a=(i+.5f)*2*Mathf.PI/count;var dir=new Vector3(Mathf.Cos(a)*48,0,Mathf.Sin(a)*60).normalized;var hits=Physics.RaycastAll(Center+Vector3.up,dir,90,~0,QueryTriggerInteraction.Ignore);if(hits.Any(h=>h.collider.transform.IsChildOf(barrier.transform)))hitCount++;}
        report.AppendLine("Barreiras detectadas por raios: "+hitCount+"/"+count);
        foreach(var m in markers.Where(m=>m.target)){var p=m.target.position-Center;float radius=Mathf.Sqrt(p.x*p.x/(48*48)+p.z*p.z/(60*60));report.AppendLine("Portal acessível "+m.destination+" raio="+radius);if(radius>.93f)throw new Exception("Limite próximo demais do portal "+m.destination);}
        if(hitCount!=count)throw new Exception("Falha na continuidade do limite");
        Undo.CollapseUndoOperations(group);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        Preview(new Vector3(-117,6,370),new Vector3(-129,5.5f,398),"preview-terra.png");
        Preview(new Vector3(-116,9,350),new Vector3(-146,4,310),"preview-floresta.png");
        File.WriteAllText(Out+"result.txt","SUCCESS\n"+report);SceneView.RepaintAll();
    }
    static void Preview(Vector3 position,Vector3 target,string file) {
        var go=new GameObject("Prévia temporária");var cam=go.AddComponent<Camera>();cam.transform.position=position;cam.transform.LookAt(target);cam.fieldOfView=55;cam.farClipPlane=1200;cam.nearClipPlane=.1f;cam.depthTextureMode=DepthTextureMode.Depth;
        var data=go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();data.requiresDepthTexture=true;data.renderPostProcessing=true;
        var rt=new RenderTexture(1500,1000,24);var previous=RenderTexture.active;
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var image=new Texture2D(1500,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1500,1000),0,0);image.Apply();File.WriteAllBytes(Out+file,image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);}
        finally{RenderTexture.active=previous;cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(go);}
    }
    static string PathOf(Transform t) {return t.parent?PathOf(t.parent)+"/"+t.name:t.name;}
    static void Inspect() {
        var s=SceneManager.GetActiveScene(); var b=new StringBuilder(); b.AppendLine(s.path+" dirty="+s.isDirty);
        foreach(var root in s.GetRootGameObjects()){
            b.AppendLine("ROOT "+root.name+" pos="+root.transform.position+" scale="+root.transform.lossyScale);
            foreach(var p in root.GetComponentsInChildren<Portal>(true)) {
                b.AppendLine("PORTAL "+PathOf(p.transform)+" dest="+p.nomeDaCena+" pos="+p.transform.position);
                foreach(var r in p.GetComponentsInChildren<Renderer>())b.AppendLine(" surface "+r.name+" bounds="+r.bounds);
                for(var t=p.transform.parent;t!=null;t=t.parent){b.AppendLine(" ancestor "+PathOf(t));if(t.GetComponentsInChildren<Transform>().Length>100)break;foreach(var r in t.GetComponentsInChildren<Renderer>())b.AppendLine(" nearby "+PathOf(r.transform)+" bounds="+r.bounds);}
            }
            foreach(var m in root.GetComponentsInChildren<PortalAccessibility>(true))b.AppendLine("MARKER "+PathOf(m.transform)+" dest="+m.destination+" target="+(m.target?PathOf(m.target):"null")+" pos="+m.transform.position);
        }
        var trees=s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>t.name.IndexOf("Tree",StringComparison.OrdinalIgnoreCase)>=0).ToArray();
        b.AppendLine("TREES "+trees.Length);foreach(var t in trees.Take(150))b.AppendLine(PathOf(t)+" "+t.position);
        foreach(var c in s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>(true)))b.AppendLine("CAM "+PathOf(c.transform)+" "+c.transform.position+" "+c.transform.eulerAngles);
        File.WriteAllText(Out+"inspect.txt",b.ToString());
    }
}
