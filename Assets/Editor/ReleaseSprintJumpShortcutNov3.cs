using System;using System.IO;using System.Linq;using UnityEditor;using UnityEditor.ShortcutManagement;using UnityEngine;
[InitializeOnLoad]public static class ReleaseSprintJumpShortcutNov3{
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/jump-keyboard-check/";
 static ReleaseSprintJumpShortcutNov3(){EditorApplication.update+=Tick;}
 static void Tick(){if(!Directory.Exists(W)||File.Exists(W+"shortcut-fixed.txt")||EditorApplication.isCompiling||EditorApplication.isUpdating)return;try{
 var m=ShortcutManager.instance;var id="Window/Maximize View";var old=m.GetShortcutBinding(id);File.WriteAllText(W+"shortcut-before.txt",m.activeProfileId+"\n"+old.ToString());
 if(m.activeProfileId=="Default"){const string profile="Jogo - salto com Shift";if(!m.GetAvailableProfileIds().Contains(profile))m.CreateProfile(profile);m.activeProfileId=profile;}
 m.RebindShortcut(id,new ShortcutBinding());File.WriteAllText(W+"shortcut-fixed.txt","OK: "+id+" = "+m.GetShortcutBinding(id).ToString());
 foreach(var monitor in UnityEngine.Object.FindObjectsByType<JumpKeyboardMonitorRunner>())UnityEngine.Object.DestroyImmediate(monitor.gameObject);
 File.WriteAllText(W+"pending","once");
 }catch(Exception e){File.WriteAllText(W+"shortcut-fixed.txt","ERROR "+e);Debug.LogException(e);}}
}
