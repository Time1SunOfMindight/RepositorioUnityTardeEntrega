using UnityEngine;

public sealed class SolarMedallionWarmth : MonoBehaviour
{
    public Light warmth;
    public float intensity=14;
    public float variation=.045f;
    void Update(){if(warmth)warmth.intensity=intensity*(1+variation*Mathf.Sin(Time.time*.85f)+variation*.3f*Mathf.Sin(Time.time*2.1f));}
    void OnDisable(){if(warmth)warmth.intensity=intensity;}
}
