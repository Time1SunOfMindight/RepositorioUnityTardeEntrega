using UnityEngine;
public sealed class Terra2Safety : MonoBehaviour
{
    public Vector3 spawn;
    public float fallLimit=-15;
    void Update(){if(transform.position.y>=fallLimit)return;var controller=GetComponent<CharacterController>();controller.enabled=false;transform.position=spawn;controller.enabled=true;}
}
