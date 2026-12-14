using UnityEngine;

/// <summary>Audio, visual and HUD feedback for the guardian's existing attack events.</summary>
public sealed class ArenaGuardianCombatFX:MonoBehaviour
{
    public ArenaBossEmergence boss;
    GuardianImpactVisuals impactVisuals;
    Renderer[] core;
    Color[] originalCoreColors;
    public bool DodgeGlowActive {get;private set;}
    MaterialPropertyBlock glow;
    AudioSource sound;
    AudioClip prepareSound,sweepSound,slamSound,chargeSound,perfectSound;

    float flashUntil,coreFlashUntil;
    bool perfectFlash,playerHit;
    readonly Color amber=new Color(1,.47f,.12f),cyan=new Color(.3f,1,1);
    void Awake()
    {
        glow=new MaterialPropertyBlock();
        var all=GetComponentsInChildren<Renderer>(true);var selected=new System.Collections.Generic.List<Renderer>();
        foreach(var renderer in all)if(renderer.name.Contains("Nucleo")||renderer.name.Contains("Olho"))selected.Add(renderer);core=selected.ToArray();CacheCoreColors();
        impactVisuals=gameObject.AddComponent<GuardianImpactVisuals>();
        sound=gameObject.AddComponent<AudioSource>();MarteAudio.Route(sound,false);sound.playOnAwake=false;sound.spatialBlend=.8f;sound.volume=.32f;sound.minDistance=4;sound.maxDistance=45;sound.dopplerLevel=0;
        prepareSound=Tone("Pedra em tensao",100,.22f);sweepSound=Tone("Varredura de rocha",190,.23f);slamSound=Tone("Impacto pesado",54,.42f);chargeSound=Tone("Investida de pedra",80,.32f);perfectSound=Tone("Esquiva precisa",640,.24f);
    }
    void CacheCoreColors(){originalCoreColors=new Color[core.Length];for(int i=0;i<core.Length;i++){var m=core[i].sharedMaterial;originalCoreColors[i]=m!=null&&m.HasProperty("_BaseColor")?m.GetColor("_BaseColor"):amber;}}
    AudioClip Tone(string name,float frequency,float seconds)
    {
        int count=Mathf.CeilToInt(seconds*22050);var data=new float[count];
        for(int i=0;i<count;i++){float t=i/22050f,fade=Mathf.Exp(-t/seconds*6);float noise=(Mathf.PerlinNoise(i*.23f,frequency)-.5f)*.2f;data[i]=(Mathf.Sin(2*Mathf.PI*frequency*t)*.6f+Mathf.Sin(2*Mathf.PI*frequency*1.48f*t)*.12f+noise)*fade;}
        var clip=AudioClip.Create(name,count,1,22050,false);clip.hideFlags=HideFlags.HideAndDontSave;clip.SetData(data,0);return clip;
    }
    public void Prepare(ArenaBossEmergence.AttackKind kind)
    {
        if(sound==null)return;sound.pitch=kind==ArenaBossEmergence.AttackKind.Slam?.75f:kind==ArenaBossEmergence.AttackKind.Charge?.9f:1.15f;sound.PlayOneShot(prepareSound,.55f);
    }
    public void Impact(ArenaBossEmergence.AttackKind kind,Vector3 point,bool perfect,bool hit)
    {
        if(hit) PlayerStatusSignals.ReportHit();
        coreFlashUntil=Time.time+.35f;perfectFlash=perfect;playerHit=hit;
        if(perfect||hit)flashUntil=Time.unscaledTime+.28f;
        impactVisuals.Play(boss,kind,point,perfect,hit);
        sound.pitch=1;sound.PlayOneShot(kind==ArenaBossEmergence.AttackKind.Slam?slamSound:kind==ArenaBossEmergence.AttackKind.Charge?chargeSound:sweepSound);
        if(perfect)sound.PlayOneShot(perfectSound,.55f);
    }
    void Update()
    {
        if(boss==null)return;
        if(glow==null)glow=new MaterialPropertyBlock();
        if(core==null){core=System.Array.FindAll(GetComponentsInChildren<Renderer>(true),r=>r.name.Contains("Nucleo")||r.name.Contains("Olho"));CacheCoreColors();}
        Color emission=boss.IsPacified?new Color(.2f,.7f,.48f):boss.IsAngry?new Color(1,.13f,.02f):amber;
        float brightness=1.3f+.14f*Mathf.Sin(Time.time*2);
        if(boss.State==ArenaBossEmergence.CombatState.Windup||boss.State==ArenaBossEmergence.CombatState.Striking){ emission=amber; brightness=1.6f+boss.AttackProgress*2.6f; }
        if(Time.time<coreFlashUntil)brightness=2;
        DodgeGlowActive=boss.PerfectDodgeCueVisible;
        if(DodgeGlowActive){emission=new Color(.24f,.7f,1f);brightness=3.6f;}
                if(originalCoreColors==null||originalCoreColors.Length!=core.Length)CacheCoreColors();
        for(int i=0;i<core.Length;i++)if(core[i]!=null){
            glow.Clear();glow.SetColor("_EmissionColor",emission*brightness);
            glow.SetColor("_BaseColor",DodgeGlowActive?new Color(.24f,.62f,.95f):boss.State==ArenaBossEmergence.CombatState.Windup||boss.State==ArenaBossEmergence.CombatState.Striking?amber:originalCoreColors[i]);
            core[i].SetPropertyBlock(glow);
        }
    }
    internal static void DrawAttackCue(Rect rect, bool dodgeNow)
    {
        Color signal = dodgeNow ? new Color32(112, 217, 255, 255) : new Color32(255, 154, 62, 255);
        Color saved = GUI.color;
        GUI.color = new Color32(36, 27, 23, 255);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = signal;
        GUI.DrawTexture(new Rect(rect.x, rect.y, 5f, rect.height), Texture2D.whiteTexture);
        GUI.color = saved;
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            font = GuardianUIFonts.BodyStrong,
            fontSize = Mathf.RoundToInt(rect.height * .48f)
        };
        style.normal.textColor = signal;
        GUI.Label(rect, dodgeNow ? "ESQUIVE AGORA" : "GOLPE A CAMINHO", style);
    }

    void ShowAttackCue()
    {
        if (boss == null || !boss.DodgeCueVisible || Event.current.type != EventType.Repaint) return;
        var camera = boss.cinematic != null ? boss.cinematic.viewCamera : Camera.main;
        if (camera == null) return;
        Vector3 point = camera.WorldToScreenPoint(boss.transform.position + Vector3.up * 6f);
        if (point.z <= 0 || point.x < 0 || point.x > Screen.width || point.y < 0) return;
        float scale = Mathf.Clamp(Screen.height / 720f, .8f, 1.5f);
        float width = 160f * scale, height = 32f * scale;
        var rect = new Rect(Mathf.Clamp(point.x - width * .5f, 8f, Screen.width - width - 8f),
            Mathf.Max(10f, Screen.height - point.y - height), width, height);
        DrawAttackCue(rect, boss.PerfectDodgeCueVisible);
    }

    void OnGUI()
    {
        ShowAttackCue();
        if(perfectFlash||boss==null||boss.BriefingOpen||boss.cinematic!=null&&boss.cinematic.IsPlaying||Time.unscaledTime>=flashUntil)return;
        Color old=GUI.color;Color color=perfectFlash?cyan:playerHit?new Color(1,.12f,.06f):Color.clear;color.a=Mathf.Clamp01((flashUntil-Time.unscaledTime)/.28f)*.16f;GUI.color=color;float border=Mathf.Clamp(Screen.height*.006f,3,7);
        GUI.DrawTexture(new Rect(0,0,Screen.width,border),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(0,Screen.height-border,Screen.width,border),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(0,0,border,Screen.height),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(Screen.width-border,0,border,Screen.height),Texture2D.whiteTexture);GUI.color=old;
    }
    void OnDisable(){if(impactVisuals!=null)impactVisuals.ClearEffects();flashUntil=0;}
    void OnDestroy(){foreach(var clip in new[]{prepareSound,sweepSound,slamSound,chargeSound,perfectSound})if(clip!=null)Destroy(clip);}
}
