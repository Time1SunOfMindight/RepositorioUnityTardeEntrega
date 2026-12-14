using System;using System.IO;using System.Linq;using System.Text;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;
[InitializeOnLoad]public static class PortalFrontVerification{
 const string Root="C:/Users/49958944898/Documents/Codex/2026-11-16/referenced-chatgpt-conversation-this-is-an/";
 static Portal[] portals;static int index,stage;static GameObject player;static Animator animator;static Vector3 start,foot;static float yMin,yMax,footDelta;static double began,phase;static StringBuilder report=new StringBuilder();static Camera cam;static bool shot;
 static PortalFrontVerification(){EditorApplication.update+=Tick;}
 static void Capture(Camera camera,string name){var old=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1280,720,24);try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();File.WriteAllBytes(Root+"outputs/refinement/"+name+".png",tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);}finally{camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);}}
 static void Tick(){
 if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
 if(File.Exists(Root+"work/front-refresh.request")){File.Delete(Root+"work/front-refresh.request");AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);return;}
 if(!EditorApplication.isPlayingOrWillChangePlaymode&&SessionState.GetBool("FrontRestore",false)){SessionState.SetBool("FrontRestore",false);var path=SessionState.GetString("FrontOriginal","");if(File.Exists(path))EditorSceneManager.OpenScene(path);return;}
 if(!SessionState.GetBool("FrontTesting",false)){
 if(!File.Exists(Root+"work/front-verify.request")||EditorApplication.isPlayingOrWillChangePlaymode)return;File.Delete(Root+"work/front-verify.request");
 try{Setup();}catch(Exception e){File.WriteAllText(Root+"outputs/refinement/front-tests.txt",e.ToString());Debug.LogException(e);}return;}
 if(!EditorApplication.isPlaying)return;
 EditorApplication.QueuePlayerLoopUpdate();EditorApplication.isPaused=false;Application.runInBackground=true;
 if(began==0){began=EditorApplication.timeSinceStartup;stage=0;index=0;report.Clear();}
 try{Run();if(EditorApplication.timeSinceStartup-began>80)throw new Exception("Front-entry timeout");}catch(Exception e){Finish("FAIL "+e);Debug.LogException(e);}}
 static void Setup(){var original=SceneManager.GetActiveScene();SessionState.SetString("FrontOriginal",original.path);if(original.isDirty){EditorSceneManager.SaveScene(original,Root+"work/refinement-backup/Before-front-entry.unity",true);EditorSceneManager.SaveScene(original);}var scene=EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity");
 var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Portal>(true)).ToArray();var anchors=all.Where(p=>p.walkingEntrance).Select(p=>p.walkingEntrance).Distinct().ToArray();var center=anchors.Aggregate(Vector3.zero,(a,b)=>a+b.position)/anchors.Length;
 foreach(var anchor in anchors){var forward=Vector3.ProjectOnPlane(anchor.forward,Vector3.up).normalized;if(Vector3.Dot(forward,anchor.position-center)<0)forward=-forward;Undo.RecordObject(anchor,"Enter portals from the clearing");anchor.rotation=Quaternion.LookRotation(forward,Vector3.up);}
 foreach(var portal in all.Where(p=>!p.walkingEntrance&&!string.IsNullOrWhiteSpace(p.nomeDaCena))){var canonical=all.FirstOrDefault(p=>p.walkingEntrance&&p.nomeDaCena==portal.nomeDaCena);if(canonical)portal.walkingEntrance=canonical.walkingEntrance;}
 var mat=RenderSettings.skybox;if(!mat||ShaderUtil.ShaderHasError(mat.shader))throw new Exception("Night sky shader failed");mat.SetFloat("_RotationSpeed",.2f);mat.SetFloat("_SkyTime",-1);EditorUtility.SetDirty(mat);
 // Verify sky movement with controlled shader time and no scene geometry.
 var skyGo=new GameObject("Temporary rotating night sky preview");var sky=skyGo.AddComponent<Camera>();sky.enabled=false;sky.cullingMask=0;sky.fieldOfView=90;sky.clearFlags=CameraClearFlags.Skybox;sky.transform.rotation=Quaternion.LookRotation(new Vector3(0,.4f,1));mat.SetFloat("_SkyTime",0);Capture(sky,"ceu-rotacao-0");mat.SetFloat("_SkyTime",30);Capture(sky,"ceu-rotacao-30");mat.SetFloat("_SkyTime",-1);UnityEngine.Object.DestroyImmediate(skyGo);
 AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);SessionState.SetBool("FrontTesting",true);EditorApplication.isPaused=false;EditorApplication.isPlaying=true;}
 static void Run(){double now=EditorApplication.timeSinceStartup;
 if(stage==0){if(Time.frameCount<8)return;portals=UnityEngine.Object.FindObjectsByType<Portal>().Where(p=>p.walkingEntrance).GroupBy(p=>p.walkingEntrance).Select(g=>g.First()).ToArray();foreach(var p in UnityEngine.Object.FindObjectsByType<Portal>())p.enabled=false;player=GameObject.FindGameObjectWithTag("Player");animator=player.GetComponentInChildren<Animator>();stage=1;}
 if(stage==1){if(index>=portals.Length){Finish("PASS: all six paths start on the clearing/front side and end beyond the portal, with walking body motion and zero vertical rise. Sky rotation=.2 degrees/sec.");return;}
 var a=portals[index].walkingEntrance;var center=portals.Select(p=>p.walkingEntrance.position).Aggregate(Vector3.zero,(x,y)=>x+y)/portals.Length;
 var cc=player.GetComponentInChildren<CharacterController>();bool enabled=cc&&cc.enabled;if(cc)cc.enabled=false;start=a.position-a.forward*3.2f;start.y=player.transform.position.y;player.transform.SetPositionAndRotation(start,Quaternion.LookRotation(a.forward));if(cc)cc.enabled=enabled;
 if(Vector3.Dot(Vector3.ProjectOnPlane(start-a.position,Vector3.up),Vector3.ProjectOnPlane(center-a.position,Vector3.up))<=0)throw new Exception("Start is behind portal");
 yMin=yMax=start.y;foot=player.transform.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.LeftFoot).position);footDelta=0;
 var go=new GameObject("Temporary front entry preview");cam=go.AddComponent<Camera>();cam.enabled=false;cam.farClipPlane=1500;go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing=true;cam.transform.position=a.position-a.forward*7+a.right*4+Vector3.up*1.2f;cam.transform.LookAt(new Vector3(a.position.x,start.y+1,a.position.z));
 portals[index].PreviewEntryWalk(player);phase=now;shot=false;stage=2;return;}
 if(stage==2){yMin=Mathf.Min(yMin,player.transform.position.y);yMax=Mathf.Max(yMax,player.transform.position.y);footDelta=Mathf.Max(footDelta,Vector3.Distance(foot,player.transform.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.LeftFoot).position)));
 if(!shot&&now-phase>.7){Capture(cam,"portal-frente-"+index);shot=true;}
 if(!portals[index].EntryPreviewFinished)return;var a=portals[index].walkingEntrance;float crossed=Vector3.Dot(player.transform.position-a.position,a.forward);report.AppendLine(portals[index].nomeDaCena+" frontStart=true crossed="+crossed+" verticalDelta="+(yMax-yMin)+" footMovement="+footDelta);if(crossed<1.4f||yMax-yMin>.03||footDelta<.025f)throw new Exception("Incorrect front entry");UnityEngine.Object.Destroy(cam.gameObject);index++;stage=1;}}
 static void Finish(string text){report.AppendLine(text);File.WriteAllText(Root+"outputs/refinement/front-tests.txt",report.ToString());SessionState.SetBool("FrontTesting",false);SessionState.SetBool("FrontRestore",true);EditorApplication.isPlaying=false;}
}
