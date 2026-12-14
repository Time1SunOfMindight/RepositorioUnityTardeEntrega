using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad] public static class VenusTowerRepairOct23 {
 const string Report="C:/Users/49958944898/Documents/Codex/2026-10-23/na-x20/outputs/resultado-torres.txt";
 static VenusTowerRepairOct23(){EditorApplication.delayCall+=Run;}
 static Bounds B(GameObject g){var rr=g.GetComponentsInChildren<MeshRenderer>();var b=rr[0].bounds;foreach(var r in rr.Skip(1))b.Encapsulate(r.bounds);return b;}
 static void Fit(GameObject g,Vector3 p,float height){g.transform.localScale=Vector3.one;var b=B(g);g.transform.localScale*=height/b.size.y;b=B(g);g.transform.position+=new Vector3(p.x-b.center.x,p.y-b.min.y,p.z-b.center.z);}
 static void Run(){
 if(!System.IO.Directory.Exists(System.IO.Path.GetDirectoryName(Report))||!System.IO.Directory.Exists(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(Report)),"work"))||File.Exists(Report))return;
 if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Run;return;}
 try{
 var s=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(s.name!="FaseVenus"||EditorApplication.isPlaying)throw new Exception("Cena inesperada");
 EditorSceneManager.SaveScene(s);
 File.Copy(s.path,"C:/Users/49958944898/Documents/Codex/2026-10-23/na-x20/work/FaseVenus-antes-torres.unity",true);
 var root=s.GetRootGameObjects().Single(x=>x.name=="Torres atualizadas");
 Undo.IncrementCurrentGroup();Undo.SetCurrentGroupName("Restaurar torres atras das plataformas");
 var positions=new[]{new Vector3(-57,5,45),new Vector3(57,5,45),new Vector3(-57,5,-44),new Vector3(57,5,-44)};
 var towers=root.transform.Cast<Transform>().Where(t=>t.name.StartsWith("Torre Venus ")).ToArray();if(towers.Length!=4)throw new Exception("Esperadas quatro torres");
 for(int i=0;i<4;i++){var g=towers[i].gameObject;Undo.RecordObject(g,"Ativar torre");Undo.RecordObject(g.transform,"Posicionar torre");g.SetActive(true);Fit(g,positions[i],24);PrefabUtility.RecordPrefabInstancePropertyModifications(g);PrefabUtility.RecordPrefabInstancePropertyModifications(g.transform);}
 var central=root.transform.Find("Torre central - novo modelo").gameObject;Undo.RecordObject(central.transform,"Corrigir escala da central");Fit(central,new Vector3(0,5,2),34);PrefabUtility.RecordPrefabInstancePropertyModifications(central.transform);
 Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);
 Selection.activeGameObject=root; if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.LookAt(new Vector3(0,12,0),Quaternion.Euler(48,0,0),110,true);
 File.WriteAllText(Report,"OK: quatro torres Venus ativas atras das quatro plataformas. Central com proporcao uniforme e base y=5. Cena salva.\n"+string.Join("\n",towers.Select(t=>t.name+": "+B(t.gameObject)))+"\nCentral: "+B(central));
 }catch(Exception e){File.WriteAllText(Report,"FALHA: "+e);Debug.LogException(e);}
 }
}
