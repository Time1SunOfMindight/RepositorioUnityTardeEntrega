using UnityEngine;
[DefaultExecutionOrder(100)]
public sealed class Terra2CameraCollision : MonoBehaviour
{
    public Transform target;
    void LateUpdate(){var integrated=GetComponent<SimpleFollowCamera>();if(integrated&&integrated.enabled&&integrated.preventWallClipping)return;if(target==null)return;var origin=target.position+Vector3.up*1.5f;var offset=transform.position-origin;float distance=offset.magnitude;if(distance<.01f)return; if(Physics.SphereCast(origin,.18f,offset.normalized,out var hit,distance,1,QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(target)){transform.position=origin+offset.normalized*Mathf.Max(.3f,hit.distance-.08f);}}
}

