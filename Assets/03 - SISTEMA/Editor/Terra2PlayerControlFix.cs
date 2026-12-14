using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using StarterAssets;
using UnityEngine.InputSystem;
[InitializeOnLoad]
public static class Terra2PlayerControlFix{
 static double ready;static int stage;static Vector3 start;static float distance;static ThirdPersonController player;
 static Terra2PlayerControlFix(){ready=EditorApplication.timeSinceStartup+2;EditorApplication.update+=Poll;EditorApplication.playModeStateChanged+=State;}
 static void Poll(){if(!File.Exists("Logs/PlayerControlFix.request")){EditorApplication.update-=Poll;return;}if(EditorApplication.timeSinceStartup<ready||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;EditorApplication.update-=Poll;File.Delete("Logs/PlayerControlFix.request");try{Build();}catch(Exception e){File.WriteAllText("Logs/PlayerControlFix-report.txt",e.ToString());Debug.LogException(e);}}
 static ThirdPersonController Player(){var follow=Camera.main.GetComponent<SimpleFollowCamera>();return follow.target.GetComponentInParent<ThirdPersonController>();}
 static void Build(){player=Player();var scene=player.gameObject.scene;EditorSceneManager.SaveScene(scene,"Logs/FaseTerra2-before-player-fix-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity",true);int fixedNPC=0;
 foreach(var other in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ThirdPersonController>(true)).Where(p=>p!=player).ToArray()){
  var g=other.gameObject;UnityEngine.Object.DestroyImmediate(other);
  foreach(var b in g.GetComponents<MonoBehaviour>().Where(b=>b!=null&&(b is PlayerInput||b is StarterAssetsInputs||b.GetType().Name.StartsWith("Terra2"))).ToArray())UnityEngine.Object.DestroyImmediate(b);
  var cc=g.GetComponent<CharacterController>();if(cc!=null){var center=cc.center;float radius=cc.radius,height=cc.height;UnityEngine.Object.DestroyImmediate(cc);if(g.GetComponent<CapsuleCollider>()==null){var collider=g.AddComponent<CapsuleCollider>();collider.center=center;collider.height=height;collider.radius=radius;}}
  if(g.CompareTag("Player"))g.tag="Untagged";fixedNPC++;
 }
 player.enabled=true;player.GetComponent<CharacterController>().enabled=true;var pi=player.GetComponent<PlayerInput>();if(pi!=null){pi.enabled=true;pi.defaultActionMap="Player";EditorUtility.SetDirty(pi);}EditorUtility.SetDirty(player);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 File.WriteAllText("Logs/PlayerControlFix-report.txt","SUCCESS\nPlayer correto: "+player.name+"\nNPCs sem controles de jogador: "+fixedNPC+"\nDiálogo vinculado ao alvo da câmera.\n");SessionState.SetBool("PlayerControlFix.Test",true);EditorApplication.isPlaying=true;}
 static void State(PlayModeStateChange s){if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("PlayerControlFix.Test",false)){stage=0;ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Test;}}
 static void Test(){if(!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<ready)return;try{player=Player();var inputs=player.GetComponent<StarterAssetsInputs>();var pi=player.GetComponent<PlayerInput>();if(stage==0){if(UnityEngine.Object.FindObjectsByType<ThirdPersonController>().Length!=1)throw new Exception("Mais de um jogador ativo.");if(!player.enabled||!pi.inputIsActive||!pi.devices.Any(d=>d is Keyboard))throw new Exception("Teclado não vinculado a Sol.");start=player.transform.position;inputs.MoveInput(Vector2.up);stage=1;ready=EditorApplication.timeSinceStartup+.8;}
 else if(stage==1){inputs.MoveInput(Vector2.zero);distance=Vector3.Distance(start,player.transform.position);if(distance<.3f)throw new Exception("Sol não se moveu.");var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=start;cc.enabled=true;var d=UnityEngine.Object.FindAnyObjectByType<DialogoNPC>();d.Iniciar();if(player.enabled)throw new Exception("Diálogo não pausou Sol.");d.Encerrar();if(!player.enabled)throw new Exception("Diálogo não restaurou Sol.");inputs.MoveInput(Vector2.up);stage=2;ready=EditorApplication.timeSinceStartup+.8;}
 else{inputs.MoveInput(Vector2.zero);float after=Vector3.Distance(start,player.transform.position);if(after<.3f)throw new Exception("Sol não se moveu após o diálogo.");var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=start;cc.enabled=true;File.AppendAllText("Logs/PlayerControlFix-report.txt","Teclado atribuído a Sol. Movimento antes: "+distance.ToString("F2")+"m; depois do diálogo: "+after.ToString("F2")+"m.\nSUCCESS em Play.\n");Finish();}}
 catch(Exception e){File.AppendAllText("Logs/PlayerControlFix-report.txt","TEST FAILURE "+e);Debug.LogException(e);Finish();}}
 static void Finish(){SessionState.SetBool("PlayerControlFix.Test",false);EditorApplication.update-=Test;EditorApplication.isPlaying=false;}
}
