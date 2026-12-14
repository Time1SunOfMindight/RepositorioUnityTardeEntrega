#if UNITY_EDITOR
using System.IO;using System.Collections;using UnityEngine;using UnityEditor;
[InitializeOnLoad]public static class WebBurnVerifyNov4{
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/web-burn/";
 static WebBurnVerifyNov4(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
 static void Tick(){if(!File.Exists(W+"test.pending")||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;File.Delete(W+"test.pending");File.WriteAllText(W+"running","once");EditorApplication.isPlaying=true;}
 static void Changed(PlayModeStateChange s){if(s!=PlayModeStateChange.EnteredPlayMode||!File.Exists(W+"running"))return;File.Delete(W+"running");new GameObject("Temporary proximity web verification").AddComponent<WebBurnRunner>();}
}
public sealed class WebBurnRunner:MonoBehaviour{
 IEnumerator Start(){const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/web-burn/";yield return new WaitForSeconds(.4f);var gate=Object.FindAnyObjectByType<VenusMinePassageGate>();var p=Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();var initialCC=p.GetComponent<CharacterController>();initialCC.enabled=false;p.transform.position=new Vector3(-28,.3f,-28);initialCC.enabled=true;VenusJourneyState.CollectTorch();yield return new WaitForSeconds(.3f);bool far=!gate.HasStartedOpening&&gate.barrier.activeSelf;
 VenusJourneyState.EquipTorch(false);var cc=p.GetComponent<CharacterController>();cc.enabled=false;p.transform.position=gate.barrier.transform.position+Vector3.back*1.7f;cc.enabled=true;Physics.SyncTransforms();yield return new WaitForSeconds(.3f);bool stored=!gate.HasStartedOpening;
 var patch=gate.webPieces[0];float y=patch.localPosition.y;VenusJourneyState.EquipTorch(true);yield return new WaitForSeconds(.5f);bool falling=gate.HasStartedOpening&&gate.barrier.activeSelf&&gate.GetComponentInChildren<ParticleSystem>()!=null;yield return new WaitForSeconds(1.5f);bool open=gate.IsOpen&&!gate.barrier.activeSelf;File.WriteAllText(W+"play.done",$"Tocha longe nao abre={far}; guardada nao abre={stored}; perto equipada inicia queima com brasas={falling}; libera passagem={open}");EditorApplication.isPlaying=false;}
}
#endif
