using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System.IO;
[InitializeOnLoad]public static class TestTemplePortal{
 const string Out="C:/Users/49958944898/Documents/Codex/2026-10-09/co/outputs/teste-portal.txt";
 static double started;static int stage;
 static TestTemplePortal(){EditorApplication.update+=Tick;}
 static void Tick(){
 if(!SessionState.GetBool("TemplePortalTesting",false)){
 if(!File.Exists("Logs/TestTemplePortal.request")||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
 File.Delete("Logs/TestTemplePortal.request");SessionState.SetBool("TemplePortalTesting",true);SessionState.SetFloat("TempleTestStart",(float)EditorApplication.timeSinceStartup);EditorApplication.isPlaying=true;return;}
 if(!Application.isPlaying)return;
 var name=SceneManager.GetActiveScene().name;
 if(name=="Loading"){SessionState.SetBool("TempleSawLoading",true);}
 if(name=="Lobby"){File.WriteAllText(Out,SessionState.GetBool("TempleSawLoading",false)?"SUCCESS: personagem entrou no trigger; Loading abriu; Lobby carregou.":"FAIL: Loading nao observado.");SessionState.SetBool("TemplePortalTesting",false);EditorApplication.isPlaying=false;return;}
 if(EditorApplication.timeSinceStartup-SessionState.GetFloat("TempleTestStart",0)>50){File.WriteAllText(Out,"FAIL: tempo excedido na cena "+name);SessionState.SetBool("TemplePortalTesting",false);EditorApplication.isPlaying=false;return;}
 if(name!="FaseTerra2")return;
 var portal=Object.FindAnyObjectByType<Portal>();var player=GameObject.Find("PlayerArmature");if(portal==null||player==null)return;
 if(stage==0){var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=portal.transform.position+Vector3.right*4;cc.enabled=true;stage=1;started=EditorApplication.timeSinceStartup;return;}
 if(stage==1&&EditorApplication.timeSinceStartup-started>1){var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=portal.transform.position-Vector3.up*.8f;cc.enabled=true;Physics.SyncTransforms();stage=2;}
 }
}
