using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad] public static class VenusExpandGroundOct23 {
 const string Report="C:/Users/49958944898/Documents/Codex/2026-10-23/na-x20/outputs/resultado-chao.txt";
 static VenusExpandGroundOct23(){EditorApplication.delayCall+=Run;}
 static Bounds BoundsOf(MeshRenderer r){var m=r.GetComponent<MeshFilter>().sharedMesh.bounds;var b=new Bounds(r.transform.TransformPoint(m.center),Vector3.zero);for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)b.Encapsulate(r.transform.TransformPoint(m.center+Vector3.Scale(m.extents,new Vector3(x,y,z))));return b;}
 static void Run(){if(!System.IO.Directory.Exists(System.IO.Path.GetDirectoryName(Report))||!System.IO.Directory.Exists(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(Report)),"work"))||File.Exists(Report))return;if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Run;return;}try{
 var s=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(s.name!="FaseVenus"||EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Abra FaseVenus fora de Play.");
 var all=s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)).ToArray();var ground=all.Single(r=>r.name=="pPlane1");var before=BoundsOf(ground);if(before.size.x<1||before.size.z<1)throw new Exception("Chao sem dimensoes validas.");
 EditorSceneManager.SaveScene(s);File.Copy(s.path,"C:/Users/49958944898/Documents/Codex/2026-10-23/na-x20/work/FaseVenus-antes-expandir-chao.unity",true);
 float far=s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>(true)).Select(c=>c.farClipPlane).DefaultIfEmpty(1000).Max();float width=Mathf.Max(5000,far*3+300);float factor=Mathf.Max(width/before.size.x,width/before.size.z);
 Undo.RecordObject(ground.transform,"Expandir chao de Venus");Undo.RecordObject(ground.gameObject,"Ativar chao");ground.gameObject.SetActive(true);
 // Preserve vertical scale and ground elevation while extending both horizontal axes.
 var oldScale=ground.transform.localScale;ground.transform.localScale=new Vector3(oldScale.x*factor,oldScale.y,oldScale.z*factor);var after=BoundsOf(ground);ground.transform.position+=new Vector3(-after.center.x,before.max.y-after.max.y,-8-after.center.z);
 PrefabUtility.RecordPrefabInstancePropertyModifications(ground.transform);PrefabUtility.RecordPrefabInstancePropertyModifications(ground.gameObject);
 Physics.SyncTransforms();after=BoundsOf(ground);if(Mathf.Min(after.size.x,after.size.z)<width*.99f)throw new Exception("Dimensao final abaixo da prevista.");
 EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);Selection.activeGameObject=ground.gameObject;
 File.WriteAllText(Report,"OK: chao expandido e cena FaseVenus salva.\nAntes: "+before+"\nDepois: "+after+"\nDistancia maxima das cameras: "+far+"\nAltura do piso preservada: "+before.max.y+" -> "+after.max.y);
 }catch(Exception e){File.WriteAllText(Report,"FALHA: "+e);Debug.LogException(e);}}
}
