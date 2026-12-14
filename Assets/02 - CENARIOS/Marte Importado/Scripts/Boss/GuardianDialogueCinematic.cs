using UnityEngine;
/// <summary>Unscaled dialogue camera choreography with exact ownership restoration.</summary>
[DisallowMultipleComponent] public sealed class GuardianDialogueCinematic:MonoBehaviour {
 public bool IsRunning {get;private set;}
 public bool ReadyForChoices=>IsRunning&&!returning&&Time.unscaledTime-started>=1.05f;
 public bool IsReturning=>returning;
 ArenaBossEmergence boss;Camera camera;
 Vector3 savedPosition,fromPosition,toPosition,savedPlayerPosition;
 Quaternion savedRotation,fromRotation,toRotation,savedPlayerRotation;
 float savedFov,fromFov,toFov,started,shotAt,seconds;bool returning,response,angry;
 Vector3 forward,right; Bounds actorBounds; float actorHeight;
 public void Begin(ArenaBossEmergence owner){
  Abort();boss=owner;camera=boss.cinematic!=null?boss.cinematic.viewCamera:Camera.main;if(camera==null)return;
  savedPosition=camera.transform.position;savedRotation=camera.transform.rotation;savedFov=camera.fieldOfView;
  savedPlayerRotation=boss.player.rotation;savedPlayerPosition=boss.player.position;
  forward=boss.player.position-boss.transform.position;forward.y=0;if(forward.sqrMagnitude<.01f)forward=boss.transform.forward;forward.Normalize();right=Vector3.Cross(Vector3.up,forward);
  boss.player.rotation=Quaternion.LookRotation(-forward);boss.transform.rotation=Quaternion.LookRotation(forward);
  IsRunning=true;returning=response=angry=false;started=Time.unscaledTime;
  actorBounds=new Bounds(boss.transform.position+Vector3.up*3,Vector3.one);bool found=false;
  foreach(var r in boss.visual.GetComponentsInChildren<Renderer>()){
   if(!r.enabled||r is ParticleSystemRenderer||r is TrailRenderer||r is LineRenderer)continue;if(!found){actorBounds=r.bounds;found=true;}else actorBounds.Encapsulate(r.bounds);
  }
  actorHeight=Mathf.Max(3,actorBounds.size.y);
  var capsule=boss.player.GetComponent<CharacterController>();
  float height=capsule!=null&&capsule.bounds.size.y>.6f?capsule.bounds.size.y:1.85f;
  sunFace=boss.player.position+Vector3.up*(height*.83f);
  marsFace=actorBounds.center;
  marsFace.y=actorBounds.min.y+actorHeight*.81f;
  float span=Vector3.Distance(sunFace,marsFace);
  Vector3 center=(sunFace+marsFace)*.5f;
  float range=Mathf.Max(span*1.12f/Mathf.Max(.55f,camera.aspect/1.7f),actorHeight*1.45f);
  Vector3 a=SafePosition(center,center+right*range);
  Vector3 b=SafePosition(center,center-right*range);
  if((b-center).magnitude>(a-center).magnitude+.4f)right=-right;
  Wide(.9f);
 }
 Vector3 sunFace,marsFace;
 void Wide(float duration){
  Vector3 center=(sunFace+marsFace)*.5f;
  float span=Vector3.Distance(sunFace,marsFace);
  float range=Mathf.Max(span*1.12f/Mathf.Max(.55f,camera.aspect/1.7f),actorHeight*1.45f);
  Vector3 target=center-Vector3.up*(range*.095f);
  SetShot(target+right*range+Vector3.up*(range*.14f),target,43,duration);
 }
 public void FrameSpeaker(bool mars,bool wide,bool tense){
  if(!IsRunning||returning||camera==null)return;
  response=mars;angry=tense;
  if(wide){Wide(.65f);return;}
  Vector3 face=mars?marsFace:sunFace;
  float range=mars?actorHeight*.83f:Mathf.Max(2.25f,(sunFace.y-boss.player.position.y)*1.8f);
  Vector3 toward=mars?forward:-forward;
  Vector3 focus=face+toward*(range*.105f)-Vector3.up*(range*.10f);
  Vector3 eye=focus+(right*.8f+toward*.60f)*range+Vector3.up*range*(mars?-.05f:.12f);
  SetShot(eye,focus,39,.55f);

 } void SetShot(Vector3 position,Vector3 focus,float fov,float duration){
  fromPosition=camera.transform.position;fromRotation=camera.transform.rotation;fromFov=camera.fieldOfView;
  toPosition=SafePosition(focus,position);toRotation=Quaternion.LookRotation(focus-toPosition);toFov=fov;seconds=duration;shotAt=Time.unscaledTime;
 }
 Vector3 SafePosition(Vector3 focus,Vector3 position){
  Vector3 d=position-focus;float distance=d.magnitude;if(distance<.1f)return position;
  foreach(var hit in Physics.SphereCastAll(focus,.25f,d.normalized,distance,~0,QueryTriggerInteraction.Ignore)){
   if(hit.transform.IsChildOf(boss.transform)||hit.transform.IsChildOf(boss.player))continue;
   distance=Mathf.Min(distance,Mathf.Max(.5f,hit.distance-.15f));
  }
  return focus+d.normalized*distance;
 }
 GameObject letter;
 float deliveryAt;
 Quaternion armRest;
 Transform hand;
 bool delivering;
 public void DeliverLetter(){
  if(!IsRunning||returning||delivering)return;
  var prefab=Resources.Load<GameObject>("Campaign26/Carta");
  if(!prefab){ReturnToGameplay();return;}
  letter=Instantiate(prefab);
  foreach(var col in letter.GetComponentsInChildren<Collider>())col.enabled=false;
  var glow=letter.AddComponent<Light>();
  glow.color=new Color(1,.68f,.26f);glow.range=2.5f;glow.intensity=2.2f;
  var animator=boss.player.GetComponentInChildren<Animator>();
  hand=animator&&animator.isHuman?animator.GetBoneTransform(HumanBodyBones.RightHand):null;
  if(boss.rightArm)armRest=boss.rightArm.localRotation;
  fromPosition=camera.transform.position;fromRotation=camera.transform.rotation;fromFov=camera.fieldOfView;
  delivering=true;deliveryAt=Time.unscaledTime;
  letter.transform.position=LetterStart();
  FrameDelivery(0);
 }
 Vector3 LetterStart(){
  Vector3 chest=actorBounds.center+forward*(actorHeight*.23f)+Vector3.up*(actorHeight*.055f);
  if(!boss.rightArm)return chest;
  var arm=boss.rightArm;
  return Vector3.Lerp(chest,arm.position-arm.up*actorHeight*.24f,.5f)+forward*.22f;
 }
 void FrameDelivery(float t){
  float extend=Mathf.SmoothStep(0,1,t/.9f);
  float travel=Mathf.SmoothStep(0,1,(t-1.05f)/2.15f);
  float settle=Mathf.SmoothStep(0,1,(t-3.25f)/.75f);
  boss.ApplyConversationPose(.85f,false);
  if(boss.rightArm)boss.rightArm.localRotation=armRest*Quaternion.Euler(-62*extend*(1-travel),0,0);
  Vector3 receive=sunFace-Vector3.up*.39f-forward*.46f;
  if(hand)receive=Vector3.Lerp(receive,hand.position+Vector3.up*.16f,.35f);
  Vector3 point=Vector3.Lerp(LetterStart(),receive,travel)+Vector3.up*(.45f*Mathf.Sin(travel*Mathf.PI));
  letter.transform.position=point;
  Vector3 normal=(right*.82f+Vector3.up*.55f).normalized;
  letter.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.up,normal),normal)*Quaternion.Euler(0,0,Mathf.Lerp(-14,0,travel));
  letter.transform.localScale=Vector3.one*Mathf.Lerp(1.45f,1f,travel);
  Vector3 focus=point+Vector3.up*.16f;
  Vector3 eye=focus+right*Mathf.Lerp(3.25f,1.65f,settle)+Vector3.up*.68f+forward*Mathf.Lerp(.9f,-.6f,travel);
  float blend=Mathf.SmoothStep(0,1,t/.78f);
  Vector3 position=Vector3.Lerp(fromPosition,SafePosition(focus,eye),blend);
  camera.transform.SetPositionAndRotation(position,Quaternion.Slerp(fromRotation,Quaternion.LookRotation(focus-position),blend));
  camera.fieldOfView=Mathf.Lerp(fromFov,38f,blend);
  if(t>=4.25f){ClearLetter();ReturnToGameplay();}
 }
 void ClearLetter(){
  if(delivering&&boss&&boss.rightArm)boss.rightArm.localRotation=armRest;
  delivering=false;
  if(letter)Destroy(letter);
  letter=null;hand=null;
 }

 public void ReturnToGameplay(){if(!IsRunning||returning)return;returning=true;fromPosition=camera.transform.position;fromRotation=camera.transform.rotation;fromFov=camera.fieldOfView;toPosition=savedPosition;toRotation=savedRotation;toFov=savedFov;shotAt=Time.unscaledTime;seconds=.7f;}
 void LateUpdate(){
  if(!IsRunning||camera==null)return;
  if(delivering){FrameDelivery(Time.unscaledTime-deliveryAt);return;}
  float u=Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-shotAt)/Mathf.Max(.05f,seconds)));
  camera.transform.SetPositionAndRotation(Vector3.Lerp(fromPosition,toPosition,u),Quaternion.Slerp(fromRotation,toRotation,u));camera.fieldOfView=Mathf.Lerp(fromFov,toFov,u);
  if(!returning){float calm=response?.78f+.18f*Mathf.Sin((Time.unscaledTime-shotAt)*4.2f):.25f;boss.ApplyConversationPose(calm,angry);}
  else if(u>=1){RestoreCamera();IsRunning=false;}
 }
 void RestoreCamera(){if(camera!=null){camera.transform.SetPositionAndRotation(savedPosition,savedRotation);camera.fieldOfView=savedFov;}if(boss!=null&&boss.player!=null)boss.player.rotation=savedPlayerRotation;}
 public void Abort(){ClearLetter();if(IsRunning)RestoreCamera();IsRunning=returning=false;}
 void OnDisable(){Abort();}
 void OnGUI(){if(!IsRunning)return;float h=Screen.height*.065f;GuardianPresentation.Fill(new Rect(0,0,Screen.width,h),Color.black);GuardianPresentation.Fill(new Rect(0,Screen.height-h,Screen.width,h),Color.black);}
}