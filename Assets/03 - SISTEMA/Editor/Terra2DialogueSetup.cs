using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using StarterAssets;
[InitializeOnLoad]
public static class Terra2DialogueSetup {
 static double ready;static int stage;static Vector3 cameraPosition;static Quaternion cameraRotation;
 static Terra2DialogueSetup(){ready=EditorApplication.timeSinceStartup+2;EditorApplication.update+=Poll;EditorApplication.playModeStateChanged+=PlayState;}
 static void Poll(){if(!File.Exists("Logs/Terra2DialogueSetup.request")){EditorApplication.update-=Poll;return;}if(EditorApplication.timeSinceStartup<ready||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;EditorApplication.update-=Poll;File.Delete("Logs/Terra2DialogueSetup.request");try{Build();}catch(Exception e){File.WriteAllText("Logs/Terra2DialogueSetup-report.txt",e.ToString());Debug.LogException(e);}}
 static void Build(){
  var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/FaseTerra2.unity")throw new Exception("Abra FaseTerra2.");
  EditorSceneManager.SaveScene(scene,"Logs/FaseTerra2-before-dialogue-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity",true);
  var levers=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Terra2LeverCutscene>(true)).ToArray();var lever=levers.FirstOrDefault(l=>l.name=="Alavanca / visão das ruínas (1)");if(lever==null)throw new Exception("Alavanca copiada não localizada.");
  var player=UnityEngine.Object.FindAnyObjectByType<ThirdPersonController>();var position=lever.transform.position+lever.transform.right*2.1f;
  Physics.SyncTransforms();if(Physics.Raycast(position+Vector3.up*15,Vector3.down,out var ground,40,1,QueryTriggerInteraction.Ignore))position.y=ground.point.y;
  var existing=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="NPC / Guardião de Lua");GameObject npc;
  if(existing!=null)npc=existing;else{
   // Reuse the player's visible model as a stationary NPC, without its input or gameplay components.
   var npcPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Scenes/NPC.prefab");npc=UnityEngine.Object.Instantiate(npcPrefab!=null?npcPrefab:player.gameObject);npc.name="NPC / Guardião de Lua";
   foreach(var controllerScript in npc.GetComponentsInChildren<ThirdPersonController>(true))UnityEngine.Object.DestroyImmediate(controllerScript);
   foreach(var behaviour in npc.GetComponentsInChildren<MonoBehaviour>(true))UnityEngine.Object.DestroyImmediate(behaviour);
   foreach(var input in npc.GetComponentsInChildren<UnityEngine.InputSystem.PlayerInput>(true))UnityEngine.Object.DestroyImmediate(input);
   foreach(var camera in npc.GetComponentsInChildren<Camera>(true))UnityEngine.Object.DestroyImmediate(camera.gameObject);
   foreach(var controller in npc.GetComponentsInChildren<CharacterController>(true))UnityEngine.Object.DestroyImmediate(controller);
   foreach(var rigidbody in npc.GetComponentsInChildren<Rigidbody>(true))UnityEngine.Object.DestroyImmediate(rigidbody);
   foreach(var animator in npc.GetComponentsInChildren<Animator>(true)){animator.applyRootMotion=false;animator.enabled=true;}
   var collider=npc.AddComponent<CapsuleCollider>();collider.center=new Vector3(0,.9f,0);collider.height=1.8f;collider.radius=.3f;
  }
  npc.transform.position=position;npc.transform.rotation=Quaternion.LookRotation(lever.transform.forward);
  lever.enabled=false;var dialogue=lever.GetComponent<DialogoNPC>();if(dialogue==null)dialogue=lever.gameObject.AddComponent<DialogoNPC>();dialogue.npc=npc.transform;dialogue.nomeNPC="Guardião";dialogue.fala="Sol, Júpiter sabe onde a Lua está. Tome cuidado.";
  var cameraPoint=lever.transform.Find("CameraDialogo");if(cameraPoint==null){cameraPoint=new GameObject("CameraDialogo").transform;cameraPoint.SetParent(lever.transform,false);}cameraPoint.position=position+lever.transform.forward*4.5f+lever.transform.right*2+Vector3.up*2.2f;
  var target=lever.transform.Find("AlvoDialogo");if(target==null){target=new GameObject("AlvoDialogo").transform;target.SetParent(lever.transform,false);}target.position=position+lever.transform.forward*.8f+Vector3.up*1.2f;dialogue.pontoCamera=cameraPoint;dialogue.alvoCamera=target;
  foreach(var text in lever.GetComponentsInChildren<TMPro.TMP_Text>(true))text.text="GUARDIÃO\n<size=70%>E · Conversar";
  EditorUtility.SetDirty(lever);EditorUtility.SetDirty(dialogue);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Selection.activeGameObject=lever.gameObject;
  File.WriteAllText("Logs/Terra2DialogueSetup-report.txt","SUCCESS\nDiálogo instalado na alavanca copiada, com NPC Guardião usando o modelo do jogador.\nE inicia; Enter encerra; câmera e controles são restaurados.\n");SessionState.SetBool("Terra2.DialogueTest",true);EditorApplication.isPlaying=true;
 }
 static void PlayState(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Terra2.DialogueTest",false)){stage=0;ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Test;}}
 static void Test(){if(!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<ready)return;try{var d=UnityEngine.Object.FindAnyObjectByType<DialogoNPC>();var player=UnityEngine.Object.FindAnyObjectByType<ThirdPersonController>();if(stage==0){cameraPosition=Camera.main.transform.position;cameraRotation=Camera.main.transform.rotation;d.Iniciar();if(!d.Conversando||player.enabled)throw new Exception("Diálogo não pausou o jogador.");stage=1;ready=EditorApplication.timeSinceStartup+.5f;}else{d.Encerrar();if(d.Conversando||!player.enabled||Vector3.Distance(Camera.main.transform.position,cameraPosition)>.01f||Quaternion.Angle(Camera.main.transform.rotation,cameraRotation)>.1f)throw new Exception("Restauração da câmera ou controles falhou.");File.AppendAllText("Logs/Terra2DialogueSetup-report.txt","Teste em Play: início, bloqueio de movimento e restauração da câmera e controles confirmados.\n");Finish();}}catch(Exception e){File.AppendAllText("Logs/Terra2DialogueSetup-report.txt","TEST FAILURE "+e);Finish();}}
 static void Finish(){SessionState.SetBool("Terra2.DialogueTest",false);EditorApplication.update-=Test;EditorApplication.isPlaying=false;}
}
