using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class SableOutlinePlayValidation
{
 const string Root="C:/Users/49958944898/Documents/Codex/2026-11-16/referenced-chatgpt-conversation-this-is-an/";
 static double started;
 static SableOutlinePlayValidation(){EditorApplication.update+=Tick;}
 static void Tick()
 {
  if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
  if(SessionState.GetBool("SablePlayPending",false))
  {
   if(!EditorApplication.isPlaying)return;
   if(started==0){started=EditorApplication.timeSinceStartup;return;}
   if(EditorApplication.timeSinceStartup-started<5)return;
   try {
    var cam=Camera.main;if(!cam)throw new Exception("No main camera");
    var old=cam.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1280,720,24);
    try {cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var img=new Texture2D(1280,720,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,1280,720),0,0);img.Apply();File.WriteAllBytes(Root+"outputs/Lobby-play-outline.png",img.EncodeToPNG());UnityEngine.Object.DestroyImmediate(img);}
    finally{cam.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);}
    var player=GameObject.FindGameObjectWithTag("Player");
    File.WriteAllText(Root+"outputs/outline-play-validation.txt","PLAY RENDER completed\nscene="+SceneManager.GetActiveScene().path+"\nframe="+Time.frameCount+"\ncamera="+cam.name+"\nplayer="+(player?player.name:"missing")+"\nshaderErrors="+ShaderUtil.ShaderHasError(Shader.Find("Custom/HardOutline"))+"\n");
   }catch(Exception e){File.WriteAllText(Root+"outputs/outline-play-validation.txt",e.ToString());}
   finally {SessionState.SetBool("SablePlayPending",false);EditorApplication.isPlaying=false;}
   return;
  }
  var request=Root+"work/sable-play.request";
  if(!File.Exists(request)||EditorApplication.isPlayingOrWillChangePlaymode)return;
  var report=Root+"outputs/outline-validation.txt";
  if(!File.Exists(report)||!File.ReadAllText(report).Contains("COMPLETE")||File.Exists(Root+"work/sable-validate.request"))return;
  if(SceneManager.GetActiveScene().isDirty){File.WriteAllText(Root+"outputs/outline-play-validation.txt","SKIPPED: unsaved scene preserved");File.Delete(request);return;}
  File.Delete(request);SessionState.SetBool("SablePlayPending",true);EditorApplication.isPlaying=true;
 }
}
