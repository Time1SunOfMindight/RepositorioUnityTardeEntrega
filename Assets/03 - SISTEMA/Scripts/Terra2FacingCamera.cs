using UnityEngine;
public sealed class Terra2FacingCamera : MonoBehaviour
{
    void LateUpdate() { if(Camera.main!=null) transform.rotation=Camera.main.transform.rotation; }
}
