using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using StarterAssets;
/// <summary>Encounter health and explicit player-controlled respawn at the arena gate.</summary>
[DisallowMultipleComponent] public sealed class GuardianEncounterVitality:MonoBehaviour {
 [Min(1)] public float maxHealth=100;
 [Min(0)] public float respawnWait=.65f;
 [Min(.1f)] public float fadeSeconds=.65f;
 [Min(0)] public float blackHoldSeconds=.65f;
 public float CurrentHealth {get;private set;}
 public float NormalizedHealth=>Mathf.Clamp01(CurrentHealth/Mathf.Max(1,maxHealth));
 public bool IsDown {get;private set;}
 public bool IsRespawning=>retry!=null;
 public bool CanRespawn=>IsDown&&!IsRespawning&&Time.unscaledTime-downAt>=.9f&&(deathAnimation==null||!deathAnimation.IsPlaying||deathAnimation.IsSettled);
 public float BlackAlpha {get;private set;}
 public Vector3 LastRespawnPosition {get;private set;}
 float displayedHealth=1,healthVelocity;
 public float DisplayedHealth=>displayedHealth;
 public bool HudVisible=>boss!=null&&!IsDown&&!IsRespawning&&!boss.BriefingOpen&&(boss.cinematic==null||!boss.cinematic.IsPlaying)&&(boss.GetComponent<GuardianCalmingDialogue>()==null||!boss.GetComponent<GuardianCalmingDialogue>().IsOpen);
 public event System.Action<float,float> HealthChanged;
 public event System.Action Downed;
 ArenaBossEmergence boss;SolPortableController movement;SolPortableDodge dodge;SolPortableInputs input;SolPortablePush push;SolPortableCamera follow;
 bool moveEnabled,dodgeEnabled,pushEnabled,followEnabled,cursorVisible,inputLocked,inputLook,ownsControls;
 GuardianPlayerDeathAnimation deathAnimation;
 CursorLockMode cursorLock;
 float protectedUntil,downAt;Coroutine retry;
 void Awake(){CurrentHealth=maxHealth;movement=GetComponent<SolPortableController>();dodge=GetComponent<SolPortableDodge>();input=GetComponent<SolPortableInputs>();push=GetComponent<SolPortablePush>();}
 void Update(){
  displayedHealth=Mathf.SmoothDamp(displayedHealth,NormalizedHealth,ref healthVelocity,.13f,Mathf.Infinity,Time.unscaledDeltaTime);
  if(CanRespawn&&((Keyboard.current!=null&&Keyboard.current.enterKey.wasPressedThisFrame)||(Gamepad.current!=null&&Gamepad.current.buttonSouth.wasPressedThisFrame)))RequestRespawn();
 }
 public void Initialize(ArenaBossEmergence owner){boss=owner;}
 public bool TakeDamage(float amount){
  if(amount<=0||IsDown||Time.time<protectedUntil||dodge!=null&&dodge.IsInvulnerable)return false;
  CurrentHealth=Mathf.Max(0,CurrentHealth-amount);protectedUntil=Time.time+.65f;HealthChanged?.Invoke(CurrentHealth,maxHealth);
  if(CurrentHealth<=0){
   IsDown=true;downAt=Time.unscaledTime;BlackAlpha=0;ownsControls=true;
   moveEnabled=movement!=null&&movement.enabled;dodgeEnabled=dodge!=null&&dodge.enabled;pushEnabled=push!=null&&push.enabled;
   follow=boss!=null&&boss.cinematic!=null?boss.cinematic.followCamera:Camera.main!=null?Camera.main.GetComponent<SolPortableCamera>():null;followEnabled=follow!=null&&follow.enabled;
   cursorLock=Cursor.lockState;cursorVisible=Cursor.visible;
   if(input!=null){inputLocked=input.cursorLocked;inputLook=input.cursorInputForLook;input.cursorLocked=input.cursorInputForLook=false;}
   if(dodge!=null)dodge.enabled=false;if(push!=null)push.enabled=false;if(follow!=null)follow.enabled=false;
   if(movement!=null){movement.ResetInteractionLocomotion();movement.enabled=false;}
   deathAnimation=GetComponent<GuardianPlayerDeathAnimation>();if(deathAnimation==null)deathAnimation=gameObject.AddComponent<GuardianPlayerDeathAnimation>();deathAnimation.Begin();
   Cursor.lockState=CursorLockMode.None;Cursor.visible=true;Downed?.Invoke();
  }
  return true;
 }
 public bool RequestRespawn(){if(!CanRespawn)return false;retry=StartCoroutine(Retry());return true;}
 IEnumerator Fade(float from,float to){for(float t=0;t<fadeSeconds;t+=Time.unscaledDeltaTime){BlackAlpha=Mathf.Lerp(from,to,Mathf.SmoothStep(0,1,t/fadeSeconds));yield return null;}BlackAlpha=to;}
 IEnumerator Retry(){
  yield return new WaitForSecondsRealtime(respawnWait);
  yield return Fade(0,1);
  // Teleport only after black covers the world; never rerun the entrance cinematic.
  if(boss!=null){
   if(deathAnimation!=null)deathAnimation.Restore();
   boss.ResetEncounterAfterDefeat();
   Transform gate=boss.cinematic!=null&&boss.cinematic.entrancePuzzle!=null?boss.cinematic.entrancePuzzle.transform:null;
   Vector3 start=gate!=null?gate.position:boss.standingPosition+boss.transform.forward*15;
   Vector3 inward=boss.standingPosition-start;inward.y=0;if(inward.sqrMagnitude<.01f)inward=-boss.transform.forward;inward.Normalize();
   if(gate!=null)start+=inward*5;
   float highest=float.NegativeInfinity;
   foreach(var hit in Physics.RaycastAll(start+Vector3.up*12,Vector3.down,30,movement!=null?movement.GroundLayers:~0,QueryTriggerInteraction.Ignore))
    if(!hit.transform.IsChildOf(transform)&&!hit.transform.IsChildOf(boss.transform)&&hit.normal.y>.65f&&hit.point.y>highest)highest=hit.point.y;
   if(!float.IsNegativeInfinity(highest))start.y=highest+.05f;
   var body=GetComponent<CharacterController>();bool wasEnabled=body!=null&&body.enabled;if(body!=null)body.enabled=false;
   Vector3 old=transform.position;transform.SetPositionAndRotation(start,Quaternion.LookRotation(inward));LastRespawnPosition=start;
   if(body!=null)body.enabled=wasEnabled;Physics.SyncTransforms();
   if(follow!=null)follow.transform.position+=start-old;
  }
  displayedHealth=1;healthVelocity=0;CurrentHealth=maxHealth;HealthChanged?.Invoke(CurrentHealth,maxHealth);
  yield return new WaitForSecondsRealtime(blackHoldSeconds);
  yield return Fade(1,0);
  IsDown=false;protectedUntil=Time.time+2;Restore();retry=null;
 }
 public void HealAfterDialogue()
 {
     if (IsDown || IsRespawning || CurrentHealth >= maxHealth) return;
     CurrentHealth = maxHealth;
     HealthChanged?.Invoke(CurrentHealth, maxHealth);
 }
 public void ResetHealth(){if(deathAnimation!=null)deathAnimation.Restore();displayedHealth=1;healthVelocity=0;CurrentHealth=maxHealth;IsDown=false;protectedUntil=Time.time+1.4f;HealthChanged?.Invoke(CurrentHealth,maxHealth);}
 void Restore(){
  if(!ownsControls)return;ownsControls=false;
  if(input!=null){input.move=input.look=Vector2.zero;input.jump=input.sprint=false;input.cursorLocked=inputLocked;input.cursorInputForLook=inputLook;}
  if(movement!=null){movement.ResumeAfterDodge();movement.enabled=moveEnabled;}if(dodge!=null)dodge.enabled=dodgeEnabled;if(push!=null)push.enabled=pushEnabled;if(follow!=null)follow.enabled=followEnabled;
  Cursor.lockState=cursorLock;Cursor.visible=cursorVisible;
 }
 void OnDisable(){if(retry!=null){StopCoroutine(retry);retry=null;}if(ownsControls){ResetHealth();BlackAlpha=0;Restore();}}
 void OnGUI(){
  if(HudVisible)GuardianHealthBars.DrawPlayer(displayedHealth);if(!IsDown&&!IsRespawning)return;
  int depth=GUI.depth;GUI.depth=-2000;
  float u=deathAnimation!=null&&deathAnimation.IsPlaying?Mathf.Clamp01((deathAnimation.Progress-.82f)/.18f):Mathf.Clamp01((Time.unscaledTime-downAt-.95f)/.65f);
  GuardianPresentation.Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.025f,.018f,.015f,u*.82f));
  GUI.Label(new Rect(0,Screen.height*.34f,Screen.width,Screen.height*.14f),"VOCÊ CAIU",GuardianPresentation.Heading(Mathf.RoundToInt(Screen.height*.052f),new Color(.7f,.32f,.24f,u),TextAnchor.MiddleCenter));
  float s=Mathf.Min(Screen.width/1280f,Screen.height/760f);Rect button=new Rect(Screen.width*.5f-140*s,Screen.height*.57f,280*s,52*s);
  if(!IsRespawning&&CanRespawn){bool old=GUI.enabled;GUI.enabled=old&&CanRespawn;bool hover=button.Contains(Event.current.mousePosition);GuardianPresentation.Fill(button,hover?new Color(.36f,.24f,.14f,.95f):new Color(.17f,.12f,.085f,.95f));GUI.Label(button,"RENASCER",GuardianPresentation.Text(Mathf.RoundToInt(19*s),new Color32(254,200,151,255),true,TextAnchor.MiddleCenter));if(GUI.Button(button,GUIContent.none,GUIStyle.none))RequestRespawn();GUI.enabled=old;GUI.Label(new Rect(button.x,button.yMax+12*s,button.width,28*s),"Enter / A",GuardianPresentation.Text(Mathf.RoundToInt(12*s),new Color(.7f,.65f,.57f),false,TextAnchor.MiddleCenter));}
  else if(IsRespawning) GUI.Label(button,"Retornando ao portão...",GuardianPresentation.Text(Mathf.RoundToInt(17*s),new Color(.8f,.73f,.61f),false,TextAnchor.MiddleCenter));
  if(BlackAlpha>0)GuardianPresentation.Fill(new Rect(0,0,Screen.width,Screen.height),new Color(0,0,0,BlackAlpha));GUI.depth=depth;
 }
}