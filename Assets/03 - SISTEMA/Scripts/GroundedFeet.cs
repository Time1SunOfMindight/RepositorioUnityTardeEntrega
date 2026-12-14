using UnityEngine;

[RequireComponent(typeof(Animator))]
public sealed class GroundedFeet : MonoBehaviour
{
 public LayerMask groundLayers=~0;
 public float soleClearance=.025f;
 public float leftSoleOffset=.1f,rightSoleOffset=.1f;
 public Vector3[] leftSoleSamples,rightSoleSamples;
 public bool calibrationOnly;
 Animator body;
 public Vector3 AnimatedLeftGoal {get;private set;}
 public Vector3 AnimatedRightGoal {get;private set;}
 public Quaternion AnimatedLeftRotation {get;private set;}
 public Quaternion AnimatedRightRotation {get;private set;}
 public float LowestSoleClearance {get;private set;}
 void Awake(){body=GetComponent<Animator>();}
 void OnAnimatorIK(int layer)
 {
  if(!body)body=GetComponent<Animator>();if(!body.isHuman)return;
  // Native humanoid IK goals are not the imported skeleton's bone axes.
  AnimatedLeftGoal=body.GetIKPosition(AvatarIKGoal.LeftFoot);AnimatedRightGoal=body.GetIKPosition(AvatarIKGoal.RightFoot);
  AnimatedLeftRotation=body.GetIKRotation(AvatarIKGoal.LeftFoot);AnimatedRightRotation=body.GetIKRotation(AvatarIKGoal.RightFoot);
  body.SetIKRotationWeight(AvatarIKGoal.LeftFoot,0);body.SetIKRotationWeight(AvatarIKGoal.RightFoot,0);
  if(calibrationOnly||!body.GetBool("Grounded")||body.GetBool("Jump")||body.GetBool("FreeFall")){
   body.SetIKPositionWeight(AvatarIKGoal.LeftFoot,0);body.SetIKPositionWeight(AvatarIKGoal.RightFoot,0);return;
  }
  LowestSoleClearance=float.PositiveInfinity;
  Plant(AvatarIKGoal.LeftFoot,AnimatedLeftGoal,AnimatedLeftRotation,SoleHeight(AnimatedLeftRotation,leftSoleSamples,leftSoleOffset));
  Plant(AvatarIKGoal.RightFoot,AnimatedRightGoal,AnimatedRightRotation,SoleHeight(AnimatedRightRotation,rightSoleSamples,rightSoleOffset));
 }
 static float SoleHeight(Quaternion rotation,Vector3[] points,float fallback){if(points==null||points.Length==0)return fallback;float min=float.PositiveInfinity;foreach(var p in points)min=Mathf.Min(min,(rotation*p).y);return Mathf.Max(0,-min);}
 void Plant(AvatarIKGoal goal,Vector3 animated,Quaternion rotation,float soleOffset)
 {
  var hits=Physics.RaycastAll(animated+Vector3.up*.45f,Vector3.down,1.15f,groundLayers,QueryTriggerInteraction.Ignore);
  bool found=false;RaycastHit support=default;float best=float.PositiveInfinity;
  foreach(var hit in hits){if(hit.collider.transform.IsChildOf(transform)||hit.normal.y<.65f||hit.point.y>transform.position.y+.45f)continue;if(hit.distance<best){best=hit.distance;support=hit;found=true;}}
  if(!found){body.SetIKPositionWeight(goal,0);return;}
  float clearance=animated.y-soleOffset-support.point.y;LowestSoleClearance=Mathf.Min(LowestSoleClearance,clearance);
  float weight=Mathf.Clamp01(1-(Mathf.Max(0,clearance)-.04f)/.08f);
  var target=animated;target.y=support.point.y+soleOffset+soleClearance;
  body.SetIKPositionWeight(goal,weight);body.SetIKPosition(goal,target);
  body.SetIKRotationWeight(goal,weight);body.SetIKRotation(goal,rotation);
  // Native IK rotation preserves the authored orientation; imported bone axes do not.
 }
}
