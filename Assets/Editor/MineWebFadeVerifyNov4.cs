#if UNITY_EDITOR
using System.IO;using System.Collections;using System.Reflection;using UnityEngine;using UnityEngine.SceneManagement;using UnityEditor;
[InitializeOnLoad]public static class MineWebFadeVerifyNov4{
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/mine-web-fade/";
 static MineWebFadeVerifyNov4(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
 static void Tick(){if(!File.Exists(W+"test.pending")||!File.Exists(W+"done")||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;File.Delete(W+"test.pending");File.WriteAllText(W+"test.running","once");EditorApplication.isPlaying=true;}
 static void Changed(PlayModeStateChange s){if(s!=PlayModeStateChange.EnteredPlayMode||!File.Exists(W+"test.running"))return;File.Delete(W+"test.running");new GameObject("Temporary web fade verification").AddComponent<MineWebFadeRunner>();}
}
public sealed class MineWebFadeRunner:MonoBehaviour{
 bool loading;const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/mine-web-fade/";
 void Loaded(Scene s,LoadSceneMode mode){if(s.name=="Loading")loading=true;}
 IEnumerator Start(){DontDestroyOnLoad(gameObject);SceneManager.sceneLoaded+=Loaded;yield return new WaitForSeconds(.4f);var gate=Object.FindAnyObjectByType<VenusMinePassageGate>();bool closed=gate.barrier.activeSelf;var line=gate.barrier.GetComponentInChildren<LineRenderer>();var before=line.GetPosition(0);VenusJourneyState.CollectTorch();yield return new WaitForSeconds(.45f);bool anim=gate.barrier.activeSelf&&Vector3.Distance(before,line.GetPosition(0))>.01f;yield return new WaitForSeconds(1.1f);bool opened=gate.IsOpen&&!gate.barrier.activeSelf;
 var escape=Object.FindAnyObjectByType<VenusMineEscape>();escape.exitOpened=true;typeof(VenusMineEscape).GetField("openedAt",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(escape,Time.time-3);var p=Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();var cc=p.GetComponent<CharacterController>();cc.enabled=false;p.transform.position=escape.finalExit.transform.position;cc.enabled=true;Physics.SyncTransforms();yield return new WaitForSecondsRealtime(2.3f);
 File.WriteAllText(W+"play.done",$"Teia inicial={closed}; animacao intermediaria={anim}; abriu={opened}; chegou ao Loading={loading}; alpha preto antes de carregar={VenusTunnelFade.LastOpaqueAlpha}");SceneManager.sceneLoaded-=Loaded;EditorApplication.isPlaying=false;}
}
#endif
