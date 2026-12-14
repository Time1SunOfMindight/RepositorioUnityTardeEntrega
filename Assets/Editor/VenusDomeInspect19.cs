using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using UnityEngine.SceneManagement;
public static class VenusDomeInspect19{
 const string W="C:/Users/49958944898/Documents/Codex/2026-11-19/new-chat/work/";
 static VenusDomeInspect19(){EditorApplication.delayCall+=Run;}
 static string P(Transform t)=>t.parent?P(t.parent)+"/"+t.name:t.name;
 static void Run(){if(File.Exists(W+"dome-inspect19.txt"))return;if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.delayCall+=Run;return;}var s=SceneManager.GetActiveScene();File.WriteAllText(W+"dome-inspect19.txt",s.name+"\n"+string.Join("\n",s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Renderer>(true)).Where(r=>r.bounds.size.magnitude>35||r.name.ToLower().Contains("sphere")||r.name.ToLower().Contains("pula")).Select(r=>P(r.transform)+" active="+r.gameObject.activeInHierarchy+" enabled="+r.enabled+" bounds="+r.bounds+" materials="+string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"null")))));}
}
