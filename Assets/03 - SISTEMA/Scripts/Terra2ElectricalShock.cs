using UnityEngine;

public sealed class Terra2ElectricalShock : MonoBehaviour
{
    public Terra2NeutralizationField field;
    LineRenderer[] bolts;
    Material material;
    Light flash;
    AudioSource audio;
    AudioClip sound;
    int lastShock;
    void Start()
    {
        material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.SetColor("_BaseColor",new Color(.7f,.95f,1));
        bolts=new LineRenderer[10];for(int i=0;i<bolts.Length;i++){var g=new GameObject("Raio elétrico "+i);g.transform.SetParent(transform,false);var line=g.AddComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=9;line.startWidth=.07f;line.endWidth=.03f;line.sharedMaterial=material;line.enabled=false;bolts[i]=line;}
        var glow=new GameObject("Clarão elétrico",typeof(Light));glow.transform.SetParent(transform,false);glow.transform.localPosition=Vector3.up*1.2f;flash=glow.GetComponent<Light>();flash.type=LightType.Point;flash.color=new Color(.35f,.85f,1);flash.range=10;flash.intensity=0;
        audio=gameObject.AddComponent<AudioSource>();GamePreferences.RouteEffects(audio);audio.spatialBlend=1;audio.minDistance=2;audio.maxDistance=30;audio.volume=.4f;audio.playOnAwake=false;
        var samples=new float[13230];var random=new System.Random(123);for(int i=0;i<samples.Length;i++){float t=i/44100f;samples[i]=((float)(random.NextDouble()*2-1)*.5f+Mathf.Sin(2*Mathf.PI*(2400*t-2500*t*t))*.3f)*Mathf.Exp(-t*13);}
        sound=AudioClip.Create("Descarga elétrica",samples.Length,1,44100,false);sound.SetData(samples,0);
    }
    void Update()
    {
        if(field==null)return;if(field.ShockCount!=lastShock){lastShock=field.ShockCount;audio.PlayOneShot(sound);}
        bool active=field.ShockActive;flash.intensity=active?7:field.IsCharging?1.5f:0;
        for(int i=0;i<bolts.Length;i++)
        {
            var line=bolts[i];line.enabled=active;if(!active)continue;float angle=i*Mathf.PI*2/bolts.Length+Time.time*.4f;
            var a=new Vector3(Mathf.Cos(angle)*field.radius,.12f,Mathf.Sin(angle)*field.radius);var b=-a;b.y=.12f;
            for(int j=0;j<9;j++){float t=j/8f;var p=Vector3.Lerp(a,b,t);if(j>0&&j<8)p+=new Vector3(Mathf.Sin(Time.time*65+i*3+j)*.2f,Mathf.Abs(Mathf.Sin(Time.time*54+j+i))*.65f,Mathf.Cos(Time.time*73+j)*.2f);line.SetPosition(j,p);}
        }
    }
    void OnDestroy(){if(material!=null)Destroy(material);if(sound!=null)Destroy(sound);}
}
