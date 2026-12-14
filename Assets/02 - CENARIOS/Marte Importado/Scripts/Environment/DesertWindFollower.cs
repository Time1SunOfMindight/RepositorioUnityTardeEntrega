using UnityEngine;

[DisallowMultipleComponent]
public sealed class DesertWindFollower : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0, 4, 0);

    void LateUpdate()
    {
        if (target != null) transform.position = target.position + offset;
    }
}
