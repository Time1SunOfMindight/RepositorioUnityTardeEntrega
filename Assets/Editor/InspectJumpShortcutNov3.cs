using System.IO;using System.Linq;using UnityEditor;using UnityEditor.ShortcutManagement;
[InitializeOnLoad]public static class InspectJumpShortcutNov3{
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/jump-keyboard-check/";
 static InspectJumpShortcutNov3(){EditorApplication.update+=Tick;}
 static void Tick(){if(!Directory.Exists(W)||File.Exists(W+"shortcuts.txt")||EditorApplication.isCompiling||EditorApplication.isUpdating)return;var m=ShortcutManager.instance;File.WriteAllText(W+"shortcuts.txt",string.Join("\n",m.GetAvailableShortcutIds().Where(s=>s.ToLowerInvariant().Contains("maximiz")||m.GetShortcutBinding(s).ToString().ToLowerInvariant().Contains("space")).Select(s=>s+" = "+m.GetShortcutBinding(s).ToString())));}
}
