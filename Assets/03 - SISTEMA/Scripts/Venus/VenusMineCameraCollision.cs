using UnityEngine;
[DefaultExecutionOrder(13000)]public sealed class VenusMineCameraCollision : MonoBehaviour {
 public SimpleFollowCamera follow;
 void LateUpdate(){if(follow&&follow.enabled&&follow.preventWallClipping)return;if(!follow||!follow.enabled||!follow.target||follow.currentMode!=SimpleFollowCamera.CameraMode.ThirdPerson)return;Vector3 origin=follow.target.position+Vector3.up*1.5f;Vector3 delta=transform.position-origin;float distance=delta.magnitude;if(distance<.05f)return;float safe=distance;foreach(var hit in Physics.SphereCastAll(origin,.18f,delta/distance,distance,~0,QueryTriggerInteraction.Ignore)){if(hit.transform.IsChildOf(follow.target))continue;safe=Mathf.Min(safe,Mathf.Max(.35f,hit.distance-.15f));}if(safe<distance){transform.position=origin+delta.normalized*safe;transform.LookAt(origin);}}
}

