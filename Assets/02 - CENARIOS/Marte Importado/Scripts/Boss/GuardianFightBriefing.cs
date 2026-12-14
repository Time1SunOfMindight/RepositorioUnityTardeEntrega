using UnityEngine;
using UnityEngine.InputSystem;
using StarterAssets;

/// <summary>Three illustrated encounter instructions, after the cinematic restores its camera.</summary>
[DisallowMultipleComponent]
public sealed class GuardianFightBriefing:MonoBehaviour
{
    public bool IsOpen {get;private set;}
    public bool HasShown {get;private set;}
    public bool CanComplete => IsOpen&&!turning&&Time.unscaledTime-openedAt>=.8f;
    ArenaBossEmergence boss;
    ArenaEntranceCinematic cinematic;
    SolPortableController movement;
    SolPortableDodge dodge;
    SolPortablePush push;
    SolPortableCamera follow;
    SolPortableInputs input;
    bool movementEnabled,dodgeEnabled,pushEnabled,followEnabled,lookEnabled,inputLocked,cursorVisible;
    CursorLockMode cursorLock;
    float savedScale,openedAt;
    int page,fromPage,targetPage;float pageOpenedAt,turnAt;Font readingFont,titleFont,strongFont;
    Texture2D papyrus;bool turning;const float TurnDuration=.68f;
    AudioSource paperAudio;AudioClip rustle;
    public bool IsTurning=>turning;
    public void Initialize(ArenaBossEmergence guardian)
    {
        if(cinematic!=null)cinematic.Completed-=AfterCinematic;
        boss=guardian;cinematic=boss.cinematic;
        if(cinematic!=null)cinematic.Completed+=AfterCinematic;
    }
    void AfterCinematic(){if(!HasShown)TryOpen();}
    void Update()
    {
        var keys=Keyboard.current;var pad=Gamepad.current;
        if(!IsOpen){if(keys!=null&&keys.f1Key.wasPressedThisFrame&&HasShown)TryOpen(true);return;}
        ClearInput();
        if(turning){
            if(Time.unscaledTime-turnAt>=TurnDuration){turning=false;if(targetPage<0){Restore();return;}page=targetPage;pageOpenedAt=Time.unscaledTime;}
            else return;
        }
        if(!CanComplete)return;
        if((keys!=null&&keys.leftArrowKey.wasPressedThisFrame)||(pad!=null&&pad.dpad.left.wasPressedThisFrame))SelectPage(page-1);
        if((keys!=null&&keys.rightArrowKey.wasPressedThisFrame)||(pad!=null&&pad.dpad.right.wasPressedThisFrame))SelectPage(page+1);
        if((keys!=null&&(keys.enterKey.wasPressedThisFrame||keys.spaceKey.wasPressedThisFrame))||(pad!=null&&pad.buttonSouth.wasPressedThisFrame))Advance();
        if((keys!=null&&keys.escapeKey.wasPressedThisFrame)||(pad!=null&&pad.buttonEast.wasPressedThisFrame))Complete();
    }
    public bool TryOpen(bool review=false)
    {
        var dialogue=boss!=null?boss.GetComponent<GuardianCalmingDialogue>():null;
        if(!isActiveAndEnabled||boss==null||boss.player==null||cinematic==null||!cinematic.HasPlayed||cinematic.IsPlaying||IsOpen||HasShown&&!review||dialogue!=null&&(dialogue.IsOpen||dialogue.IsPacified)||boss.SegmentDialoguePending)return false;
        movement=boss.player.GetComponent<SolPortableController>();dodge=boss.player.GetComponent<SolPortableDodge>();push=boss.player.GetComponent<SolPortablePush>();input=boss.player.GetComponent<SolPortableInputs>();follow=cinematic.followCamera;
        if(dodge!=null&&dodge.IsDodging||movement==null||!movement.enabled)return false;
        movementEnabled=movement.enabled;dodgeEnabled=dodge!=null&&dodge.enabled;pushEnabled=push!=null&&push.enabled;followEnabled=follow!=null&&follow.enabled;
        cursorLock=Cursor.lockState;cursorVisible=Cursor.visible;savedScale=Time.timeScale;
        if(input!=null){lookEnabled=input.cursorInputForLook;inputLocked=input.cursorLocked;input.cursorInputForLook=false;input.cursorLocked=false;}
        page=fromPage=targetPage=0;turning=false;pageOpenedAt=Time.unscaledTime;EnsurePapyrus();
        IsOpen=HasShown=true;openedAt=Time.unscaledTime;
        boss.HoldForBriefing();movement.ResetInteractionLocomotion();movement.enabled=false;
        if(dodge!=null)dodge.enabled=false;if(push!=null)push.enabled=false;if(follow!=null)follow.enabled=false;
        ClearInput();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;Time.timeScale=0;
        return true;
    }
    public bool Complete(){if(!CanComplete)return false;StartTurn(-1);return true;}
    void ClearInput(){if(input!=null){input.move=input.look=Vector2.zero;input.jump=input.sprint=false;}}
    void Restore()
    {
        if(!IsOpen)return;IsOpen=turning=false;Time.timeScale=savedScale;ClearInput();
        if(input!=null){input.cursorInputForLook=lookEnabled;input.cursorLocked=inputLocked;}
        if(movement!=null){movement.ResumeAfterDodge();movement.enabled=movementEnabled;}
        if(dodge!=null)dodge.enabled=dodgeEnabled;if(push!=null)push.enabled=pushEnabled;if(follow!=null)follow.enabled=followEnabled;
        Cursor.lockState=cursorLock;Cursor.visible=cursorVisible;if(boss!=null)boss.ContinueAfterBriefing();
    }
    void OnDisable(){Restore();}
    void OnDestroy(){if(cinematic!=null)cinematic.Completed-=AfterCinematic;if(papyrus!=null)Destroy(papyrus);if(rustle!=null)Destroy(rustle);}
    public int CurrentPage=>page;
    public void SelectPage(int next){if(!IsOpen||turning)return;next=Mathf.Clamp(next,0,2);if(next!=page)StartTurn(next);}
    void StartTurn(int next){fromPage=page;targetPage=next;turnAt=Time.unscaledTime;turning=true;if(paperAudio!=null&&rustle!=null)paperAudio.PlayOneShot(rustle,.16f);}
    public void Advance(){if(!CanComplete||Time.unscaledTime-pageOpenedAt<.2f)return;if(page<2)SelectPage(page+1);else Complete();}
    static readonly Color Ink=new Color32(60,40,22,255),Muted=new Color32(113,80,45,255),Rust=new Color32(139,62,32,255),Teal=new Color32(33,91,128,255);
    GUIStyle Text(int size,Color color,bool bold=false,TextAnchor anchor=TextAnchor.UpperLeft,bool heading=false){
        if(readingFont==null)readingFont=GuardianUIFonts.Body;
        if(strongFont==null)strongFont=GuardianUIFonts.BodyStrong;
        if(titleFont==null)titleFont=GuardianUIFonts.Title;
        var style=new GUIStyle(GUI.skin.label){font=heading?titleFont:bold?strongFont:readingFont,fontSize=size,fontStyle=FontStyle.Normal,wordWrap=true,alignment=anchor,padding=new RectOffset(0,0,0,0)};
        style.normal.textColor=style.hover.textColor=style.active.textColor=style.focused.textColor=color;return style;
    }
    void Paint(Rect r,Color c){GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;}
    void Line(Vector2 a,Vector2 b,Color c,float width=2){var saved=GUI.matrix;var d=b-a;GUI.matrix=saved*Matrix4x4.TRS(new Vector3(a.x,a.y,0),Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),Vector3.one);Paint(new Rect(0,-width*.5f,d.magnitude,width),c);GUI.matrix=saved;}
    void EnsurePapyrus(){
        if(papyrus!=null)return;
        const int w=1024,h=640;papyrus=new Texture2D(w,h,TextureFormat.RGBA32,false){name="Papiro tecido da arena",hideFlags=HideFlags.DontSave,wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            float roughX=5+Mathf.PerlinNoise(y*.09f,4)*6,roughY=5+Mathf.PerlinNoise(x*.07f,9)*5;
            float edge=Mathf.Min(Mathf.Min(x,w-1-x)-roughX,Mathf.Min(y,h-1-y)-roughY);
            float wear=Mathf.Exp(-Mathf.Max(0,edge)*.055f)*.23f;
            float grain=(Mathf.PerlinNoise(x*.45f,y*.45f)-.5f)*.035f;
            float horizontal=(Mathf.PerlinNoise(5,y*.7f)-.5f)*.038f+Mathf.Sin(y*2.6f)*.009f;
            float vertical=(Mathf.PerlinNoise(x*.6f,3)-.5f)*.018f;
            float patches=(Mathf.PerlinNoise(x*.009f,y*.01f)-.5f)*.065f;
            float shade=grain+horizontal+vertical+patches-wear;
            pixels[y*w+x]=new Color(.865f+shade,.749f+shade,.529f+shade,Mathf.Clamp01(edge*.7f));
        }
        papyrus.SetPixels(pixels);papyrus.Apply();
        paperAudio=gameObject.AddComponent<AudioSource>();MarteAudio.Route(paperAudio,false);paperAudio.playOnAwake=false;paperAudio.spatialBlend=0;paperAudio.volume=.65f;
        var samples=new float[11025];for(int i=0;i<samples.Length;i++){float u=i/(float)samples.Length;float noise=(Mathf.PerlinNoise(i*.73f,7)-.5f)*2;float envelope=Mathf.Pow(Mathf.Sin(u*Mathf.PI),1.5f);samples[i]=noise*envelope*(.28f+.1f*Mathf.Sin(u*36));}
        rustle=AudioClip.Create("Virar folha de papiro",samples.Length,1,22050,false);rustle.SetData(samples,0);
    }
    void Paper(){
        EnsurePapyrus();Rect r=new Rect(88,36,1104,688);
        GUI.color=new Color(0,0,0,.55f);GUI.DrawTexture(new Rect(r.x+8,r.y+12,r.width,r.height),papyrus);GUI.color=Color.white;GUI.DrawTexture(r,papyrus);
        for(int i=0;i<17;i++){
            float light=Mathf.Sin(i/16f*Mathf.PI);Color c=Color.Lerp(new Color(.42f,.28f,.12f),new Color(.88f,.75f,.51f),light);
            Paint(new Rect(106,51+i,1068,1),c);Paint(new Rect(106,690+i,1068,1),c);
        }
        Color rule=new Color(Ink.r,Ink.g,Ink.b,.24f);
        Line(new Vector2(133,91),new Vector2(133,668),rule,1);Line(new Vector2(1147,91),new Vector2(1147,668),rule,1);
        foreach(float x in new[]{133f,1147f})foreach(float y in new[]{91f,668f}){float sign=x<600?1:-1,sy=y<400?1:-1;Line(new Vector2(x,y),new Vector2(x+sign*24,y+sy*8),rule,1);Line(new Vector2(x,y),new Vector2(x+sign*8,y+sy*24),rule,1);}
    }
    void Illustration(int index)
    {
        if (index == 2)
        {
            GUI.Label(new Rect(181, 405, 382, 105), "Escolha uma das duas falas do Sol e ouça a resposta de Marte.",
                Text(24, Ink, true, TextAnchor.MiddleCenter));
            return;
        }
        bool dodgeNow = index == 1;
        ArenaGuardianCombatFX.DrawAttackCue(new Rect(206, 410, 334, 64), dodgeNow);
        GUI.Label(new Rect(167, 508, 412, 54), dodgeNow ? "Azul: esquiva precisa." : "Laranja: prepare-se.",
            Text(21, dodgeNow ? Teal : Rust, true, TextAnchor.MiddleCenter));
    }
    bool InkButton(Rect r,string copy,bool right=false){
        bool hover=r.Contains(Event.current.mousePosition);GUI.Label(r,copy,Text(19,hover?Rust:Ink,true,right?TextAnchor.MiddleRight:TextAnchor.MiddleLeft));return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    void Sheet(int index,bool controls){
        Paper();string roman=index==0?"I":index==1?"II":"III";
        GUI.Label(new Rect(170,96,760,28),"CADERNO DA ARENA  /  MARTE",Text(13,Muted,true));
        GUI.Label(new Rect(1030,87,80,50),roman,Text(35,Rust,false,TextAnchor.MiddleRight,true));
        Line(new Vector2(170,145),new Vector2(1110,145),new Color(Ink.r,Ink.g,Ink.b,.28f),1);
        string title=index==0?"Leia o aviso de ataque":index==1?"Quando o laranja virar azul":"Escute antes de responder";
        GUI.Label(new Rect(169,184,945,82),title,Text(45,Ink,false,TextAnchor.UpperLeft,true));
        GUI.Label(new Rect(172,265,920,36),index==0?"O aviso aparece acima do Guardião.":index==1?"O aviso azul marca a hora de esquivar.":"Nem todo confronto termina pela força.",Text(20,Muted));
        Illustration(index);
        string body=index==0?"O aviso laranja aparece quando o Guardião prepara um golpe que pode alcançar você. Espere o aviso ficar azul.":index==1?"Quando o aviso mudar para azul, esquive com Q ou botão direito do mouse. Evitar um golpe de verdade reduz a barra.":"Esvazie um segmento da barra para abrir uma conversa. Escolha suas respostas com cuidado: três acertos acalmam o Guardião; um erro recarrega a barra.";
        GUI.Label(new Rect(661,339,431,178),body,Text(23,Ink));
        GUI.Label(new Rect(661,535,431,62),index==0?"Cada golpe tem seu próprio tempo.":index==1?"Esquivar longe do golpe não conta.":"Ouvir é uma forma de avançar.",Text(18,index==1?Teal:Rust,true));
        Line(new Vector2(170,613),new Vector2(1110,613),new Color(Ink.r,Ink.g,Ink.b,.28f),1);
        bool old=GUI.enabled;GUI.enabled=old&&controls&&CanComplete;
        if(index>0&&InkButton(new Rect(170,628,170,42),"← Folha anterior"))SelectPage(index-1);
        if(InkButton(new Rect(831,628,279,42),index==2?"Guardar e entrar →":"Virar a folha →",true))Advance();
        GUI.enabled=old;
        GUI.Label(new Rect(520,633,240,32),"Folha "+roman+" de III",Text(15,Muted,false,TextAnchor.MiddleCenter));
        GUI.Label(new Rect(170,675,920,21),"← →  Folhear    ·    Enter  Avançar    ·    Esc  Guardar    ·    F1  Reler na arena",Text(12,Muted));
    }
    void OnGUI(){
        if(!IsOpen)return;
        var saved=GUI.matrix;var color=GUI.color;bool enabled=GUI.enabled;int depth=GUI.depth;GUI.depth=-1000;
        GUI.matrix=Matrix4x4.identity;Paint(new Rect(0,0,Screen.width,Screen.height),new Color(.035f,.025f,.015f,.91f));
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/760f);
        var basis=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)*.5f,(Screen.height-760*scale)*.5f,0),Quaternion.identity,new Vector3(scale,scale,1));GUI.matrix=basis;
        if(!turning)Sheet(page,true);
        else{
            float u=Mathf.Clamp01((Time.unscaledTime-turnAt)/TurnDuration),fold=Mathf.Cos(u*Mathf.PI);int direction=targetPage>=0&&targetPage<fromPage?-1:1;
            if(targetPage>=0)Sheet(targetPage,false);
            float hinge=direction>0?99:1181;
            GUI.matrix=basis*Matrix4x4.TRS(new Vector3(hinge,380,0),Quaternion.Euler(0,0,-direction*Mathf.Sin(u*Mathf.PI)*2.3f),new Vector3(fold,1-Mathf.Sin(u*Mathf.PI)*.018f,1))*Matrix4x4.Translate(new Vector3(-hinge,-380,0));
            GUI.enabled=false;
            if(u<.5f)Sheet(fromPage,false);else Paper();
            GUI.matrix=basis;float edge=hinge+direction*1082*fold;
            if(edge>90&&edge<1190){for(int i=0;i<26;i++){float opacity=Mathf.Sin(i/25f*Mathf.PI)*.22f*Mathf.Sin(u*Mathf.PI);Paint(new Rect(edge+direction*(i-13),58,1,644),new Color(.19f,.12f,.04f,opacity));}}
        }
        GUI.matrix=saved;GUI.color=color;GUI.enabled=enabled;GUI.depth=depth;
    }
}
