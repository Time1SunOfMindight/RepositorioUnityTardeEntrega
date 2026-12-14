using UnityEngine;
public sealed class Terra2MoleculeVisual : MonoBehaviour
{
    Vector3 rest;
    void Start(){rest=transform.localPosition;}
    void Update(){transform.Rotate(0,24*Time.deltaTime,0,Space.Self);transform.localPosition=rest+Vector3.up*Mathf.Sin(Time.time*1.7f+rest.x)*.12f;}
}
