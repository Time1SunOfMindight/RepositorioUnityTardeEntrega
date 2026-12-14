using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using StarterAssets;

/// <summary>Fictional planetary lock inspired by distinct Roman, Greek and Mesopotamian traditions.</summary>
public sealed class ArenaEntryPuzzle:MonoBehaviour
{
    public Transform player,gate;
    public Collider gateCollider;
    public ArenaEntranceCinematic cinematic;
    public Transform lockAnchor;
    [UnityEngine.Serialization.FormerlySerializedAs("pedestals")] public Transform[] runeSockets=new Transform[3];
    public LineRenderer[] symbols=new LineRenderer[3];
    public TextMesh[] labels=new TextMesh[3];
    public int[] solution={0,1,2};
    public float interactionRange=3.2f,gateLift=10f,openingSeconds=2.2f;
    [Header("Camera da fechadura")]
    [Range(25,60)] public float focusFieldOfView=38f;
    [Min(.1f)] public float focusSeconds=.45f;
    public bool IsFocused {get;private set;}
    public bool IsCameraTransitioning => viewRoutine!=null;
    bool ownsView;
    Camera puzzleCamera;
    SolPortableCamera follow;
    SolPortableController movement;
    SolPortableDodge dodge;
    SolPortablePush push;
    SolPortableInputs inputs;
    Vector3 savedCameraPosition;
    Quaternion savedCameraRotation;
    float savedFov;
    bool movementEnabled,dodgeEnabled,pushEnabled,followEnabled,savedCursorVisible,inputCursorLocked,inputLookEnabled;
    CursorLockMode savedCursorLock;
    Renderer[] bodyRenderers;
    bool[] bodyVisibility;
    Coroutine viewRoutine;
    public bool IsSolved {get;private set;}
    public bool IsOpen {get;private set;}
    public int SelectedRune {get;private set;}=0;
    public bool CanInteract => InLockRange()&&!IsSolved&&(cinematic==null||!cinematic.IsPlaying);
    public int GetRune(int index)=>index>=0&&index<3?runes[index]:-1;
    readonly int[] runes={4,3,1};
    readonly string[] names={"ESPIGA","LANÇA","PORTAL","SOL","LUA"};
    public Transform[] rotors=new Transform[3];
    public Renderer[] rims=new Renderer[3],sealLights=new Renderer[3];
    public ParticleSystem lockSparks;
    [Header("Identidade visual - fontes opcionais")]
    public Font puzzleTitleFont,puzzleBodyFont;
    Texture2D buttonNormal,buttonHover,buttonPressed;
    static readonly Color Peach=new Color32(254,200,151,255),Orange=new Color32(250,150,64,255),Ink=new Color32(40,29,27,255);
    public bool IsTurning {get;private set;}
    public int FailedInvocations {get;private set;}
    public int TurnCount {get;private set;}
    float errorUntil,successPulse;
    readonly float[] rotorAngles=new float[3];
    readonly Vector3[] glyphScales=new Vector3[3];
    Coroutine turnRoutine;
    MaterialPropertyBlock glow;
    AudioSource lockAudio;
    AudioClip tickSound,errorSound,sealSound;
    Vector3 closed;
    void Awake(){
        if(gate!=null)closed=gate.localPosition;
        glow=new MaterialPropertyBlock();
        ApplyTypography();
        for(int i=0;i<3;i++){if(symbols[i]!=null)glyphScales[i]=symbols[i].transform.localScale;RefreshSymbol(i);}
        lockAudio=gameObject.AddComponent<AudioSource>();MarteAudio.Route(lockAudio, false);lockAudio.playOnAwake=false;lockAudio.spatialBlend=.25f;lockAudio.volume=.23f;lockAudio.maxDistance=12;
        tickSound=MakeTone("Bronze mechanism",440,.085f);errorSound=MakeTone("Unanswered invocation",125,.22f);sealSound=MakeTone("Seal resonance",720,.2f);
    }
    bool InLockRange()
    {
        if(player==null||lockAnchor==null)return false;
        Vector3 delta=lockAnchor.position-player.position;
        return new Vector2(delta.x,delta.z).magnitude<=interactionRange&&Mathf.Abs(delta.y)<3.5f;
    }
    void Update()
    {
        UpdateGlow();
        var keys=Keyboard.current;
        if(ownsView){
            if(keys!=null&&keys.escapeKey.wasPressedThisFrame){CloseFocus();return;}
            if(!IsFocused||IsCameraTransitioning||IsSolved)return;
            if(keys!=null){
                if(keys.digit1Key.wasPressedThisFrame)TrySelectRune(0);
                else if(keys.digit2Key.wasPressedThisFrame)TrySelectRune(1);
                else if(keys.digit3Key.wasPressedThisFrame)TrySelectRune(2);
                else if(keys.qKey.wasPressedThisFrame||keys.leftArrowKey.wasPressedThisFrame)TryRotateRune(SelectedRune,-1);
                else if(keys.eKey.wasPressedThisFrame||keys.rightArrowKey.wasPressedThisFrame)TryRotateRune(SelectedRune);
                else if(keys.rKey.wasPressedThisFrame)TryResetRunes();
                else if(keys.enterKey.wasPressedThisFrame)TryConfirm();
            }
            var mouse=Mouse.current;
            if(mouse!=null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame) &&
               mouse.position.ReadValue().y > 202*PanelScale() &&
               PointerOnLock(puzzleCamera,out Vector3 local) && local.y>-.48f && local.y<.58f)
                TryRotateRune(Mathf.Clamp(Mathf.RoundToInt(local.x/.96f)+1,0,2),mouse.rightButton.wasPressedThisFrame?-1:1);
            return;
        }
        if(!CanInteract)return;
        bool click=Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame&&PointerOnLock(GetViewCamera(),out _);
        if(keys!=null&&keys.eKey.wasPressedThisFrame||click)TryBeginFocus();
    }
    Camera GetViewCamera()=>cinematic!=null&&cinematic.viewCamera!=null?cinematic.viewCamera:Camera.main;
    bool PointerOnLock(Camera camera,out Vector3 local)
    {
        local=Vector3.zero;if(camera==null||lockAnchor==null||Mouse.current==null)return false;
        Ray ray=camera.ScreenPointToRay(Mouse.current.position.ReadValue());
        if(!new Plane(lockAnchor.forward,lockAnchor.position-lockAnchor.forward*.25f).Raycast(ray,out float distance))return false;
        local=lockAnchor.InverseTransformPoint(ray.GetPoint(distance));
        return Mathf.Abs(local.x)<=1.65f&&Mathf.Abs(local.y)<=.84f;
    }
    public bool TryBeginFocus()
    {
        if(!isActiveAndEnabled||ownsView||!CanInteract)return false;
        puzzleCamera=GetViewCamera();if(puzzleCamera==null||!puzzleCamera.isActiveAndEnabled)return false;
        movement=player.GetComponent<SolPortableController>();dodge=player.GetComponent<SolPortableDodge>();push=player.GetComponent<SolPortablePush>();inputs=player.GetComponent<SolPortableInputs>();
        if(movement!=null&&!movement.enabled||dodge!=null&&dodge.IsDodging)return false;
        follow=puzzleCamera.GetComponent<SolPortableCamera>();
        savedCameraPosition=puzzleCamera.transform.position;savedCameraRotation=puzzleCamera.transform.rotation;savedFov=puzzleCamera.fieldOfView;
        movementEnabled=movement!=null&&movement.enabled;dodgeEnabled=dodge!=null&&dodge.enabled;pushEnabled=push!=null&&push.enabled;followEnabled=follow!=null&&follow.enabled;
        savedCursorLock=Cursor.lockState;savedCursorVisible=Cursor.visible;
        if(inputs!=null){inputCursorLocked=inputs.cursorLocked;inputLookEnabled=inputs.cursorInputForLook;inputs.cursorLocked=false;inputs.cursorInputForLook=false;}
        ownsView=IsFocused=true;
        if(dodge!=null)dodge.enabled=false;
        if(movement!=null){movement.ResetInteractionLocomotion();movement.enabled=false;}
        if(push!=null)push.enabled=false;
        if(follow!=null)follow.enabled=false;
        puzzleCamera.fieldOfView=savedFov;
        bodyRenderers=player.GetComponentsInChildren<Renderer>(true);bodyVisibility=new bool[bodyRenderers.Length];
        for(int i=0;i<bodyRenderers.Length;i++){bodyVisibility[i]=bodyRenderers[i].enabled;bodyRenderers[i].enabled=false;}
        ClearInput();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        float tangent=Mathf.Tan(Mathf.Clamp(focusFieldOfView,25,60)*Mathf.Deg2Rad*.5f);
        float distance=Mathf.Max(3.25f/(2*tangent*Mathf.Max(.5f,puzzleCamera.aspect)*.94f),1.65f/(2*tangent*.75f));
        Vector3 center=lockAnchor.position-lockAnchor.forward*.24f-lockAnchor.up*.12f;
        Vector3 destination=center-lockAnchor.forward*distance;
        viewRoutine=StartCoroutine(BlendView(destination,Quaternion.LookRotation(lockAnchor.forward,lockAnchor.up),focusFieldOfView,false));
        return true;
    }
    public void CloseFocus()
    {
        if(!ownsView||!IsFocused)return;
        IsFocused=false;
        if(viewRoutine!=null){StopCoroutine(viewRoutine);viewRoutine=null;}
        viewRoutine=StartCoroutine(BlendView(savedCameraPosition,savedCameraRotation,savedFov,true));
    }
    IEnumerator BlendView(Vector3 destination,Quaternion rotation,float fov,bool returning)
    {
        Vector3 from=puzzleCamera.transform.position;Quaternion initial=puzzleCamera.transform.rotation;float initialFov=puzzleCamera.fieldOfView;
        float seconds=Mathf.Max(.1f,focusSeconds);
        for(float t=0;t<seconds;t+=Time.unscaledDeltaTime){
            if(puzzleCamera==null)break;
            float u=Mathf.SmoothStep(0,1,t/seconds);
            puzzleCamera.transform.SetPositionAndRotation(Vector3.Lerp(from,destination,u),Quaternion.Slerp(initial,rotation,u));puzzleCamera.fieldOfView=Mathf.Lerp(initialFov,fov,u);
            ClearInput();yield return null;
        }
        if(puzzleCamera!=null){puzzleCamera.transform.SetPositionAndRotation(destination,rotation);puzzleCamera.fieldOfView=fov;}
        viewRoutine=null;if(returning)RestoreView();

    }
    void ClearInput(){if(inputs!=null){inputs.move=inputs.look=Vector2.zero;inputs.jump=inputs.sprint=false;}}
    void RestoreView()
    {
        if(!ownsView)return;ownsView=IsFocused=false;
        if(puzzleCamera!=null){puzzleCamera.transform.SetPositionAndRotation(savedCameraPosition,savedCameraRotation);puzzleCamera.fieldOfView=savedFov;}
        if(bodyRenderers!=null)for(int i=0;i<bodyRenderers.Length;i++)if(bodyRenderers[i]!=null)bodyRenderers[i].enabled=bodyVisibility[i];
        ClearInput();
        if(inputs!=null){inputs.cursorLocked=inputCursorLocked;inputs.cursorInputForLook=inputLookEnabled;}
        if(movement!=null){movement.ResumeAfterDodge();movement.enabled=movementEnabled;}
        if(dodge!=null)dodge.enabled=dodgeEnabled;if(push!=null)push.enabled=pushEnabled;
        if(follow!=null)follow.enabled=followEnabled;
        Cursor.lockState=savedCursorLock;Cursor.visible=savedCursorVisible;
    }
    void OnDisable(){
        if(viewRoutine!=null){StopCoroutine(viewRoutine);viewRoutine=null;}
        if(turnRoutine!=null){StopCoroutine(turnRoutine);turnRoutine=null;}
        IsTurning=false;
        for(int i=0;i<3;i++){if(symbols[i]!=null&&glyphScales[i]!=Vector3.zero)symbols[i].transform.localScale=glyphScales[i];if(rotors[i]!=null)rotors[i].localRotation=Quaternion.Euler(0,0,rotorAngles[i]);RefreshSymbol(i);}
        RestoreView();
    }
    void OnDestroy(){if(buttonNormal!=null)Destroy(buttonNormal);if(buttonHover!=null)Destroy(buttonHover);if(buttonPressed!=null)Destroy(buttonPressed);if(tickSound!=null)Destroy(tickSound);if(errorSound!=null)Destroy(errorSound);if(sealSound!=null)Destroy(sealSound);}
    static float PanelScale()=>Mathf.Clamp(Mathf.Min(Screen.height/720f,Screen.width/840f),.25f,2f);
    readonly string[] cultures={"ROMA","HÉLADE","BABILÔNIA"};
    readonly string[] clues={"Marte protege os campos. Escolha o símbolo da colheita.","Ares vai à guerra. Escolha a arma de haste e ponta.","Nergal guarda o mundo dos mortos. Escolha sua entrada."};
    public bool TrySelectRune(int index)
    {
        if(!isActiveAndEnabled||!IsFocused||IsCameraTransitioning||!CanInteract||index<0||index>=3)return false;
        SelectedRune=index;for(int i=0;i<3;i++)RefreshSymbol(i);return true;
    }
    public bool TryRotateRune(int index,int direction=1)
    {
        if(!isActiveAndEnabled||IsSolved||IsTurning||player==null||index<0||index>=3||runeSockets[index]==null||gate==null||gateCollider==null||(cinematic!=null&&cinematic.IsPlaying))return false;
        if(!InLockRange()||!IsFocused||IsCameraTransitioning||Mathf.Abs(direction)!=1)return false;

        TrySelectRune(index);TurnCount++;errorUntil=0;
        int mask=1<<index;
        for(int i=0;i<3;i++)if((mask&(1<<i))!=0)runes[i]=(runes[i]+direction+5)%5;
        turnRoutine=StartCoroutine(AnimateTurn(mask,direction));
        PlayTone(tickSound,1+.08f*index);
        return true;
    }
    IEnumerator AnimateTurn(int mask,int direction)
    {
        IsTurning=true;bool changed=false;
        var initial=(float[])rotorAngles.Clone();
        for(int i=0;i<3;i++)if((mask&(1<<i))!=0)rotorAngles[i]+=72*direction;
        for(float t=0;t<.18f;t+=Time.unscaledDeltaTime){
            float u=Mathf.Clamp01(t/.18f),ease=Mathf.SmoothStep(0,1,u),squeeze=.08f+.92f*Mathf.Abs(Mathf.Cos(u*Mathf.PI));
            for(int i=0;i<3;i++)if((mask&(1<<i))!=0){
                if(rotors[i]!=null)rotors[i].localRotation=Quaternion.Euler(0,0,Mathf.Lerp(initial[i],rotorAngles[i],ease));
                if(symbols[i]!=null)symbols[i].transform.localScale=Vector3.Scale(glyphScales[i],new Vector3(squeeze,1,1));
            }
            if(!changed&&u>=.5f){for(int i=0;i<3;i++)RefreshSymbol(i);changed=true;}
            yield return null;
        }
        for(int i=0;i<3;i++){if(symbols[i]!=null)symbols[i].transform.localScale=glyphScales[i];if(rotors[i]!=null)rotors[i].localRotation=Quaternion.Euler(0,0,rotorAngles[i]);RefreshSymbol(i);}
        IsTurning=false;turnRoutine=null;

    }
    public bool TryResetRunes()
    {
        if(!IsFocused||IsCameraTransitioning||IsTurning||IsSolved)return false;
        SelectedRune=0;runes[0]=4;runes[1]=3;runes[2]=1;TurnCount=0;errorUntil=0;
        for(int i=0;i<3;i++){rotorAngles[i]=0;if(rotors[i]!=null)rotors[i].localRotation=Quaternion.identity;RefreshSymbol(i);}
        PlayTone(tickSound,.7f);return true;
    }
    public bool TryConfirm()
    {
        if(!isActiveAndEnabled||!IsFocused||IsCameraTransitioning||IsTurning||!CanInteract||IsSolved)return false;
        bool matched=solution!=null&&solution.Length==3;
        for(int i=0;i<3&&matched;i++)matched=runes[i]==solution[i];
        if(!matched){FailedInvocations++;errorUntil=Time.unscaledTime+1.1f;PlayTone(errorSound,.9f);return false;}
        IsSolved=true;SelectedRune=-1;StartCoroutine(Celebrate());return true;
    }
    IEnumerator Celebrate()
    {
        for(int i=0;i<3;i++){successPulse=i+1;PlayTone(sealSound,1+i*.18f);if(lockSparks!=null){lockSparks.Play();lockSparks.Emit(12);}yield return new WaitForSecondsRealtime(.18f);}
        yield return new WaitForSecondsRealtime(.25f);CloseFocus();StartCoroutine(OpenGate());
    }
    void RefreshSymbol(int index)
    {
        if(labels[index]!=null){labels[index].text=names[runes[index]];var labelRenderer=labels[index].GetComponent<Renderer>();if(labelRenderer)labelRenderer.enabled=true;}
        var line=symbols[index];if(line==null)return;
        var points=new System.Collections.Generic.List<Vector3>();
        int rune=runes[index];line.loop=false;
        if(rune==0){
            points.Add(new Vector3(0,-.36f,0));points.Add(new Vector3(0,.35f,0));
            for(int j=0;j<4;j++){float y=.24f-j*.13f;points.Add(new Vector3(0,y-.1f,0));points.Add(new Vector3(.16f,y+.04f,0));points.Add(new Vector3(.11f,y-.09f,0));points.Add(new Vector3(0,y-.16f,0));points.Add(new Vector3(-.16f,y-.02f,0));points.Add(new Vector3(-.1f,y-.13f,0));points.Add(new Vector3(0,y-.19f,0));}
        }else if(rune==1){points.AddRange(new[]{new Vector3(0,-.37f,0),new Vector3(0,.18f,0),new Vector3(-.13f,.15f,0),new Vector3(0,.4f,0),new Vector3(.13f,.15f,0),new Vector3(0,.18f,0),new Vector3(0,-.37f,0)});
        }else if(rune==2){points.AddRange(new[]{new Vector3(-.3f,-.34f,0),new Vector3(-.3f,.18f,0),new Vector3(-.2f,.34f,0),new Vector3(.2f,.34f,0),new Vector3(.3f,.18f,0),new Vector3(.3f,-.34f,0),new Vector3(.15f,-.34f,0),new Vector3(.15f,.12f,0),new Vector3(0,.23f,0),new Vector3(-.15f,.12f,0),new Vector3(-.15f,-.34f,0),new Vector3(-.3f,-.34f,0)});
        }else if(rune==3){for(int j=0;j<=48;j++){float a=j*Mathf.PI*2/48;points.Add(new Vector3(Mathf.Cos(a)*.28f,Mathf.Sin(a)*.28f,0));if(j%6==0){points.Add(new Vector3(Mathf.Cos(a)*.39f,Mathf.Sin(a)*.39f,0));points.Add(new Vector3(Mathf.Cos(a)*.28f,Mathf.Sin(a)*.28f,0));}}}
        else {line.loop=true;for(int j=0;j<40;j++){float t=j/39f;bool outer=t<.5f;float a=outer?Mathf.Lerp(-Mathf.PI*.5f,Mathf.PI*.5f,t*2):Mathf.Lerp(Mathf.PI*.5f,-Mathf.PI*.5f,(t-.5f)*2);points.Add(new Vector3(Mathf.Cos(a)*(outer?.39f:.22f),Mathf.Sin(a)*.39f,0));}}
        line.positionCount=points.Count;line.SetPositions(points.ToArray());
        Color color=index==SelectedRune?Peach:Orange;line.startColor=line.endColor=color;
    }
    void UpdateGlow()
    {
        if(glow==null)return;
        for(int i=0;i<3;i++){
            bool selected=SelectedRune==i;
            Color color=(IsSolved&&successPulse>i)?new Color(.4f,1,.74f):Time.unscaledTime<errorUntil?new Color(1,.08f,.025f):selected?Peach:Orange*.3f;
            float pulse=selected?1.1f+.22f*Mathf.Sin(Time.unscaledTime*3):.6f;
            glow.Clear();glow.SetColor("_EmissionColor",color*pulse);
            if(rims[i]!=null)rims[i].SetPropertyBlock(glow);if(sealLights[i]!=null)sealLights[i].SetPropertyBlock(glow);
            if(symbols[i]!=null){Color glyph=(IsSolved&&successPulse>i)?new Color(.4f,1,.74f):Time.unscaledTime<errorUntil?new Color(1,.23f,.1f):selected?Peach:Orange;symbols[i].startColor=symbols[i].endColor=glyph;}
        }
    }
    AudioClip MakeTone(string name,float frequency,float duration)
    {
        int count=Mathf.CeilToInt(22050*duration);var data=new float[count];
        for(int i=0;i<count;i++){float t=i/22050f;data[i]=Mathf.Exp(-t/duration*5)*(Mathf.Sin(2*Mathf.PI*frequency*t)*.65f+Mathf.Sin(2*Mathf.PI*frequency*2.76f*t)*.18f);}
        var clip=AudioClip.Create(name,count,1,22050,false);clip.hideFlags=HideFlags.HideAndDontSave;clip.SetData(data,0);return clip;
    }
    void PlayTone(AudioClip clip,float pitch){if(lockAudio!=null&&clip!=null){lockAudio.pitch=pitch;lockAudio.PlayOneShot(clip);}}
    IEnumerator OpenGate()
    {
        for(int i=0;i<3;i++)if(symbols[i]!=null)symbols[i].startColor=symbols[i].endColor=new Color(.35f,1,.8f);
        float seconds=Mathf.Max(.2f,openingSeconds);
        for(float t=0;t<seconds;t+=Time.deltaTime){gate.localPosition=closed+Vector3.up*gateLift*Mathf.SmoothStep(0,1,t/seconds);yield return null;}
        gate.localPosition=closed+Vector3.up*gateLift;
        gateCollider.enabled=false;IsOpen=true;
    }
    void ApplyTypography()
    {
        if(puzzleTitleFont==null){puzzleTitleFont=GuardianUIFonts.Title;}
        if(puzzleBodyFont==null){puzzleBodyFont=GuardianUIFonts.Body;}
        if(lockAnchor==null)return;
        foreach(var label in lockAnchor.GetComponentsInChildren<TextMesh>(true)){
            var renderer=label.GetComponent<Renderer>();
            bool symbolName=System.Array.IndexOf(labels,label)>=0;
            if(!symbolName){if(renderer)renderer.enabled=false;continue;}
            label.font=GuardianUIFonts.BodyStrong;label.fontSize=64;label.characterSize=.014f;label.color=Color.white;
            if(renderer){renderer.sharedMaterial=label.font.material;renderer.enabled=true;}
        }
    }

    Texture2D ColorTexture(Color color)
    {
        var texture=new Texture2D(2,2){hideFlags=HideFlags.HideAndDontSave};texture.SetPixels(new[]{color,color,color,color});texture.Apply();return texture;
    }
    GUIStyle ButtonStyle(float scale)
    {
        if(buttonNormal==null){buttonNormal=ColorTexture(Ink);buttonHover=ColorTexture(Orange);buttonPressed=ColorTexture(Peach);}
        var style=new GUIStyle(GUI.skin.button){font=GuardianUIFonts.BodyStrong,fontSize=Mathf.RoundToInt(12*scale),fontStyle=FontStyle.Normal,alignment=TextAnchor.MiddleCenter,padding=new RectOffset(3,3,2,2)};
        style.normal.background=buttonNormal;style.normal.textColor=Color.white;style.hover.background=buttonHover;style.hover.textColor=Ink;style.active.background=buttonPressed;style.active.textColor=Ink;style.focused.background=buttonNormal;style.focused.textColor=Peach;return style;
    }
    bool ThemedButton(Rect rect,string label,GUIStyle style,bool primary=false)
    {
        Color old=GUI.color;GUI.color=primary?Orange:new Color(Peach.r,Peach.g,Peach.b,.5f);GUI.DrawTexture(new Rect(rect.x-1,rect.y-1,rect.width+2,rect.height+2),Texture2D.whiteTexture);GUI.color=Color.white;
        bool clicked=GUI.Button(rect,label,style);GUI.color=old;return clicked;
    }
    void OnGUI()
    {
        if(player==null||(cinematic!=null&&cinematic.IsPlaying)||(!IsFocused&&!CanInteract&&!IsSolved)||IsOpen&&!IsFocused)return;
        float scale=PanelScale(),w=Mathf.Min(Screen.width-24,814*scale),x=(Screen.width-w)*.5f;
        var old=GUI.color;bool enabledBefore=GUI.enabled;var button=ButtonStyle(scale);
        var text=new GUIStyle(GUI.skin.label){font=puzzleBodyFont,alignment=TextAnchor.MiddleCenter,wordWrap=true,fontSize=Mathf.RoundToInt(18*scale)};text.normal.textColor=Color.white;
        if(!IsFocused){
            if(CanInteract){float width=240*scale;GUI.color=new Color(Ink.r,Ink.g,Ink.b,.8f);GUI.DrawTexture(new Rect((Screen.width-width)*.5f,Screen.height-80*scale,width,36*scale),Texture2D.whiteTexture);GUI.color=Color.white;GUI.Label(new Rect((Screen.width-width)*.5f,Screen.height-80*scale,width,36*scale),"E · Examinar fechadura",text);}
            GUI.color=old;return;
        }
        button.fontSize=Mathf.Max(10,Mathf.RoundToInt(17*scale));
        GUI.enabled=enabledBefore&&!IsCameraTransitioning&&!IsSolved;
        if(ThemedButton(new Rect(Screen.width-138*scale,16*scale,122*scale,35*scale),"Sair · Esc",button))CloseFocus();
        float y=Screen.height-202*scale;
        GUI.color=new Color(Ink.r,Ink.g,Ink.b,.97f);
        GUI.DrawTexture(new Rect(x,y,w,194*scale),Texture2D.whiteTexture);
        GUI.color=Peach;
        GUI.DrawTexture(new Rect(x,y,w,2*scale),Texture2D.whiteTexture);
        GUI.color=Color.white;
        GUI.enabled=enabledBefore;
        if(IsSolved){
            GUI.Label(new Rect(x,y,w,194*scale),"Selos alinhados. O portão está abrindo.",text);
            GUI.color=old;return;
        }
        bool ready=enabledBefore&&!IsCameraTransitioning&&!IsTurning;
        float cell=(w-18*scale)/3;
        for(int i=0;i<3;i++){
            float col=x+9*scale+i*cell;
            text.normal.textColor=i==SelectedRune?Orange:Peach;
            GUI.Label(new Rect(col,y+6*scale,cell,26*scale),(i+1)+"  ·  "+cultures[i],text);
            text.normal.textColor=Color.white;
            GUI.Label(new Rect(col+6*scale,y+31*scale,cell-12*scale,73*scale),clues[i],text);
            GUI.enabled=ready;
            float row=y+108*scale;
            if(ThemedButton(new Rect(col+8*scale,row,42*scale,34*scale),"<",button))TryRotateRune(i,-1);
            if(ThemedButton(new Rect(col+cell-50*scale,row,42*scale,34*scale),">",button))TryRotateRune(i);
            GUI.enabled=enabledBefore;
            GUI.Label(new Rect(col+51*scale,row,cell-102*scale,34*scale),names[runes[i]],text);
        }
        text.fontSize=Mathf.Max(10,Mathf.RoundToInt(16*scale));
        text.normal.textColor=Peach;
        GUI.Label(new Rect(x+8*scale,y+149*scale,w-202*scale,39*scale),
            Time.unscaledTime<errorUntil?"Combinação incorreta. Confira as pistas.":
            "1, 2, 3  Selecionar     ·     Q / E  Girar     ·     R  Reiniciar",text);
        GUI.enabled=ready;
        if(ThemedButton(new Rect(x+w-187*scale,y+151*scale,174*scale,34*scale),"Confirmar · Enter",button,true))TryConfirm();
        GUI.enabled=enabledBefore;GUI.color=old;
    }
}
