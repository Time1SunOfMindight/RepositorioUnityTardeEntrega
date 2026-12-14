#if UNITY_EDITOR
using System.IO;using System.Collections;using UnityEngine;using UnityEditor;
[InitializeOnLoad]public static class WebTorchNearVerifyNov4{
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/web-torch-near/";
 static WebTorchNearVerifyNov4(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
 static void Tick(){if(!File.Exists(W+"test.pending")||!File.Exists(W+"done")||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;File.Delete(W+"test.pending");File.WriteAllText(W+"running","once");EditorApplication.isPlaying=true;}
 static void Changed(PlayModeStateChange s){if(s!=PlayModeStateChange.EnteredPlayMode||!File.Exists(W+"running"))return;File.Delete(W+"running");new GameObject("Temporary proximity web verification").AddComponent<WebTorchNearRunner>();}
}
public sealed class WebTorchNearRunner:MonoBehaviour{
 IEnumerator Start(){const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/web-torch-near/";yield return new WaitForSeconds(.4f);var gate=Object.FindAnyObjectByType<VenusMinePassageGate>();var p=Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();VenusJourneyState.CollectTorch();yield return new WaitForSeconds(.3f);bool far=!gate.HasStartedOpening&&gate.barrier.activeSelf;
 VenusJourneyState.EquipTorch(false);var cc=p.GetComponent<CharacterController>();cc.enabled=false;p.transform.position=gate.barrier.transform.position+Vector3.back*1.7f;cc.enabled=true;Physics.SyncTransforms();yield return new WaitForSeconds(.3f);bool stored=!gate.HasStartedOpening;
 var patch=gate.webPieces[0];float y=patch.localPosition.y;VenusJourneyState.EquipTorch(true);yield return new WaitForSeconds(.5f);bool falling=gate.HasStartedOpening&&gate.barrier.activeSelf&&patch.localPosition.y<y-.1f;yield return new WaitForSeconds(1.5f);bool open=gate.IsOpen&&!gate.barrier.activeSelf;File.WriteAllText(W+"play.done",$"Tocha longe nao abre={far}; guardada nao abre={stored}; perto equipada faz cair={falling}; libera passagem={open}");EditorApplication.isPlaying=false;}
}
#endif
