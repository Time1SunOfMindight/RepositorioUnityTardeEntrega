using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class LobbyFadePreview
{
 const string Request="Logs/LobbyFadePreview.request";
 static double ready;
 static LobbyFadePreview(){EditorApplication.update+=Poll;EditorApplication.playModeStateChanged+=Changed;}
 [MenuItem("Tools/Lobby/Demonstrar retorno")]
 public static void Demonstrate(){if(Application.isPlaying){PlayNow();return;}if(SceneManager.GetActiveScene().name!="Lobby"){EditorUtility.DisplayDialog("Demonstrar retorno","Abra a cena Lobby para demonstrar a transicao.","OK");return;}SessionState.SetBool("LobbyFadePreview.Pending",true);EditorApplication.isPlaying=true;}
 [MenuItem("Tools/Lobby/Repetir demonstracao")]
 static void Repeat(){if(Application.isPlaying)PlayNow();else Demonstrate();}
 static void Changed(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("LobbyFadePreview.Pending",false))ready=EditorApplication.timeSinceStartup+1.5;}
 static void Poll(){if(File.Exists(Request)&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating){File.Delete(Request);Demonstrate();}if(!Application.isPlaying||!SessionState.GetBool("LobbyFadePreview.Pending",false)||EditorApplication.timeSinceStartup<ready)return;SessionState.SetBool("LobbyFadePreview.Pending",false);PlayNow();}
 static void PlayNow(){var arrival=UnityEngine.Object.FindAnyObjectByType<LobbyReturnArrival>();if(arrival==null){Debug.LogWarning("Abra o Lobby para demonstrar o retorno.");return;}var gameView=EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));gameView.Show();gameView.Focus();var demo=UnityEngine.Object.FindAnyObjectByType<LobbyFadePreviewRecorder>();if(demo==null)demo=new GameObject("Previa temporaria do retorno").AddComponent<LobbyFadePreviewRecorder>();demo.Play(arrival);}
}
public sealed class LobbyFadePreviewRecorder:MonoBehaviour
{
 const string Work="C:/Users/49958944898/Documents/Codex/2026-10-19/ta/work/fade-demo-frames/";
 bool recording;
 public void Play(LobbyReturnArrival arrival){if(recording)return;StartCoroutine(Record(arrival));}
 IEnumerator Record(LobbyReturnArrival arrival){recording=true;bool previousBackground=Application.runInBackground;Application.runInBackground=true;Directory.CreateDirectory(Work);int index=0;string metadata="frame,progress,opacity\n";yield return new WaitForEndOfFrame();Save(index++);yield return new WaitForSecondsRealtime(.5f);arrival.PreviewTransition();while(LobbyReturnArrival.IsActive){yield return new WaitForEndOfFrame();metadata+=index+","+arrival.Progress.ToString(System.Globalization.CultureInfo.InvariantCulture)+","+arrival.FadeOpacity.ToString(System.Globalization.CultureInfo.InvariantCulture)+"\n";Save(index++);yield return null;}yield return new WaitForEndOfFrame();Save(index++);File.WriteAllText(Work+"frames.csv",metadata);File.WriteAllText(Work+"done.txt",index.ToString());Application.runInBackground=previousBackground;recording=false;}
 static void Save(int index){var image=ScreenCapture.CaptureScreenshotAsTexture();try{File.WriteAllBytes(Work+index.ToString("D3")+".png",image.EncodeToPNG());}finally{UnityEngine.Object.Destroy(image);}}
}
