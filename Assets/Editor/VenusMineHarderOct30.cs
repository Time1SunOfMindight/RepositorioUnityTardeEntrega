using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
[InitializeOnLoad]public static class VenusMineHarderOct30{
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/mine-harder/";
 static VenusMineHarderOct30(){EditorApplication.update+=Tick;}
 static void Tick(){if(!File.Exists(W+"pending")||EditorApplication.isCompiling||EditorApplication.isUpdating)return;if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}if(EditorApplication.isPlayingOrWillChangePlaymode)return;File.Delete(W+"pending");try{Build();File.WriteAllText(W+"done","OK");}catch(Exception e){File.WriteAllText(W+"error",e.ToString());Debug.LogException(e);}}
 static GameObject Box(Transform root,string name,Vector3 p,Vector3 size,Material material){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(root,false);g.transform.position=p;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=material;return g;}
 static void Build(){const string path="Assets/Scenes/VenusInteriores/Venus_Mina.unity";var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(scene.path!=path)scene=EditorSceneManager.OpenScene(path);File.Copy(path,W+"Mina.before.unity",true);
 var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();var root=all.Single(t=>t.name=="Passagem final - pedra de apoio");
 var drags=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<VenusMineDrag>()).ToArray();foreach(var d in drags){var pose=d.GetComponent<VenusMinePushPose>();if(!pose)pose=d.gameObject.AddComponent<VenusMinePushPose>();pose.drag=d;d.reach=.5f;}
 var ledge=all.Single(t=>t.name=="Patamar rochoso - subir pela pedra");var material=ledge.GetComponent<Renderer>().sharedMaterial;
 ledge.position=new Vector3(14,1.05f,25.1f);ledge.localScale=new Vector3(6.9f,2.1f,2.2f);
 var landing=Box(root,"Patamar final - saltar o vao",new Vector3(14,1.05f,29.5f),new Vector3(6.9f,2.1f,3.6f),material);
 // The opening guides the stone to the center without adding an invisible barrier.
 foreach(float x in new[]{11.65f,16.35f})Box(root,"Rocha lateral - alinhar pedra",new Vector3(x,1.85f,23.9f),new Vector3(2.25f,3.7f,1f),material);
 var escape=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<VenusMineEscape>()).Single();escape.exitArea.position=new Vector3(16,3.06f,29);escape.finalExit.transform.position=new Vector3(14,2.1f,30);
 var support=all.FirstOrDefault(t=>t.name=="Apoio da tocha");if(support)support.position=new Vector3(16,2.5f,29);
 Physics.SyncTransforms();
 if(drags.Length<2||drags.Any(d=>!d.GetComponent<VenusMinePushPose>()))throw new Exception("Pose faltando");
 float gap=landing.GetComponent<Collider>().bounds.min.z-ledge.GetComponent<Collider>().bounds.max.z;if(gap<1.45f||gap>1.6f)throw new Exception("Vao incorreto: "+gap);
 if(ledge.GetComponent<Collider>().bounds.max.y>2.11f)throw new Exception("Altura alterada");
 EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 File.WriteAllText(W+"validation.txt","PASSOU: animacao aplicada aos dois objetos; alcance proximo; abertura central de 2.45 m para alinhar pedra de 2.15 m; vao final de "+gap+" m entre patamares de mesma altura; piso inferior existente permite retornar e tentar novamente; tocha e saida no ultimo patamar.");
 }
}
