using System.IO;using System.Linq;using System.Reflection;using UnityEngine;using UnityEditor;
[InitializeOnLoad]public static class MineMountPreviewNov3{
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/mine-lowpoly-mounts/";
 static MineMountPreviewNov3(){EditorApplication.update+=Run;}
 static void Run(){if(File.Exists(W+"preview.done")||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlaying)return;var torch=UnityEngine.Object.FindObjectsByType<Transform>().Where(t=>t.name.StartsWith("Tocha de parede - ")&&t.name.EndsWith("Quaternius")).OrderBy(t=>(t.position-new Vector3(-28,2,-28)).sqrMagnitude).FirstOrDefault();if(!torch)return;var capture=typeof(MineWallTorchesNov3).GetMethod("Capture",BindingFlags.NonPublic|BindingFlags.Static);capture.Invoke(null,new object[]{torch.position+torch.forward*1.25f+torch.right*.7f+Vector3.up*.35f,torch.position+Vector3.up*.25f,W+"encaixe.png"});capture.Invoke(null,new object[]{new Vector3(-27.5f,1.8f,-29.5f),new Vector3(-23,1.2f,-28),W+"paredes.png"});File.WriteAllText(W+"preview.done","OK");}
}
