using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using StarterAssets;

[InitializeOnLoad]public static class VerifyTerraIntro
{
 const string Out="C:/Users/49958944898/Documents/Codex/2026-10-14/aba/outputs/";
 static int stage,lastShot=-1;static double start,next;static float shotStart;static bool shotCaptured;
 static readonly HashSet<int> seen=new HashSet<int>();
 static VerifyTerraIntro(){EditorApplication.update+=Tick;}
 static void Tick(){
 if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
 if(SessionState.GetBool("TerraIntroTest",false)&&!Application.isPlaying&&!EditorApplication.isPlayingOrWillChangePlaymode)SessionState.SetBool("TerraIntroTest",false);
 if(!SessionState.GetBool("TerraIntroTest",false)){
 if(!File.Exists("Logs/VerifyTerraIntro.request")||EditorApplication.isPlayingOrWillChangePlaymode)return;
 File.Delete("Logs/VerifyTerraIntro.request");SessionState.SetBool("TerraIntroTest",true);SessionState.SetBool("TerraIntroHadFont",PlayerPrefs.HasKey("Menu.TextSize"));SessionState.SetInt("TerraIntroOldFont",PlayerPrefs.GetInt("Menu.TextSize",0));File.WriteAllText(Out+"verificacao-introducao-terra.txt","");EditorApplication.isPlaying=true;return;}
 if(!Application.isPlaying||GamePreferences.Instance==null)return;
 try{
 if(stage==0){start=EditorApplication.timeSinceStartup;GamePreferences.Instance.SetTextSize(2);SceneManager.LoadScene("FaseTerra2");stage=1;return;}
 if(EditorApplication.timeSinceStartup-start>90)throw new Exception("Tempo excedido na etapa "+stage);
 var intro=UnityEngine.Object.FindAnyObjectByType<Terra2IntroCutscene>();
 if(stage==1){if(intro==null)return;
 if(Terra2IntroCutscene.IsActive&&intro.CurrentShot>=0){
 var player=UnityEngine.Object.FindAnyObjectByType<ThirdPersonController>();if(player.enabled||Time.timeScale!=0)throw new Exception("Personagem ou mundo nao foram suspensos durante a introducao.");
 seen.Add(intro.CurrentShot);
 if(lastShot!=intro.CurrentShot){lastShot=intro.CurrentShot;shotStart=Time.unscaledTime;shotCaptured=false;}
 if(!shotCaptured&&Time.unscaledTime-shotStart>.8f){ScreenCapture.CaptureScreenshot(Out+"intro-terra-plano-"+lastShot+".png");shotCaptured=true;}
 }
 if(!intro.Completed)return;
 if(intro.WasSkipped||seen.Count!=5||Terra2IntroCutscene.IsActive||Time.timeScale!=1||!UnityEngine.Object.FindAnyObjectByType<ThirdPersonController>().enabled)throw new Exception("Conclusao normal nao restaurou o jogo ou nao mostrou os cinco planos.");
 File.AppendAllText(Out+"verificacao-introducao-terra.txt","PASS: cinco planos exibidos; personagem e mundo suspensos; controle restaurado ao concluir.\n");next=EditorApplication.timeSinceStartup+1;stage=2;return;}
 if(stage==2&&EditorApplication.timeSinceStartup>next){ScreenCapture.CaptureScreenshot(Out+"intro-terra-primeiro-objetivo.png");SceneManager.LoadScene("FaseTerra2");stage=3;return;}
 if(stage==3&&intro!=null&&intro.CurrentShot>=0){
 if(Keyboard.current==null)throw new Exception("Teclado indisponivel para testar Espaco.");
 InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.Space));next=EditorApplication.timeSinceStartup+5;stage=4;return;}
 if(stage==4){if(intro!=null&&intro.Completed){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());if(!intro.WasSkipped||Terra2IntroCutscene.IsActive||Time.timeScale!=1||!UnityEngine.Object.FindAnyObjectByType<ThirdPersonController>().enabled)throw new Exception("Pular nao restaurou o controle.");File.AppendAllText(Out+"verificacao-introducao-terra.txt","PASS: Espaco pula a introducao e restaura o controle.\n");SceneManager.LoadScene("FaseTerra2");stage=5;return;}if(EditorApplication.timeSinceStartup>next)throw new Exception("Espaco nao pulou a introducao.");}
 if(stage==5&&intro!=null&&intro.CurrentShot>=0){SceneManager.LoadScene("Lobby");next=EditorApplication.timeSinceStartup+1;stage=6;return;}
 if(stage==6&&EditorApplication.timeSinceStartup>next){if(Terra2IntroCutscene.IsActive||Time.timeScale!=1)throw new Exception("Sair da fase deixou o mundo pausado.");File.AppendAllText(Out+"verificacao-introducao-terra.txt","PASS: trocar de cena durante a introducao nao deixa o jogo pausado.\n");Finish("SUCCESS: introducao automatica, cinco objetivos, Espaco e restauracao validados.");}
 }catch(Exception e){Finish("FAIL: "+e);Debug.LogException(e);}
 }
 static void Finish(string result){SessionState.SetBool("TerraIntroTest",false);File.AppendAllText(Out+"verificacao-introducao-terra.txt",result+"\n");try{GamePreferences.Instance.SetTextSize(SessionState.GetInt("TerraIntroOldFont",0));if(!SessionState.GetBool("TerraIntroHadFont",false))PlayerPrefs.DeleteKey("Menu.TextSize");PlayerPrefs.Save();}finally{Time.timeScale=1;EditorApplication.isPlaying=false;}}
}
