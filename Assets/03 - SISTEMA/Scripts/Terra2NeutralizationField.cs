using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using StarterAssets;

public sealed class Terra2NeutralizationField : MonoBehaviour
{
    public Terra2InfectedZone zone;
    public Transform fieldCenter;
    public Renderer ring;
    public float radius=2.7f,cooldown=4,chargeDuration=.7f;
    public bool automaticPulses=true;
    public float pulseInterval=6;
    public bool ShockActive {get{return Time.time<shockUntil;}}
    public int ShockCount {get;private set;}
    public bool LastShockHitPlayer {get;private set;}
    public bool IsCharging {get;private set;}
    public int EliminatedCount {get;private set;}
    public float CooldownRemaining {get{return Mathf.Max(0,readyAt-Time.time);}}
    float readyAt,shockUntil,nextAutomatic;
    bool armed;
    ThirdPersonController player;
    Text prompt;
    GameObject canvas;
    MaterialPropertyBlock properties;
    void Start()
    {
        player=FindAnyObjectByType<ThirdPersonController>();properties=new MaterialPropertyBlock();
        canvas=new GameObject("Campo de neutralização / instruções",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;canvas.GetComponent<Canvas>().sortingOrder=55;var scale=canvas.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1600,900);scale.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var g=new GameObject("Interagir",typeof(RectTransform),typeof(Text));g.transform.SetParent(canvas.transform,false);var r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,0);r.pivot=new Vector2(.5f,0);r.anchoredPosition=new Vector2(0,28);r.sizeDelta=new Vector2(1300,75);prompt=g.GetComponent<Text>();prompt.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");prompt.fontSize=24;prompt.alignment=TextAnchor.MiddleCenter;prompt.color=Color.white;prompt.raycastTarget=false;var shadow=g.AddComponent<Shadow>();shadow.effectDistance=new Vector2(2,-2);shadow.effectColor=Color.black;
    }
    void Update()
    {
        if(player==null)return;bool near=Vector3.Distance(player.transform.position,transform.position)<3.2f;bool inArena=Vector3.Distance(player.transform.position,fieldCenter.position)<14;
        prompt.text=!inArena||Time.timeScale==0||!zone.Unlocked||zone.Cleared?"":IsCharging?"AMARELO: prepare a esquiva!\nSaia do círculo ou use Q no momento do choque azul.":ShockActive?"CHOQUE! O círculo causa dano e neutraliza inimigos.":near?"E · Antecipar descarga | Q · Esquiva\nAtraia os inimigos ao círculo; evite ficar na área azul.":"Atraia os inimigos ao círculo eletrificado.\nAmarelo avisa; azul dá choque. Use Q para esquivar!";
        prompt.color=IsCharging?new Color(1,.8f,.25f):Color.white;
        if(near&&Time.timeScale>0&&Keyboard.current!=null&&Keyboard.current.eKey.wasPressedThisFrame)TryActivate();
        if(automaticPulses&&inArena&&zone.Unlocked&&!zone.Cleared&&Time.timeScale>0){if(!armed){armed=true;nextAutomatic=Time.time+3;}if(Time.time>=nextAutomatic&&!IsCharging){if(!TryActivate())nextAutomatic=Time.time+.25f;}}
        else if(!inArena&&!IsCharging)armed=false;
        if(ring!=null){var color=ShockActive?new Color(.55f,3,3):IsCharging?new Color(2,1.3f,.05f)*(1+.2f*Mathf.Sin(Time.time*22)):new Color(.1f,.45f,.6f);properties.SetColor("_EmissionColor",color);properties.SetColor("_BaseColor",color);ring.SetPropertyBlock(properties);}
    }
    public bool TryActivate(){if(IsCharging||Time.timeScale==0||!zone.Unlocked||zone.Cleared||Time.time<readyAt)return false;armed=true;nextAutomatic=Time.time+pulseInterval;StartCoroutine(Pulse());return true;}
    IEnumerator Pulse()
    {
        IsCharging=true;readyAt=Time.time+cooldown;float elapsed=0;while(elapsed<chargeDuration){elapsed+=Time.deltaTime;yield return null;}
        ShockCount++;shockUntil=Time.time+.55f;LastShockHitPlayer=false;
        if(player!=null){var delta=player.transform.position-fieldCenter.position;float y=delta.y;delta.y=0;if(delta.magnitude<=radius&&Mathf.Abs(y)<3){var survival=player.GetComponent<Terra2Combat>();if(survival!=null){int health=survival.health;survival.TakeNonLethalHit();LastShockHitPlayer=survival.health!=health;}}}
        foreach(var enemy in zone.enemies)
        {
            if(enemy==null||enemy.health<=0)continue;var delta=enemy.transform.position-fieldCenter.position;float y=delta.y;delta.y=0;
            if(delta.magnitude<=radius&&Mathf.Abs(y)<3){enemy.Purify();if(enemy.health<=0)EliminatedCount++;}
        }
        IsCharging=false;
    }
    void OnDisable(){StopAllCoroutines();IsCharging=false;}
    void OnDestroy(){if(canvas!=null)Destroy(canvas);}
}
