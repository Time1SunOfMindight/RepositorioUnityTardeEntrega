using UnityEngine;
using UnityEngine.InputSystem;
[DefaultExecutionOrder(-100)]
public sealed class VenusMineEscape : MonoBehaviour {
 public Transform lever,leverPivot,gate,exitArea;public VenusStructureDoor finalExit;public bool exitOpened;
 Transform player;Vector3 gateClosed;Quaternion leverClosed;float openedAt=-100;float lookup;GUIStyle promptStyle;GUISkin promptSkin;
 public bool CanTakeTorch=>exitOpened;
 void Start(){if(gate)gateClosed=gate.localPosition;if(leverPivot)leverClosed=leverPivot.localRotation;if(finalExit)finalExit.enabled=false;}
 void FindPlayer(){if(!player&&Time.unscaledTime>=lookup){lookup=Time.unscaledTime+.5f;var p=Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();if(p)player=p.transform;}}
 public bool TryOpenExit(){FindPlayer();if(Time.timeScale<=0||exitOpened||!player||!lever||Vector3.Distance(player.position,lever.position)>2.6f)return false;exitOpened=true;openedAt=Time.time;return true;}
 void Update(){FindPlayer();if(exitOpened){float t=Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.time-openedAt)/.8f));if(gate)gate.localPosition=gateClosed+Vector3.up*(4.3f*t);if(leverPivot)leverPivot.localRotation=leverClosed*Quaternion.Euler(-65*t,0,0);}if(finalExit)finalExit.enabled=exitOpened&&VenusJourneyState.HasTorch&&Time.time-openedAt>1.1f;if(!player||Time.timeScale<=0||exitOpened||!lever||Vector3.Distance(player.position,lever.position)>2.6f)return;if((Keyboard.current!=null&&Keyboard.current.eKey.wasPressedThisFrame)||(Gamepad.current!=null&&Gamepad.current.buttonWest.wasPressedThisFrame))TryOpenExit();}
 void OnGUI(){if(Event.current.type!=EventType.Repaint||!player||Time.timeScale<=0||exitOpened||!lever||Vector3.Distance(player.position,lever.position)>2.6f)return;if(promptStyle==null||promptSkin!=GUI.skin){promptSkin=GUI.skin;promptStyle=new GUIStyle(GUI.skin.box){font=GameTypography.Body,fontSize=18,alignment=TextAnchor.MiddleCenter,wordWrap=true};}GUI.Box(new Rect((Screen.width-420)/2,Screen.height-125,420,52),"[E] Acionar alavanca e abrir a saída",promptStyle);}
}
