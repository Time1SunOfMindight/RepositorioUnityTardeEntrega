using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System.IO;
[InitializeOnLoad]public static class TestPortalApproach{
 const string Out="C:/Users/49958944898/Documents/Codex/2026-10-09/co/outputs/teste-portal-aproximacao.txt";
 static double started;static int stage;
 static TestPortalApproach(){EditorApplication.update+=Tick;}
 static void Tick(){
 if(!SessionState.GetBool("TempleApproachTesting",false)){
 if(!File.Exists("Logs/TestPortalApproach.request")||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
 File.Delete("Logs/TestPortalApproach.request");SessionState.SetBool("TempleApproachTesting",true);SessionState.SetFloat("TempleApproachStart",(float)EditorApplication.timeSinceStartup);EditorApplication.isPlaying=true;return;}
 if(!Application.isPlaying)return;
 var name=SceneManager.GetActiveScene().name;
 if(name=="Loading"){SessionState.SetBool("TempleApproachLoading",true);}
 if(name=="Lobby"){File.WriteAllText(Out,SessionState.GetBool("TempleApproachLoading",false)?"SUCCESS: personagem caminhou de fora ate o trigger; Loading abriu; Lobby carregou.":"FAIL: Loading nao observado.");SessionState.SetBool("TempleApproachTesting",false);EditorApplication.isPlaying=false;return;}
 if(EditorApplication.timeSinceStartup-SessionState.GetFloat("TempleApproachStart",0)>50){File.WriteAllText(Out,"FAIL: tempo excedido na cena "+name);SessionState.SetBool("TempleApproachTesting",false);EditorApplication.isPlaying=false;return;}
 if(name!="FaseTerra2")return;
 var portal=Object.FindAnyObjectByType<Portal>();var player=GameObject.Find("PlayerArmature");if(portal==null||player==null)return;
 if(stage==0){var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=portal.transform.position+Vector3.right*6-Vector3.up*.8f;cc.enabled=true;var movement=player.GetComponent<StarterAssets.ThirdPersonController>();if(movement!=null)movement.enabled=false;Time.timeScale=1;stage=1;started=EditorApplication.timeSinceStartup;return;}
 if(stage==1&&EditorApplication.timeSinceStartup-started>1){var cc=player.GetComponent<CharacterController>();cc.Move(Vector3.left*.08f);Physics.SyncTransforms();}
 }
}
