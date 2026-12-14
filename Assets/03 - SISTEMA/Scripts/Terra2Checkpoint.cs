using UnityEngine;
public sealed class Terra2Checkpoint:MonoBehaviour
{
 public Vector3 safePosition;
 void OnTriggerEnter(Collider other){var safety=other.GetComponent<Terra2Safety>();if(safety!=null)safety.spawn=safePosition;}
}
