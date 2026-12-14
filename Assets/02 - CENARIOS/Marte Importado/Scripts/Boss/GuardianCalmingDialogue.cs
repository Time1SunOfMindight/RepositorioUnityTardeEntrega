using UnityEngine;
using UnityEngine.InputSystem;
using StarterAssets;

/// <summary>Three successful conversations calm the guardian. A mistake resets the encounter. The voiced scene follows victory.</summary>
public sealed class GuardianCalmingDialogue : MonoBehaviour
{
    [System.Serializable]
    public class Stage
    {
        [TextArea] public string line;
        public string[] choices;
        [Range(0,1)] public int correctChoice;

    }
    public Stage[] stages;
    // Each option is an adjacent Sol / Marte pair. Free dialogue follows all six pairs.
    const int AfterBattle = 12;
    static readonly string[] clips = { "01_Sol", "02_Marte", "07_Sol", "05_Marte", "04_Sol", "08A_Marte", "03_Sol", "08B_Marte", "06_Sol", "10_Marte", "12_Sol", "11_Marte", "09_Sol", "13_Marte", "14_Sol", "15_Marte", "16_Sol", "17_Marte", "18_Sol", "19_Marte", "20_Sol", "21_Marte" };
    static readonly string[] subtitles = {
        "Sol: Eu apenas quero entender o motivo dessa agressividade!",
        "Marte: Você está mentindo. Eu sei que quer acabar comigo.",
        "Sol: Eu ainda não estou acreditando que você me traiu.",
        "Marte: Você não pode me culpar. Eu apenas fui influenciado.",
        "Sol: Marte, como você pôde ajudar no sumiço da Lua?",
        "Marte: Eu… eu realmente ajudei no sequestro da Lua, porém… eu fui enganado!",
        "Sol: Você é o guerreiro em quem mais confio. Seja o que for, podemos dialogar sobre a situação.",
        "Marte: Eu fui enganado por um ser que me coagiu a ajudá-lo no sequestro. Eu não tenho culpa. Pensei que estaria apenas fazendo justiça!",
        "Sol: Quem fez isso com você? Podemos resolver isso. Não precisamos brigar. Prometo te ouvir.",
        "Marte: Ok, vamos conversar.",
        "Sol: Eu confiava em você e, no fim, você traiu seu reino!",
        "Marte: Por favor, ao menos poupe minha vida!",
        "Sol: Tudo bem. O que poderia ter te convencido a me trair e sequestrar a Lua?",
        "Marte: Não fui eu que a sequestrei. Porém, para meu pesar, fui convencido a ajudar o Vazio por um bem que eu acreditava ser justo.",
        "Sol: Você poderia ter me contado sobre a situação. As coisas não precisavam chegar a esse nível. O que levou esse Vazio a sequestrar a Lua?",
        "Marte: Desculpe-me. Acabei não pensando nas consequências. Após ver a que isso levou, perdi minha coragem e força, como se tivessem sido roubadas de mim.",
        "Sol: Como assim, roubadas de você?",
        "Marte: Após o Vazio pegar a Lua, percebi que a sua vitalidade estava sendo sugada, assim como parte dos meus poderes.",
        "Sol: Quem é o Vazio?",
        "Marte: O nome dele é Buraco Negro. Ele habita nas profundezas do universo, além dos limites de Lactarys. Porém, acessar sua área é quase impossível. Acredito que, por esse motivo, ele tenha me usado através de uma criaturinha que apareceu no meio do reino. Entretanto, conheço uma forma de Vossa Majestade chegar lá.",
        "Sol: Diga de uma vez!",
        "Marte: Existem diversas relíquias espalhadas pelo reino de Lactarys. Três delas são as chaves para abrir o portal que te levará até o reino do Buraco Negro."
    };
    AudioSource voice;
    int current, last;
    bool speaking, pendingEpilogue;
    void SetupMars()
    {
        stages = new Stage[3];
        int[] calm = { 0, 1, 0 };
        for(int i=0;i<3;i++){
            int start=i*4;
            stages[i]=new Stage {
                line="SOL   /   Escolha sua resposta",
                choices=new[]{subtitles[start].Substring(5),subtitles[start+2].Substring(5)},
                correctChoice=calm[i]
            };
        }
        voice=gameObject.AddComponent<AudioSource>();
        voice.playOnAwake=false;
        voice.spatialBlend=0;
        voice.priority=32;
        var mixer=Resources.Load<UnityEngine.Audio.AudioMixer>("GameAudio");
        if(mixer!=null){
            var groups=mixer.FindMatchingGroups("Effects");
            if(groups.Length>0)voice.outputAudioMixerGroup=groups[0];
        }
    }
    void Speak(int first, int end)
    {
        speaking=true;
        current=first;
        last=end;
        response=subtitles[current];
        clickedNext=false;
        if(shot!=null)shot.FrameSpeaker(clips[current].EndsWith("_Marte"),current==AfterBattle||current==clips.Length-1,IsAngry);
        voice.Stop();
        voice.clip=Resources.Load<AudioClip>("VozesMarte/"+clips[current]);
        openedAt=Time.unscaledTime;
        if(voice.clip!=null){
            voice.Play();
            responseUntil=openedAt+voice.clip.length;
        }else{
            Debug.LogWarning("Falta a voz "+clips[current]);
            responseUntil=openedAt+Mathf.Max(2f,response.Length*.055f);
        }
    }
    public int CalmedStages { get; private set; }
    public bool IsOpen { get; private set; }
    public bool IsPacified { get; private set; }
    public bool IsAngry { get; private set; }
    public bool AwaitingChoice => IsOpen&&!speaking&&!showingResponse&&!closing&&(shot==null||!shot.IsRunning||shot.ReadyForChoices);
    ArenaBossEmergence boss;
    SolPortableController movement;
    SolPortableDodge dodge;
    SolPortablePush push;
    SolPortableCamera cameraControl;
    SolPortableInputs input;
    bool movementEnabled,dodgeEnabled,pushEnabled,cameraEnabled,cursorVisible,ownsControls;
    CursorLockMode cursorLock;
    bool inputCursorLocked,inputLookEnabled;
    bool showingResponse;
    string response;
    float responseUntil, openedAt;
    int selectedChoice; bool closing; GuardianDialogueCinematic shot;
    void Awake(){SetupMars();boss=GetComponent<ArenaBossEmergence>();shot=GetComponent<GuardianDialogueCinematic>();if(shot==null)shot=gameObject.AddComponent<GuardianDialogueCinematic>();}
    void Update()
    {
        if(boss==null||!boss.HasEmerged||boss.BriefingOpen)return;
        if(!IsOpen&&!IsPacified&&boss.IsSegmentReadyForDialogue&&
            (boss.cinematic==null||!boss.cinematic.IsPlaying)){
            var currentDodge=boss.player!=null?boss.player.GetComponent<SolPortableDodge>():null;
            if(currentDodge==null||!currentDodge.IsDodging)Open();
        }
        if(!IsOpen)return;
        if(closing){if(shot==null||!shot.IsRunning)FinishDialogue();return;}
        if(speaking){
            bool advance=Time.unscaledTime-openedAt>.45f &&
                (clickedNext||(Keyboard.current!=null&&(Keyboard.current.enterKey.wasPressedThisFrame||Keyboard.current.spaceKey.wasPressedThisFrame))||
                 (Gamepad.current!=null&&Gamepad.current.buttonSouth.wasPressedThisFrame));
            if(!advance&&(Time.unscaledTime<responseUntil||voice.isPlaying))return;
            voice.Stop();
            if(current<last){Speak(current+1,last);return;}
            speaking=false;
            openedAt=Time.unscaledTime;
            responseUntil=openedAt+.35f;
            return;
        }
        if(showingResponse){
            bool skip=Keyboard.current!=null&&Keyboard.current.enterKey.wasPressedThisFrame||Gamepad.current!=null&&Gamepad.current.buttonSouth.wasPressedThisFrame;
            if(Time.unscaledTime>=responseUntil||skip&&Time.unscaledTime-openedAt>1.0f){
                if(pendingEpilogue){
                    // Keep controls locked and prevent campaign progression until the last line.
                    pendingEpilogue=false;
                    IsPacified=true;
                    Speak(AfterBattle,clips.Length-1);
                    return;
                }
                closing=true;
                if(shot!=null&&shot.IsRunning){if(IsPacified)shot.DeliverLetter();else shot.ReturnToGameplay();}
                else FinishDialogue();
            }
            return;
        }
        if(!AwaitingChoice)return;
        if(Time.unscaledTime-openedAt<.2f)return;
        var keys=Keyboard.current;
        if(keys!=null){if(keys.digit1Key.wasPressedThisFrame||keys.numpad1Key.wasPressedThisFrame)Choose(0);
            else if(keys.digit2Key.wasPressedThisFrame||keys.numpad2Key.wasPressedThisFrame)Choose(1);
}
        if(!AwaitingChoice)return;
        var pad=Gamepad.current;
        bool up=(keys!=null&&keys.upArrowKey.wasPressedThisFrame)||(pad!=null&&pad.dpad.up.wasPressedThisFrame);
        bool down=(keys!=null&&keys.downArrowKey.wasPressedThisFrame)||(pad!=null&&pad.dpad.down.wasPressedThisFrame);
        int count=stages[CalmedStages].choices.Length;
        if(up)selectedChoice=(selectedChoice+count-1)%count;
        if(down)selectedChoice=(selectedChoice+1)%count;
        if((keys!=null&&keys.enterKey.wasPressedThisFrame)||(pad!=null&&pad.buttonSouth.wasPressedThisFrame))Choose(selectedChoice);
    }
    void Open()
    {
        if(boss.player==null||stages==null||stages.Length<3)return;
        IsOpen=true;showingResponse=closing=false;selectedChoice=0;openedAt=Time.unscaledTime;
        movement=boss.player.GetComponent<SolPortableController>();dodge=boss.player.GetComponent<SolPortableDodge>();push=boss.player.GetComponent<SolPortablePush>();input=boss.player.GetComponent<SolPortableInputs>();
        cameraControl=boss.cinematic!=null?boss.cinematic.followCamera:(Camera.main!=null?Camera.main.GetComponent<SolPortableCamera>():null);
        movementEnabled=movement!=null&&movement.enabled;dodgeEnabled=dodge!=null&&dodge.enabled;pushEnabled=push!=null&&push.enabled;cameraEnabled=cameraControl!=null&&cameraControl.enabled;
        cursorLock=Cursor.lockState;cursorVisible=Cursor.visible;ownsControls=true;
        if(dodge!=null)dodge.enabled=false;
        if(movement!=null){movement.ResetInteractionLocomotion();movement.enabled=false;}
        if(push!=null)push.enabled=false;
        if(cameraControl!=null)cameraControl.enabled=false;
        if(input!=null){inputCursorLocked=input.cursorLocked;inputLookEnabled=input.cursorInputForLook;input.cursorLocked=false;input.cursorInputForLook=false;}
        ClearInput();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;if(shot!=null)shot.Begin(boss);
        BeginPanel();

    }
    /// <summary>Returns false for invalid/repeated input; only one choice resolves a conversation.</summary>
    public bool Choose(int choice)
    {
        if(!AwaitingChoice||choice<0||choice>=stages[CalmedStages].choices.Length)return false;
        int first=CalmedStages*4+choice*2;
        IsAngry=choice!=stages[CalmedStages].correctChoice;
        showingResponse=true;
        if(IsAngry){
            CalmedStages=0;
            boss.ResetDodgeBar();
        }else CalmedStages++;
        pendingEpilogue=CalmedStages==3;
        Speak(first,first+1);
        return true;
    }
    void ClearInput(){if(input!=null){input.move=input.look=Vector2.zero;input.jump=input.sprint=false;}}
    void FinishDialogue()
    {
        if (boss.player != null && boss.player.TryGetComponent<GuardianEncounterVitality>(out var vitality))
            vitality.HealAfterDialogue();
        Close();
        if(IsPacified){
            foreach(var flow in UnityEngine.Object.FindObjectsByType<MonoBehaviour>())
                if(flow.GetType().Name=="CampaignFlow26"){flow.SendMessage("MarsDeliveryFinished");break;}
        }
    }
    void Close(){EndPanel();pendingEpilogue=speaking=false;if(voice!=null)voice.Stop();bool wasOpen=IsOpen;IsOpen=showingResponse=closing=false;if(shot!=null)shot.Abort();RestoreControls();if(wasOpen&&!IsPacified&&boss!=null)boss.ContinueAfterDialogue();}
    public void ResetEncounter(){Close();CalmedStages=0;IsPacified=IsAngry=false;}
    void RestoreControls()
    {
        if(!ownsControls)return;ownsControls=false;ClearInput();
        if(movement!=null){movement.ResumeAfterDodge();movement.enabled=movementEnabled;}
        if(dodge!=null)dodge.enabled=dodgeEnabled;
        if(push!=null)push.enabled=pushEnabled;
        if(cameraControl!=null)cameraControl.enabled=cameraEnabled;
        if(input!=null){input.cursorLocked=inputCursorLocked;input.cursorInputForLook=inputLookEnabled;}
        Cursor.lockState=cursorLock;Cursor.visible=cursorVisible;
    }
    void OnDisable(){Close();}
    MonoBehaviour campaign;
    int rendered=-2, highlighted=-1, lastWidth, lastHeight;
    bool clickedNext;
    void BeginPanel(){
        foreach(var item in UnityEngine.Object.FindObjectsByType<MonoBehaviour>()){
            if(item.GetType().Name!="CampaignFlow26")continue;
            campaign=item;
            campaign.SendMessage("BeginMarsPanel",(System.Action<int>)PanelInput);
            break;
        }
        rendered=-2;highlighted=-1;clickedNext=false;
    }
    void PanelInput(int option){
        if(option<0){if(speaking)clickedNext=true;}
        else Choose(option);
    }
    void EndPanel(){
        if(campaign!=null)campaign.SendMessage("EndMarsPanel");
        campaign=null;
    }
    void LateUpdate(){
        if(!IsOpen||campaign==null)return;
        if(closing){EndPanel();return;}
        if(!showingResponse&&!AwaitingChoice)return;
        int view=showingResponse?current:-1;
        if(view!=rendered||Screen.width!=lastWidth||Screen.height!=lastHeight){
            rendered=view;lastWidth=Screen.width;lastHeight=Screen.height;
            string[] info;
            if(view<0){
                var choices=stages[CalmedStages].choices;
                info=new[]{"SOL","",choices[0],choices[1]};
            }else{
                bool mars=clips[current].EndsWith("_Marte");
                string line=response.Substring(response.IndexOf(':')+1).Trim();
                if(mars&&current<AfterBattle)
                    line+=IsAngry?"\n<size=80%><color=#FFA688>Medo aumentou</color></size>":"\n<size=80%><color=#9CE6CB>Medo diminuiu</color></size>";
                info=new[]{mars?"MARTE":"SOL",line,current==clips.Length-1?"Concluir":"Pular fala"};
            }
            campaign.SendMessage("RenderMarsPanel",info);
            highlighted=-1;
        }
        if(view<0&&highlighted!=selectedChoice){
            highlighted=selectedChoice;
            campaign.SendMessage("SelectMarsOption",highlighted);
        }
    }

    void OnGUI(){
        if(campaign!=null)return;
        if(!IsOpen||closing)return;
        int oldDepth=GUI.depth;GUI.depth=-100;
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/760f),w=870*scale,x=(Screen.width-w)*.5f;
        bool caption=speaking||showingResponse;
        float y=Screen.height-(caption?226:278)*scale;
        Color white=new Color32(235,225,204,255);
        GuardianPresentation.Fill(new Rect(x-18*scale,y-12*scale,w+36*scale,(caption?162:224)*scale),new Color(.045f,.04f,.035f,.86f));
        GUI.Label(new Rect(x,y,w,caption?144*scale:62*scale),caption?response:stages[CalmedStages].line,GuardianPresentation.Text(Mathf.RoundToInt(21*scale),white,false,TextAnchor.UpperCenter));
        if(speaking && current<AfterBattle && current%2==1){
            GUI.Label(new Rect(x,y+106*scale,w,30*scale),IsAngry?"Medo aumentou":"Medo diminuiu",
                GuardianPresentation.Text(Mathf.RoundToInt(17*scale),IsAngry?new Color(1,.55f,.4f):new Color(.6f,.94f,.78f),false,TextAnchor.MiddleCenter));
        }
        if(AwaitingChoice){
            var choices=stages[CalmedStages].choices;
            for(int i=0;i<choices.Length;i++){
                Rect r=new Rect(x,y+(53+i*72)*scale,w,64*scale);
                if(Event.current.type==EventType.MouseMove&&r.Contains(Event.current.mousePosition))selectedChoice=i;
                bool selected=selectedChoice==i;
                if(selected)GuardianPresentation.Fill(r,new Color(1,.86f,.61f,.09f));
                GUI.Label(new Rect(r.x+14*scale,r.y,r.width-28*scale,r.height),(selected?"›  ":"   ")+(i+1)+". "+choices[i],GuardianPresentation.Text(Mathf.RoundToInt(17*scale),selected?white:new Color(.68f,.65f,.59f),false,TextAnchor.MiddleLeft));
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)){Choose(i);break;}
            }
        }
        GUI.depth=oldDepth;
    }
}
