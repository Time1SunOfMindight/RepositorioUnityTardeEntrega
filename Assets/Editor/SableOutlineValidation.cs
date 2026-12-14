using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class SableOutlineValidation
{
    const string Root = "C:/Users/49958944898/Documents/Codex/2026-11-16/referenced-chatgpt-conversation-this-is-an/";
    static readonly StringBuilder report = new StringBuilder();
    static string[] paths; static int index; static Scene original; static OutlineFeature[] features;
    static SableOutlineValidation() { if(Directory.Exists(Root+"work") && !File.Exists(Root+"work/sable-v3.started")){File.WriteAllText(Root+"work/sable-v3.started","started");File.WriteAllText(Root+"work/sable-validate.request","validate");} EditorApplication.update += Tick; }
    [MenuItem("Tools/Sable Outline/Validate All Maps")]
    public static void Start()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Exit Play mode first.");
        original=SceneManager.GetActiveScene();
        if(original.isDirty) throw new Exception("Current scene has unsaved changes; validation stopped to preserve them.");
        var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/03 - SISTEMA/Outliner/Mat_HardOutline.mat");
        mat.SetFloat("_Thickness",1.0f); mat.SetFloat("_DepthThreshold",0.012f);
        mat.SetFloat("_NormalThreshold",0.4f); mat.SetFloat("_ColorThreshold",0.7f);
        mat.SetColor("_OutlineColor",new Color(.025f,.02f,.035f,.92f)); EditorUtility.SetDirty(mat);
        var packageRenderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/UniversalRendererData.asset");
        if(packageRenderer){ foreach(var added in packageRenderer.rendererFeatures.OfType<OutlineFeature>().Where(f=>f.name=="Sable World Outline").ToArray()){packageRenderer.rendererFeatures.Remove(added);UnityEngine.Object.DestroyImmediate(added,true);}EditorUtility.SetDirty(packageRenderer);}
        report.Clear(); report.AppendLine("Unity "+Application.unityVersion+" / Sable outline validation");
        foreach(var guid in AssetDatabase.FindAssets("t:UniversalRendererData"))
        {
            var path=AssetDatabase.GUIDToAssetPath(guid); if(!path.StartsWith("Assets/")) continue; var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            var feature=renderer.rendererFeatures.OfType<OutlineFeature>().FirstOrDefault();
            if(!feature) { feature=ScriptableObject.CreateInstance<OutlineFeature>(); feature.name="Sable World Outline"; AssetDatabase.AddObjectToAsset(feature,renderer); renderer.rendererFeatures.Add(feature); }
            feature.settings.OutlineMaterial=mat; feature.SetActive(true); feature.Create();
            EditorUtility.SetDirty(feature); EditorUtility.SetDirty(renderer);
            report.AppendLine("RENDERER "+path+" features="+string.Join(",",renderer.rendererFeatures.Select(f=>f ? f.name : "MISSING")));
        }
        AssetDatabase.SaveAssets();
        features=AssetDatabase.FindAssets("t:UniversalRendererData").Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.StartsWith("Assets/")).Select(AssetDatabase.LoadAssetAtPath<UniversalRendererData>).SelectMany(r=>r.rendererFeatures.OfType<OutlineFeature>()).ToArray();
        report.AppendLine("Shader errors="+ShaderUtil.ShaderHasError(mat.shader));
        paths=AssetDatabase.FindAssets("t:Scene",new[]{"Assets/Scenes"}).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p=>p).ToArray(); index=0;
        File.WriteAllText(Root+"outputs/outline-validation.txt",report.ToString());
    }
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        var request=Root+"work/sable-validate.request";
        if(File.Exists(request)) { File.Delete(request); try {Start();}catch(Exception e){File.WriteAllText(Root+"outputs/outline-validation.txt",e.ToString());} }
        if(paths==null)return;
        if(index>=paths.Length) { paths=null; SceneManager.SetActiveScene(original); report.AppendLine("COMPLETE"); File.WriteAllText(Root+"outputs/outline-validation.txt",report.ToString()); SceneView.RepaintAll(); return; }
        var path=paths[index++]; Scene scene=default; bool opened=false; ulong sceneMask=0;
        try
        {
            scene=SceneManager.GetSceneByPath(path);
            if(!scene.isLoaded){scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);opened=true;}
            SceneManager.SetActiveScene(scene); sceneMask=EditorSceneManager.GetSceneCullingMask(scene); EditorSceneManager.SetSceneCullingMask(scene,1UL<<60);
            var roots=scene.GetRootGameObjects(); var cameras=roots.SelectMany(g=>g.GetComponentsInChildren<Camera>(true)).ToArray();
            var renderers=roots.SelectMany(g=>g.GetComponentsInChildren<Renderer>(true)).ToArray();
            var materials=renderers.SelectMany(r=>r.sharedMaterials).Where(m=>m).Distinct().ToArray();
            report.AppendLine("SCENE "+path+" cameras="+cameras.Length+" renderers="+renderers.Length+" skinned="+renderers.OfType<SkinnedMeshRenderer>().Count()+" terrains="+roots.Sum(g=>g.GetComponentsInChildren<Terrain>(true).Length));
            foreach(var camera in cameras)
            {
                var data=camera.GetComponent<UniversalAdditionalCameraData>();
                report.AppendLine(" CAMERA "+camera.name+" mask="+camera.cullingMask+" enabled="+camera.enabled+" post="+(data&&data.renderPostProcessing)+" type="+(data?data.renderType.ToString():"Base")+" renderer="+(data ? data.scriptableRenderer.GetType().Name : "default"));
                if(data&&data.renderType==CameraRenderType.Overlay)continue;
                var before=Capture(camera,false); var after=Capture(camera,true);
                int changed=0; long delta=0; var a=before.GetPixels32();var b=after.GetPixels32();
                for(int p=0;p<a.Length;p++){int d=Math.Abs(a[p].r-b[p].r)+Math.Abs(a[p].g-b[p].g)+Math.Abs(a[p].b-b[p].b); if(d>12)changed++; delta+=d;}
                string name=Path.GetFileNameWithoutExtension(path)+"-"+Array.IndexOf(cameras,camera);
                File.WriteAllBytes(Root+"outputs/"+name+"-before.png",before.EncodeToPNG());
                File.WriteAllBytes(Root+"outputs/"+name+"-outline.png",after.EncodeToPNG());
                report.AppendLine(" RENDER "+name+" changedPixels="+changed+" total="+a.Length+" delta="+delta);
                UnityEngine.Object.DestroyImmediate(before);UnityEngine.Object.DestroyImmediate(after);
            }
            var player=roots.SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t=>t.CompareTag("Player"));
            if(player) {
                var go=new GameObject("Temporary Outline Validation Camera"); SceneManager.MoveGameObjectToScene(go,scene);
                try {
                    var cam=go.AddComponent<Camera>();cam.enabled=false;cam.farClipPlane=1500;cam.fieldOfView=55;
                    var extra=go.AddComponent<UniversalAdditionalCameraData>();extra.renderPostProcessing=true;
                    cam.transform.position=player.transform.position+new Vector3(3,2,-5);cam.transform.LookAt(player.transform.position+Vector3.up);
                    var img=Capture(cam,true);File.WriteAllBytes(Root+"outputs/"+Path.GetFileNameWithoutExtension(path)+"-player-outline.png",img.EncodeToPNG());UnityEngine.Object.DestroyImmediate(img);
                    report.AppendLine(" PLAYER VIEW "+player.name);
                    if(path.EndsWith("Lobby.unity")) {
                        var previous=UnityEngine.QualitySettings.renderPipeline;
                        try { UnityEngine.QualitySettings.renderPipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/03 - SISTEMA/Settings/Mobile_RPAsset.asset");
                            img=Capture(cam,true);File.WriteAllBytes(Root+"outputs/Lobby-mobile-outline.png",img.EncodeToPNG());UnityEngine.Object.DestroyImmediate(img);report.AppendLine(" MOBILE RENDER completed");
                        } finally {UnityEngine.QualitySettings.renderPipeline=previous;}
                    }
                } finally {UnityEngine.Object.DestroyImmediate(go);}
            }
            foreach(var m in materials.Where(m=>m.renderQueue>2500||m.FindPass("DepthNormals")<0&&m.FindPass("DepthNormalsOnly")<0))
                report.AppendLine(" MATERIAL "+m.name+" shader="+m.shader.name+" queue="+m.renderQueue+" normals="+(m.FindPass("DepthNormals")>=0||m.FindPass("DepthNormalsOnly")>=0));
        }
        catch(Exception e) { report.AppendLine("ERROR "+path+" "+e); Debug.LogException(e); }
        finally { if(scene.isLoaded)EditorSceneManager.SetSceneCullingMask(scene,sceneMask); foreach(var f in features)f.SetActive(true); if(original.isLoaded)SceneManager.SetActiveScene(original);if(opened&&scene.isLoaded)EditorSceneManager.CloseScene(scene,true); File.WriteAllText(Root+"outputs/outline-validation.txt",report.ToString()); }
    }
    static Texture2D Capture(Camera camera,bool outline)
    {
        foreach(var f in features)f.SetActive(outline);
        var oldScene=camera.scene;camera.scene=camera.gameObject.scene;var old=camera.targetTexture;var active=RenderTexture.active;var oldMask=camera.overrideSceneCullingMask;camera.overrideSceneCullingMask=EditorSceneManager.GetSceneCullingMask(camera.gameObject.scene);
        var rt=RenderTexture.GetTemporary(960,540,24,RenderTextureFormat.ARGB32);
        try {camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var tex=new Texture2D(960,540,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,960,540),0,0);tex.Apply();return tex;}
        finally {camera.targetTexture=old;camera.scene=oldScene;camera.overrideSceneCullingMask=oldMask;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);}
    }
}




