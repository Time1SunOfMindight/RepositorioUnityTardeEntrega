using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
[InitializeOnLoad]
public static class SolModelSetup {
 static double ready;const string Model="Assets/02 - CENARIOS/Player/Sol/Sol.fbx";
 static SolModelSetup(){ready=EditorApplication.timeSinceStartup+4;EditorApplication.update+=Poll;}
 static void Poll(){if(!File.Exists("Logs/Sol.inspect")||EditorApplication.timeSinceStartup<ready||EditorApplication.isCompiling||EditorApplication.isUpdating)return;if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}File.Delete("Logs/Sol.inspect");try{Inspect();}catch(Exception e){File.WriteAllText("Logs/Sol-model.txt",e.ToString());}}
 static void Inspect(){var model=AssetDatabase.LoadAssetAtPath<GameObject>(Model);if(model==null)throw new Exception("Modelo não importado");string s="MODEL\n";foreach(var t in model.GetComponentsInChildren<Transform>(true))s+=t.name+" pos="+t.localPosition+" scale="+t.localScale+"\n";foreach(var r in model.GetComponentsInChildren<Renderer>(true))s+="RENDER "+r.name+" "+r.bounds+" "+string.Join(",",r.sharedMaterials.Select(m=>m==null?"null":m.name+":"+m.shader.name))+"\n";foreach(var a in AssetDatabase.LoadAllAssetsAtPath(Model))if(a is Avatar avatar)s+="AVATAR "+avatar.name+" valid="+avatar.isValid+" human="+avatar.isHuman+"\n";File.WriteAllText("Logs/Sol-model.txt",s);}
}
