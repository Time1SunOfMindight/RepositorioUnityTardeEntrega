using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class LabAssetSwapOct28 {
 public static void Run(){
 const string scenePath="Assets/Scenes/VenusInteriores/Venus_Laboratorio.unity";
 const string report="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/outputs/trocas.txt";
 if(!File.Exists("C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/Laboratorio-antes.unity"))File.Copy(scenePath,"C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/Laboratorio-antes.unity",true);
 var scene=EditorSceneManager.OpenScene(scenePath);
 var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
 var targets=all.Where(t=>t.name=="Frasco âmbar" && t.gameObject.activeInHierarchy).ToArray();
 int count=0;
 foreach(var old in targets){
 string file=old.name=="Estante de consumíveis"?"Shelf_Framed":(count%2==0?"Potion_Blue":"Potion_Red");
 string path="Assets/Gridness Studios/Elementary Dungeon Pack Lite/Prefabs/"+file+".prefab";
 var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!prefab)throw new Exception(path);
 var renderers=old.GetComponentsInChildren<Renderer>();if(renderers.Length==0)continue;
 Bounds bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
 var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);obj.name=old.name+" - "+file;
 obj.transform.rotation=old.rotation;
 var rr=obj.GetComponentsInChildren<Renderer>();Bounds nb=rr[0].bounds;foreach(var r in rr)nb.Encapsulate(r.bounds);
 float factor=Mathf.Min(bounds.size.x/Mathf.Max(nb.size.x,.001f),bounds.size.y/Mathf.Max(nb.size.y,.001f),bounds.size.z/Mathf.Max(nb.size.z,.001f));
 obj.transform.localScale*=factor;
 rr=obj.GetComponentsInChildren<Renderer>();nb=rr[0].bounds;foreach(var r in rr)nb.Encapsulate(r.bounds);
 obj.transform.position+=new Vector3(bounds.center.x-nb.center.x,bounds.min.y-nb.min.y,bounds.center.z-nb.center.z);
 obj.transform.SetParent(old.parent,true);old.gameObject.SetActive(false);count++;
 }
 if(count==0)throw new Exception("Nenhum objeto encontrado");
 EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
 File.WriteAllText(report,"OK: "+count+" objetos substituídos por assets existentes (Potion_Blue, Potion_Red, Shelf_Framed). Originais desativados e backup preservado.");
 }
}

