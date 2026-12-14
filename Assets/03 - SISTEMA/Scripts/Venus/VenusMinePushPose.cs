using UnityEngine;
[DefaultExecutionOrder(12500)]
public sealed class VenusMinePushPose : MonoBehaviour {
 public VenusMineDrag drag;
 Animator animator;StarterAssets.ThirdPersonController controller;float weight;float walk,sprint;bool slowed;
 void LateUpdate(){
  bool pushing=drag&&drag.IsDragging;
  if(!controller)controller=Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();
  if(!controller)return;if(!animator)animator=controller.GetComponentInChildren<Animator>();
  if(pushing&&!slowed){walk=controller.MoveSpeed;sprint=controller.SprintSpeed;controller.MoveSpeed=2.65f;controller.SprintSpeed=2.65f;slowed=true;}
  if(!pushing&&slowed)Restore();
  weight=Mathf.MoveTowards(weight,pushing?1:0,Time.deltaTime*7);
  if(weight<=0||!animator||!animator.isHuman||!drag.solid)return;
  Vector3 forward=drag.solid.bounds.center-controller.transform.position;forward.y=0;if(forward.sqrMagnitude<.01f)return;forward.Normalize();
  controller.transform.rotation=Quaternion.Slerp(controller.transform.rotation,Quaternion.LookRotation(forward),weight);
  Vector3 right=Vector3.Cross(Vector3.up,forward); var chest=animator.GetBoneTransform(HumanBodyBones.Spine);if(chest)chest.rotation=Quaternion.AngleAxis(9f*weight,right)*chest.rotation;
  Vector3 contact=drag.solid.bounds.ClosestPoint(controller.transform.position+Vector3.up*1.05f);
  contact+=forward*.08f;contact.y=Mathf.Min(drag.solid.bounds.max.y-.08f,controller.transform.position.y+1.12f);
  Arm(HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,contact-right*.24f,forward,-right);
  Arm(HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,contact+right*.24f,forward,right);
 }
 void Arm(HumanBodyBones u,HumanBodyBones l,HumanBodyBones h,Vector3 target,Vector3 forward,Vector3 side){
  var upper=animator.GetBoneTransform(u);var lower=animator.GetBoneTransform(l);var hand=animator.GetBoneTransform(h);if(!upper||!lower||!hand)return;
  target=Vector3.Lerp(hand.position,target,weight);var shoulder=upper.position;float a=Vector3.Distance(shoulder,lower.position),b=Vector3.Distance(lower.position,hand.position);var delta=target-shoulder;float len=Mathf.Clamp(delta.magnitude,.02f,a+b-.005f);var dir=delta.normalized;var pole=Vector3.ProjectOnPlane(side+Vector3.down*.6f,dir).normalized;float along=(a*a-b*b+len*len)/(2*len);float height=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));var elbow=shoulder+dir*along+pole*height;
  upper.rotation=Quaternion.FromToRotation(lower.position-upper.position,elbow-upper.position)*upper.rotation;
  lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,shoulder+dir*len-lower.position)*lower.rotation;
  hand.rotation=Quaternion.Slerp(hand.rotation,Quaternion.LookRotation(forward,Vector3.up),weight*.7f);
 }
 void Restore(){if(controller&&slowed){controller.MoveSpeed=walk;controller.SprintSpeed=sprint;}slowed=false;}
 void OnDisable(){Restore();}
}



