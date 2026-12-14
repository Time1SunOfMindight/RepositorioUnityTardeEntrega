using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
[InitializeOnLoad]public static class VenusMineStoneBuildOct30{
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/mine-stone/";static Transform root;static Material rock;
 static VenusMineStoneBuildOct30(){EditorApplication.update+=Tick;}
 static void Tick(){if(!File.Exists(W+"pending")||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;File.Delete(W+"pending");try{Build();File.WriteAllText(W+"done","OK");}catch(Exception e){File.WriteAllText(W+"error",e.ToString());Debug.LogException(e);}}
 static GameObject Box(string name,Vector3 p,Vector3 size){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(root,false);g.transform.position=p;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=rock;return g;}
 static void Build(){const string path="Assets/Scenes/VenusInteriores/Venus_Mina.unity";var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(scene.path!=path)scene=EditorSceneManager.OpenScene(path);File.Copy(path,W+"Mina.before.unity",true);
 root=scene.GetRootGameObjects().Single(g=>g.name=="Mina - exploracao Loafbrr").transform;
 if(root.Find("Passagem final - pedra de apoio"))throw new Exception("Ja aplicado");
 foreach(var site in root.GetComponentsInChildren<VenusMineWorksite>(true)){if(!site.isCart)site.gameObject.SetActive(false);}
 var group=new GameObject("Passagem final - pedra de apoio");group.transform.SetParent(root,false);root=group.transform;
 rock=AssetDatabase.LoadAssetAtPath<Material>("Assets/02 - CENARIOS/Venus/MinaExploracaoOct29/Fundo de rocha das paredes.mat");
 var ledge=Box("Patamar rochoso - subir pela pedra",new Vector3(14,1.05f,27.65f),new Vector3(6.9f,2.1f,7.3f));
 var stone=new GameObject("Pedra para empurrar e subir");stone.transform.SetParent(root,false);stone.transform.position=new Vector3(14,0,19.5f);
 var model=PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LoafbrrAssets/MInesAndCaveSet/prefabs/Wall/Cave_Rocks_A.prefab")) as GameObject;if(!model)throw new Exception("Pedra ausente");model.transform.SetParent(stone.transform,false);
 var rs=model.GetComponentsInChildren<Renderer>();var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);model.transform.position+=stone.transform.position-bounds.center;var wrapper=new GameObject("Rocha natural").transform;wrapper.SetParent(stone.transform,false);model.transform.SetParent(wrapper,true);wrapper.localScale=new Vector3(2.15f/bounds.size.x,1.05f/bounds.size.y,1.8f/bounds.size.z);wrapper.localPosition=Vector3.up*.525f;
 foreach(var c in model.GetComponentsInChildren<Collider>())c.enabled=false;foreach(var r in rs)r.sharedMaterials=r.sharedMaterials.Select(m=>rock).ToArray();
 var box=stone.AddComponent<BoxCollider>();box.center=Vector3.up*.525f;box.size=new Vector3(2.15f,1.05f,1.8f);
 var drag=stone.AddComponent<VenusMineDrag>();drag.movable=stone.transform;drag.solid=box;drag.reach=1.05f;
 var pose=stone.AddComponent<VenusMinePushPose>();pose.drag=drag;
 var escape=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<VenusMineEscape>()).Single();
 escape.exitArea.position=new Vector3(16,3.06f,27.3f);escape.finalExit.transform.position=new Vector3(14,2.1f,29.4f);
 var support=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t=>t.name=="Apoio da tocha");if(support)support.position=new Vector3(16,2.5f,27.3f);
 Physics.SyncTransforms();
 if(ledge.GetComponent<Collider>().bounds.max.y<2.09f||box.bounds.max.y>1.1f)throw new Exception("Alturas incorretas");
 if(!Physics.Raycast(new Vector3(14,4,26),Vector3.down,out var hit,5)||Mathf.Abs(hit.point.y-2.1f)>.05f)throw new Exception("Patamar sem piso");
 if(!Physics.Raycast(new Vector3(14,3,19.5f),Vector3.down,out hit,4)||Mathf.Abs(hit.point.y-1.05f)>.05f)throw new Exception("Pedra sem apoio");
 var player=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<StarterAssets.ThirdPersonController>()).Single();if(player.JumpHeight>=2.1f)throw new Exception("Salto permite ignorar pedra");
 EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 File.WriteAllText(W+"validation.txt","PASSOU: entulho antigo desativado; pedra natural com colisao caminhavel; patamar de 2.1 m maior que salto; pedra de 1.05 m permite subida em duas etapas; tocha e saida movidas para outro lado; pose de empurrar com duas maos e caminhada reduzida.");
 }
}
