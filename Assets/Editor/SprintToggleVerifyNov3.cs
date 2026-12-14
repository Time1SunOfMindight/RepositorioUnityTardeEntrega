using System;using System.IO;using UnityEngine;using UnityEditor;using UnityEditor.ShortcutManagement;
[InitializeOnLoad]public static class SprintToggleVerifyNov3{
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/sprint-toggle/";
 static SprintToggleVerifyNov3(){EditorApplication.update+=Tick;}
 static void Check(bool pass,string reason){if(!pass)throw new Exception(reason);}
 static void Tick(){if(!Directory.Exists(W)||File.Exists(W+"done")||EditorApplication.isCompiling||EditorApplication.isUpdating)return;GameObject g=null;try{
 g=new GameObject("Temporary sprint verification"){hideFlags=HideFlags.HideAndDontSave};var input=g.AddComponent<StarterAssets.StarterAssetsInputs>();input.MoveInput(Vector2.up);input.SprintInput(true);input.SprintInput(false);Check(input.sprint,"Soltar Shift cancelou corrida");input.JumpInput(true);Check(input.jump&&input.sprint,"Salto interrompe corrida");input.SprintInput(true);input.SprintInput(false);Check(!input.sprint,"Segundo toque nao cancelou");input.SprintInput(true);input.SprintInput(false);input.MoveInput(Vector2.zero);Check(!input.sprint,"Parar nao cancelou");input.toggleSprint=false;input.SprintInput(true);Check(input.sprint,"Modo segurar falhou");input.SprintInput(false);Check(!input.sprint,"Modo segurar nao soltou");
 var m=ShortcutManager.instance;if(m.activeProfileId=="Jogo - salto com Shift")m.activeProfileId="Default";
 foreach(var monitor in UnityEngine.Object.FindObjectsByType<JumpKeyboardMonitorRunner>())UnityEngine.Object.DestroyImmediate(monitor.gameObject);
 File.WriteAllText(W+"done","PASSOU: toque Shift mantem corrida apos soltar; salto independente; segundo toque encerra; parar movimento encerra; modo antigo disponivel. Atalho do editor restaurado.");
 }catch(Exception e){File.WriteAllText(W+"done","ERROR "+e);Debug.LogException(e);}finally{if(g)UnityEngine.Object.DestroyImmediate(g);}}
}
