using System;
using UnityEngine;

[ExecuteAlways]
public sealed class LobbyFireflies : MonoBehaviour
{
    public ParticleSystem swarm;
    public Light[] glowLights;
    public int count=180;
    public int seed=19734;
    Vector3[] anchors;
    float[] phase,speed;
    ParticleSystem.Particle[] particles;
    void OnEnable(){Initialize();Advance(0);}
    void Initialize(){
        if(!swarm)return;
        var rng=new System.Random(seed);anchors=new Vector3[count];phase=new float[count];speed=new float[count];particles=new ParticleSystem.Particle[count];
        for(int i=0;i<count;i++){
            float angle=(float)rng.NextDouble()*Mathf.PI*2;
            float radius=Mathf.Sqrt((float)rng.NextDouble());
            if(i<6){angle=i*Mathf.PI/3+.25f;radius=.28f+(float)rng.NextDouble()*.20f;}
            anchors[i]=transform.position+new Vector3(Mathf.Sin(angle)*radius*50,.55f+(float)rng.NextDouble()*1.8f,Mathf.Cos(angle)*radius*60);
            if(i<6)anchors[i].y=.7f+(float)rng.NextDouble()*.5f;
            phase[i]=(float)rng.NextDouble()*Mathf.PI*2;speed[i]=.6f+(float)rng.NextDouble()*.85f;
            particles[i].startSize=.11f+(float)rng.NextDouble()*.10f;particles[i].startLifetime=10000;particles[i].remainingLifetime=10000;
            particles[i].randomSeed=(uint)(seed+i+1);
        }
    }
    public void Advance(float time){
        if(!swarm)return;if(anchors==null||anchors.Length!=count)Initialize();
        for(int i=0;i<count;i++){
            float t=time*speed[i],p=phase[i];
            particles[i].position=anchors[i]+new Vector3(Mathf.Sin(t*.32f+p)*1.15f,Mathf.Sin(t*.57f+p)*.30f,Mathf.Cos(t*.27f+p*1.7f)*.90f);
            float blink=.08f+.92f*Mathf.Pow(.5f+.5f*Mathf.Sin(t+p),2);
            particles[i].startColor=new Color(1,.92f,.22f,blink*.88f);particles[i].remainingLifetime=10000;
            if(glowLights!=null&&i<glowLights.Length&&glowLights[i]){glowLights[i].transform.position=particles[i].position;glowLights[i].intensity=blink*.75f;}
        }
        swarm.SetParticles(particles,particles.Length);
    }
    void LateUpdate(){Advance(Application.isPlaying?Time.time:Time.realtimeSinceStartup);}
    void OnDisable(){if(swarm)swarm.Clear();if(glowLights!=null)foreach(var light in glowLights)if(light)light.intensity=0;}
}
