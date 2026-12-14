using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
[InitializeOnLoad] public static class VenusMineDragInstallOct30 {
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/mine-drag/";
 static VenusMineDragInstallOct30(){EditorApplication.update+=Tick;}
 static void Tick(){if(!File.Exists(W+"pending")||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;File.Delete(W+"pending");try{Run();File.WriteAllText(W+"done","OK");}catch(Exception e){File.WriteAllText(W+"error",e.ToString());Debug.LogException(e);}}
 static void Run(){
 const string path="Assets/Scenes/VenusInteriores/Venus_Mina.unity";
 var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(scene.path!=path)scene=EditorSceneManager.OpenScene(path);
 File.Copy(path,W+"Mina.before.unity",true);
 var sites=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<VenusMineWorksite>(true)).ToArray();
 if(sites.Length!=2)throw new Exception("Esperados dois objetos");
 foreach(var site in sites){
 site.enabled=false;if(site.dust)site.dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
 Transform movable;BoxCollider box;
 if(site.isCart){movable=site.visual;box=site.barrier as BoxCollider;}
 else{
 site.visual.gameObject.SetActive(false);site.barrier.enabled=false;
 var crate=GameObject.CreatePrimitive(PrimitiveType.Cube);crate.name="Caixa de madeira - segure E e arraste";crate.transform.SetParent(site.transform,false);crate.transform.localPosition=new Vector3(0,.95f,0);crate.transform.localScale=new Vector3(2.2f,1.8f,1.5f);
 var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/02 - CENARIOS/Venus/MinaExploracaoOct29/Madeira da alavanca.mat");crate.GetComponent<Renderer>().sharedMaterial=mat;
 movable=crate.transform;box=crate.GetComponent<BoxCollider>();
 // Wooden bands make the simple movable crate readable.
 for(int i=0;i<2;i++){var band=GameObject.CreatePrimitive(PrimitiveType.Cube);band.name="Travessa da caixa";band.transform.SetParent(crate.transform,false);band.transform.localPosition=new Vector3(0,i==0?-.32f:.32f,-.51f);band.transform.localScale=new Vector3(1.03f,.09f,.05f);band.GetComponent<Renderer>().sharedMaterial=mat;UnityEngine.Object.DestroyImmediate(band.GetComponent<Collider>());}
 }
 var drag=site.GetComponent<VenusMineDrag>();if(!drag)drag=site.gameObject.AddComponent<VenusMineDrag>();drag.movable=movable;drag.solid=box;box.enabled=true;
 if(!box||!movable)throw new Exception("Objeto sem colisao");
 }
 EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 File.WriteAllText(W+"validation.txt","OK: dois objetos configurados; interacoes por tempo desativadas; entulho substituido por caixa; colisores ativos. Compilacao concluida.");
 }
}
