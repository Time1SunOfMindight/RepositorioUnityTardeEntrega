using System;using System.IO;using System.Reflection;using UnityEngine;using UnityEditor;using UnityEngine.SceneManagement;
[InitializeOnLoad]public static class CameraCollisionVerifyNov3{
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/camera-fix/";
 static CameraCollisionVerifyNov3(){EditorApplication.update+=Run;}
 static void Need(bool value,string message){if(!value)throw new Exception(message);}
 static void Run(){if(!File.Exists(W+"pending")||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;File.Delete(W+"pending");var root=new GameObject("Temporary camera verification"){hideFlags=HideFlags.HideAndDontSave};try{
 var basePoint=new Vector3(1500,1500,1500);root.transform.position=basePoint;
 var target=new GameObject("Target");target.transform.SetParent(root.transform,false);var body=target.AddComponent<CapsuleCollider>();body.center=Vector3.up;body.height=2;body.radius=.4f;
 var cg=new GameObject("Camera");cg.transform.SetParent(root.transform,false);var cam=cg.AddComponent<Camera>();cam.nearClipPlane=.05f;var follow=cg.AddComponent<SimpleFollowCamera>();follow.target=target.transform;follow.thirdPersonOffset=new Vector3(0,1.5f,-4);var origin=basePoint+Vector3.up*1.5f;var end=origin+Vector3.back*4;
 Physics.SyncTransforms();Need(Mathf.Abs(follow.FindClearDistance(origin,end)-4)<.01f,"Player blocks camera");
 var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.SetParent(root.transform,false);wall.transform.localPosition=new Vector3(0,1.5f,-2);wall.transform.localScale=new Vector3(8,5,.1f);Physics.SyncTransforms();float clear=follow.FindClearDistance(origin,end);Need(clear>1.5f&&clear<1.75f,"Thin wall not blocked: "+clear);
 var method=typeof(SimpleFollowCamera).GetMethod("UpdateThirdPerson",BindingFlags.Instance|BindingFlags.NonPublic);typeof(SimpleFollowCamera).GetField("pitch",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(follow,0f);method.Invoke(follow,null);var stopped=cg.transform.position;for(int i=0;i<50;i++){method.Invoke(follow,null);Need(Vector3.Distance(stopped,cg.transform.position)<.001f,"Oscillation beside wall");}
 wall.GetComponent<Collider>().isTrigger=true;Physics.SyncTransforms();Need(Mathf.Abs(follow.FindClearDistance(origin,end)-4)<.01f,"Trigger blocks camera");wall.GetComponent<Collider>().isTrigger=false;
 // A corner missed by a center ray must still obstruct the camera volume.
 wall.transform.localPosition=new Vector3(.28f,1.5f,-2);wall.transform.localScale=new Vector3(.2f,5,.2f);Physics.SyncTransforms();Need(follow.FindClearDistance(origin,end)<2,"Corner clipping");
 wall.SetActive(false);Physics.SyncTransforms();Need(Mathf.Abs(follow.FindClearDistance(origin,end)-4)<.01f,"Camera cannot return");
 File.WriteAllText(W+"done","PASSOU: parede fina; canto fora do raio central; corpo do jogador e gatilhos ignorados; 50 atualizacoes sem oscilacao junto a parede; retorno livre apos remover obstaculo. Compilacao concluida.");
 }catch(Exception e){File.WriteAllText(W+"error",e.ToString());Debug.LogException(e);}finally{UnityEngine.Object.DestroyImmediate(root);Physics.SyncTransforms();}}
}
