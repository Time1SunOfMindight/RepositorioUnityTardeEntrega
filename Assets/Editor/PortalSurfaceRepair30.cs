using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class PortalSurfaceRepair30
{
 const string B="VenusPolishBackups/Nov30/", F="Assets/02 - CENARIOS/LobbyPolish/PortalSurfaces30";
	static PortalSurfaceRepair30() { EditorApplication.delayCall += Run; EditorApplication.delayCall += Review; }
	static void Review() { if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(B + "portals-reviewed.txt")) return; var scene = SceneManager.GetSceneByPath("Assets/Scenes/Lobby.unity"); bool close = !scene.isLoaded; if (close) scene = EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity", OpenSceneMode.Additive); try { int i = 0; foreach (var p in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Portal>(true)).Where(p => p.walkingEntrance && p.GetComponent<Renderer>() && p.GetComponent<Renderer>().sharedMaterial.shader.name == "Lobby/Continuous Portal Energy")) { Capture(scene, p, B + "portal-final-" + i + ".png"); i++; } File.WriteAllText(B + "portals-reviewed.txt", "Rendered=" + i + " Shader errors=" + ShaderUtil.ShaderHasError(Shader.Find("Lobby/Continuous Portal Energy"))); } finally { if (close) EditorSceneManager.CloseScene(scene, true); } }
	static void Run(){if(EditorApplication.isPlayingOrWillChangePlaymode||File.Exists(B+"portals-fixed.txt"))return;
 Directory.CreateDirectory(F);File.WriteAllText(F+"/PortalEnergy30.shader",ShaderText);AssetDatabase.ImportAsset(F+"/PortalEnergy30.shader",ImportAssetOptions.ForceSynchronousImport);var shader=AssetDatabase.LoadAssetAtPath<Shader>(F+"/PortalEnergy30.shader");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Portal shader error");
 var scene=SceneManager.GetSceneByPath("Assets/Scenes/Lobby.unity");bool close=!scene.isLoaded;if(close)scene=EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity",OpenSceneMode.Additive);var report=new StringBuilder();
 try{EditorSceneManager.SaveScene(scene,B+"Lobby-before-surfaces.unity",true);
 var portals=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Portal>(true)).Where(p=>p.walkingEntrance&&p.GetComponent<MeshFilter>()&&p.GetComponent<Renderer>()&&p.GetComponent<MeshFilter>().sharedMesh.name.Contains("Disc2")).ToArray();
 if(portals.Length!=6)throw new Exception("Expected six portal surfaces, found "+portals.Length);
 int index=0;foreach(var p in portals){var f=p.GetComponent<MeshFilter>();var mesh=UnityEngine.Object.Instantiate(f.sharedMesh);mesh.name="Superficie completa - "+p.nomeDaCena;var vertices=mesh.vertices;var projected=vertices.Select(v=>{var world=p.transform.TransformPoint(v)-p.walkingEntrance.position;return new Vector2(Vector3.Dot(world,p.walkingEntrance.right),Vector3.Dot(world,Vector3.up));}).ToArray();var min=projected.Aggregate(Vector2.Min);var max=projected.Aggregate(Vector2.Max);mesh.uv=projected.Select(v=>new Vector2(Mathf.InverseLerp(min.x,max.x,v.x),Mathf.InverseLerp(min.y,max.y,v.y))).ToArray();AssetDatabase.CreateAsset(mesh,F+"/"+p.nomeDaCena+".asset");f.sharedMesh=mesh;
 Color color=p.nomeDaCena=="FaseVenus"?new Color(1,.43f,.075f):p.nomeDaCena=="FaseTerra2"?new Color(.15f,.7f,.9f):p.nomeDaCena=="FaseMarte"?new Color(.95f,.13f,.04f):p.nomeDaCena=="FaseJupiter"?new Color(1,.69f,.22f):p.nomeDaCena=="FaseUrano"?new Color(.23f,.85f,.88f):new Color(.62f,.18f,.98f);
 var material=new Material(shader);material.SetColor("_Tint",color);material.SetFloat("_Phase",index*1.731f);AssetDatabase.CreateAsset(material,F+"/"+p.nomeDaCena+".mat");p.GetComponent<Renderer>().sharedMaterial=material;report.AppendLine(p.nomeDaCena+": complete UV 0..1, procedural energy, no cropped image");Capture(scene,p,B+"portal-"+index+".png");index++;}
 AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(B+"portals-fixed.txt",report.ToString());
 }finally{if(close)EditorSceneManager.CloseScene(scene,true);}}
 static void Capture(Scene scene,Portal portal,string path){var g=new GameObject("Portal preview camera");SceneManager.MoveGameObjectToScene(g,scene);var camera=g.AddComponent<Camera>();camera.enabled=false;camera.fieldOfView=48;camera.farClipPlane=400;camera.clearFlags=CameraClearFlags.Skybox;var center=portal.GetComponent<Renderer>().bounds.center;g.transform.position=center-portal.walkingEntrance.forward*10;g.transform.LookAt(center);var rt=RenderTexture.GetTemporary(800,800,24);var old=RenderTexture.active;try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var t=new Texture2D(800,800,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,800,800),0,0);t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);}finally{RenderTexture.active=old;camera.targetTexture=null;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(g);}}
 const string ShaderText=@"Shader ""Lobby/Continuous Portal Energy"" {
 Properties { _Tint(""Realm color"",Color)=(1,.5,.1,1) _Phase(""Phase"",Float)=0 }
 SubShader {Tags {""RenderPipeline""=""UniversalPipeline"" ""RenderType""=""Opaque"" ""Queue""=""Geometry+10""}
 Pass {Cull Off ZWrite On
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include ""Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl""
 CBUFFER_START(UnityPerMaterial)
 float4 _Tint;float _Phase;
 CBUFFER_END
 struct A{float4 p:POSITION;float2 uv:TEXCOORD0;};struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(A v){V o;o.p=TransformObjectToHClip(v.p.xyz);o.uv=v.uv;return o;}
 half4 frag(V i):SV_Target{
 float2 p=(i.uv-.5)*2;float t=_Time.y*.32+_Phase;
 float r=length(p*float2(1,.78));float a=atan2(p.y,p.x);
 float flow=sin(a*4-r*12+t*3+sin(p.y*8-t)*.7)*.5+.5;
 float veil=sin(p.x*11+sin(p.y*7+t)*2-t)*sin(p.y*13-p.x*4+t)*.5+.5;
 float light=pow(flow,5)*.48+pow(veil,7)*.32;
 float edge=pow(saturate(abs(p.x)),7)*.5;
 float3 col=_Tint.rgb*(.12+light*1.9+edge)+float3(.7,.85,1)*pow(flow,20)*.18;
 col*=.85+.15*sin(r*6-t);return half4(col,1);}
 ENDHLSL
 }}
}";
}
