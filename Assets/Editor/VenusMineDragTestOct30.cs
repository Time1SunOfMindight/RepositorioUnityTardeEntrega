using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;
[InitializeOnLoad]public static class VenusMineDragTestOct30{
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/mine-drag/";
 static VenusMineDragTestOct30(){EditorApplication.update+=Run;}
 static void Run(){if(!Directory.Exists(W)||File.Exists(W+"test.done")||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlaying)return;
 var p=UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();if(!p)return;
 Vector3 saved=p.transform.position;var cc=p.GetComponent<CharacterController>();bool enabled=cc&&cc.enabled;GameObject obj=null,wall=null;
 try{
 if(cc)cc.enabled=false;p.transform.position=new Vector3(0,100,-2);
 obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.transform.position=new Vector3(0,101,0);var drag=obj.AddComponent<VenusMineDrag>();drag.movable=obj.transform;drag.solid=obj.GetComponent<BoxCollider>();Physics.SyncTransforms();
 if(!drag.BeginDrag())throw new Exception("Nao agarrou perto");
 var a=obj.transform.position;drag.MoveWithPlayer(Vector3.right*.25f);if(Vector3.Distance(obj.transform.position,a+Vector3.right*.25f)>.01f)throw new Exception("Nao acompanhou movimento");
 drag.Release();a=obj.transform.position;drag.MoveWithPlayer(Vector3.right);if(obj.transform.position!=a||drag.IsDragging)throw new Exception("Nao soltou");
 if(!drag.BeginDrag())throw new Exception("Nao reagarrar");
 wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=obj.transform.position+Vector3.right*1.1f;Physics.SyncTransforms();a=obj.transform.position;var displacement=drag.MoveWithPlayer(Vector3.right);if(displacement.x>.2f)throw new Exception("Atravessou parede");
 drag.Release();p.transform.position=new Vector3(30,100,30);if(drag.BeginDrag())throw new Exception("Agarrou longe");
 File.WriteAllText(W+"test.done","PASSOU: agarrar perto; acompanhar deslocamento; largar sem continuar movendo; colidir com parede; bloquear interacao distante.");
 }catch(Exception e){File.WriteAllText(W+"test.done","FALHOU "+e);Debug.LogException(e);}finally{if(obj)UnityEngine.Object.DestroyImmediate(obj);if(wall)UnityEngine.Object.DestroyImmediate(wall);p.transform.position=saved;if(cc)cc.enabled=enabled;}
 }
}
