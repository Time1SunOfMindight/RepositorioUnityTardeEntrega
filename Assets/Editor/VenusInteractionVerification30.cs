using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class VenusInteractionVerification30
{
 const string B="VenusPolishBackups/Nov30/Interaction/";
 static int stage;static double until;static StringBuilder report=new StringBuilder();
 static VenusSecretPassage wall;static Vector3 wallStart;static Quaternion wallRotation;
 static VenusInteractionVerification30(){EditorApplication.delayCall+=Begin;EditorApplication.update+=Tick;}
 static void Begin(){if(!File.Exists(B+"verify.request")||File.Exists(B+"verified-final.txt")||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(B+"applied.txt"))return;SessionState.SetString("Interact30.previousStart",EditorSceneManager.playModeStartScene?AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene):"");EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Lobby.unity");SessionState.SetBool("Interact30.testing",true);EditorApplication.isPlaying=true;}
 static void Tick(){
 if(!SessionState.GetBool("Interact30.testing",false)||!EditorApplication.isPlaying||Time.realtimeSinceStartup<3)return;
 if(EditorApplication.timeSinceStartup<until)return;
 var scene=SceneManager.GetActiveScene();
 if(stage==0){if(scene.name!="Lobby")return;var nav=UnityEngine.Object.FindAnyObjectByType<GameMenuNavigation>();if(!nav)return;nav.ShowLobbySettings();stage=1;until=EditorApplication.timeSinceStartup+.25;return;}
 if(stage==1){var nav=UnityEngine.Object.FindAnyObjectByType<GameMenuNavigation>();report.AppendLine("Lobby settings open="+nav.IsSettingsOpen);ScreenCapture.CaptureScreenshot(B+"lobby-settings.png");nav.HandleEscape();nav.HandleEscape();report.AppendLine("Resume restored="+(!nav.IsPaused&&Time.timeScale>0));SceneManager.LoadScene("FaseVenus");stage=2;until=EditorApplication.timeSinceStartup+4;return;}
 if(stage==2){if(scene.name!="FaseVenus")return;var marker=GameObject.Find("Campanha26_Carta");report.AppendLine("Letter visible="+(marker&&marker.GetComponentsInChildren<Renderer>().Any(r=>r.enabled&&r.gameObject.activeInHierarchy)));SceneManager.LoadScene("Venus_Mina");stage=3;until=EditorApplication.timeSinceStartup+4;return;}
 if(stage==3){if(scene.name!="Venus_Mina")return;VenusJourneyState.CollectTorch();foreach(var escape in UnityEngine.Object.FindObjectsByType<VenusMineEscape>()){escape.exitOpened=true;typeof(VenusMineEscape).GetField("openedAt",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(escape,Time.time-3f);if(escape.finalExit){escape.finalExit.enabled=true;typeof(VenusStructureDoor).GetMethod("FindPlayer",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(escape.finalExit,null);}}var actor=UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();var cc=actor.GetComponent<CharacterController>();bool enabled=actor.enabled,collider=cc.enabled;actor.enabled=false;cc.enabled=false;int samples=0,available=0;
 foreach(var door in UnityEngine.Object.FindObjectsByType<VenusStructureDoor>().Where(d=>d.isReturn)){
 var box=door.passageVolume as BoxCollider;if(!box)continue;
 foreach(float x in new[]{-.8f,0,.8f})foreach(float z in new[]{-.8f,0,.8f}){var point=box.transform.TransformPoint(box.center+Vector3.Scale(box.size,new Vector3(x*.5f,0,z*.5f)));actor.transform.position=point-Vector3.up*.9f;samples++;if(door.IsAvailable)available++;}}
 report.AppendLine("Mine exit available across volume="+(samples>0&&samples==available)+" ("+available+"/"+samples+")");report.AppendLine("Mine ambient increased="+(RenderSettings.ambientLight.maxColorComponent>=.18f));cc.enabled=collider;actor.enabled=enabled;ScreenCapture.CaptureScreenshot(B+"mine-lighting.png");SceneManager.LoadScene("Venus_Fortaleza");stage=4;until=EditorApplication.timeSinceStartup+4;return;}
 if(stage==4){if(scene.name!="Venus_Fortaleza")return;VenusJourneyState.CollectTorch();wall=UnityEngine.Object.FindObjectsByType<VenusSecretPassage>().First();wallStart=wall.panel.position;wallRotation=wall.panel.rotation;typeof(VenusSecretPassage).GetField("progress",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(wall,wall.order.Length);wall.TryOpen();stage=5;until=EditorApplication.timeSinceStartup+2;return;}
 if(stage==5){var delta=wall.panel.position-wallStart;report.AppendLine("Wall rises without sideways motion="+(delta.y>0&&Vector3.ProjectOnPlane(delta,Vector3.up).magnitude<.01f&&Quaternion.Angle(wallRotation,wall.panel.rotation)<.01f));stage=6;until=EditorApplication.timeSinceStartup+3;return;}
 if(stage==6){report.AppendLine("Wall disappears after rising="+!wall.panel.gameObject.activeSelf);File.WriteAllText(B+"verified-final.txt",report.ToString());SessionState.SetBool("Interact30.testing",false);EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString("Interact30.previousStart",""));EditorApplication.isPlaying=false;}
 }
}
