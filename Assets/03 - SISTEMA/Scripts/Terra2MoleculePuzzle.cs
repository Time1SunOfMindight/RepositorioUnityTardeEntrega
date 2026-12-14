using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using StarterAssets;

public sealed class Terra2MoleculePuzzle : MonoBehaviour
{
    public GameObject exitBarrier;
    public Terra2InfectedZone infectedZone;
    public bool[] badMolecules={false,true,false,true,true,false,true,false};
    public int[] bonds={4,5,6,3,7,7,4,6};
    public int[] energy={3,5,4,2,3,4,4,2};
    public int[] residue={0,0,0,1,2,0,0,0};
    public int[] filterSignatures={1,2,3,4};
    public bool IsSolved {get;private set;}
    public bool IsOpen {get;private set;}
    public int ClassifiedCount {get;private set;}
    public int Errors {get;private set;}
    public bool AnalysisComplete {get{return ClassifiedCount==badMolecules.Length;}}
    public int LinkedCount {get;private set;}
    public static bool AnyOpen {get;private set;}
    public static int LastCloseFrame=-1;
    bool[] classified;
    bool[] linked,filterFilled;
    int selected=-1;
    ThirdPersonController player;
    Behaviour follow;
    bool playerEnabled,followEnabled,lookEnabled,cursorLocked,cursorVisible;
    CursorLockMode cursorMode;
    float previousTimeScale;
    GameObject canvas,overlay;
    Text prompt,status;
    Button[] molecules;
    Button[] filters;
    Text instructions;
    Button preserve,eliminate;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic(){AnyOpen=false;LastCloseFrame=-1;}
    void Awake(){classified=new bool[badMolecules.Length];linked=new bool[badMolecules.Length];filterFilled=new bool[filterSignatures.Length];}
    public bool IsBad(int index){int result=bonds[index]-energy[index]; return residue[index]>0||result<1||result>4;}
    void Start(){player=FindAnyObjectByType<ThirdPersonController>();BuildUI();}
    void Update()
    {
        if(player==null)return;
        if(IsOpen){if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)Close();return;}
        if(Time.timeScale==0){prompt.text="";return;}
        bool near=Vector3.Distance(player.transform.position,transform.position)<3.5f;
        prompt.text=near?(IsSolved?"Separação concluída · caminho liberado":"E · Abrir puzzle das moléculas"):"";
        if(near&&!IsSolved&&Keyboard.current!=null&&Keyboard.current.eKey.wasPressedThisFrame)Open();
    }
    public void Open()
    {
        if(IsOpen||IsSolved||player==null)return;
        IsOpen=true;AnyOpen=true;previousTimeScale=Time.timeScale;Time.timeScale=0;
        playerEnabled=player.enabled;player.enabled=false;follow=Camera.main!=null?Camera.main.GetComponent<SimpleFollowCamera>():null;followEnabled=follow!=null&&follow.enabled;if(follow!=null)follow.enabled=false;
        var input=player.GetComponent<StarterAssetsInputs>();if(input!=null){lookEnabled=input.cursorInputForLook;cursorLocked=input.cursorLocked;input.cursorInputForLook=false;input.cursorLocked=false;input.MoveInput(Vector2.zero);input.LookInput(Vector2.zero);}
        cursorMode=Cursor.lockState;cursorVisible=Cursor.visible;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;prompt.text="";overlay.SetActive(true);Refresh();EventSystem.current?.SetSelectedGameObject(molecules[0].gameObject);
    }
    public void Close()
    {
        if(!IsOpen)return;
        IsOpen=false;AnyOpen=false;LastCloseFrame=Time.frameCount;Time.timeScale=previousTimeScale;
        if(player!=null){player.enabled=playerEnabled;var input=player.GetComponent<StarterAssetsInputs>();if(input!=null){input.cursorInputForLook=lookEnabled;input.cursorLocked=cursorLocked;}}
        if(follow!=null)follow.enabled=followEnabled;Cursor.lockState=cursorMode;Cursor.visible=cursorVisible;if(overlay!=null)overlay.SetActive(false);EventSystem.current?.SetSelectedGameObject(null);
    }
    public bool TryClassify(int index,bool discard)
    {
        if(IsSolved||AnalysisComplete||index<0||index>=badMolecules.Length||classified[index])return false;
        if(discard!=IsBad(index)){Errors++;if(status!=null)status.text="Revise a análise: resultado = ligações − energia.\nPreserve resultados de 1 a 4, com resíduo = 0.";return false;}
        classified[index]=true;ClassifiedCount++;selected=-1;Refresh();
        if(AnalysisComplete&&status!=null)status.text="ANÁLISE CONCLUÍDA\nAgora conecte as 4 moléculas preservadas aos canais com o resultado correspondente.";
        return true;
    }
    public bool TryConnect(int index,int channel)
    {
        if(!AnalysisComplete||IsSolved||index<0||index>=badMolecules.Length||channel<0||channel>=filterSignatures.Length||IsBad(index)||linked[index]||filterFilled[channel])return false;
        if(bonds[index]-energy[index]!=channel+1){Errors++;if(status!=null)status.text="Esse canal tem outro resultado. Calcule ligações − energia\ne escolha um canal com o mesmo resultado.";return false;}
        linked[index]=true;filterFilled[channel]=true;LinkedCount++;selected=-1;
        if(LinkedCount==filterSignatures.Length)
        {
            IsSolved=true;Close();Terra2GateDisintegration.Open(exitBarrier);if(infectedZone!=null)infectedZone.Unlock();
        }
        Refresh();
        return true;
    }
    void Select(int i){if(IsSolved||(AnalysisComplete?(IsBad(i)||linked[i]):classified[i]))return;selected=i;Refresh();status.text=AnalysisComplete?"Molécula "+(char)('A'+i)+": calcule "+bonds[i]+" − "+energy[i]+" e escolha o canal.":"Molécula "+(char)('A'+i)+" · ligações "+bonds[i]+", energia "+energy[i]+", resíduo "+residue[i]+".\nPreservar ou eliminar?";}
    void Refresh()
    {
        if(molecules==null)return;
        for(int i=0;i<molecules.Length;i++)
        {
            molecules[i].interactable=AnalysisComplete?!IsBad(i)&&!linked[i]:!classified[i];var text=molecules[i].GetComponentInChildren<Text>();
            string code="MOLÉCULA "+(char)('A'+i);
            text.text=AnalysisComplete?(IsBad(i)?code+"\nELIMINADA":linked[i]?code+"\nCONECTADA":code+"\nL "+bonds[i]+" − E "+energy[i]):classified[i]?code+(IsBad(i)?"\nELIMINADA":"\nRESERVADA"):code+"\nL "+bonds[i]+" − E "+energy[i]+"  |  R "+residue[i];
            var outline=molecules[i].GetComponent<Outline>();outline.enabled=selected==i;outline.effectColor=new Color(.35f,.95f,.85f);
        }
        preserve.gameObject.SetActive(!AnalysisComplete);eliminate.gameObject.SetActive(!AnalysisComplete);preserve.interactable=eliminate.interactable=selected>=0;
        for(int i=0;i<filters.Length;i++){filters[i].gameObject.SetActive(AnalysisComplete);filters[i].interactable=selected>=0&&!filterFilled[i]&&!IsSolved;filters[i].GetComponentInChildren<Text>().text=filterFilled[i]?"CANAL "+(i+1)+"\nCONECTADO":"CANAL "+(i+1)+"\nL − E = "+(i+1);}
        instructions.fontSize=30;if(instructions.TryGetComponent<AccessibleTextSize>(out var instructionSize))instructionSize.SetBaseSize(30);instructions.supportRichText=true;instructions.text=AnalysisComplete?"<b>ETAPA 2 — CONECTE AS MOLÉCULAS AOS CANAIS</b>\n<size=21>Fórmula: Ligações (L) − Energia (E). O resultado deve ser o número do canal.</size>":"<b>ETAPA 1 — ANALISE AS MOLÉCULAS</b>\n<size=21>Fórmula: Ligações (L) − Energia (E). Preserve resultados de 1 a 4 com Resíduo (R) = 0.</size>";
        if(status!=null)status.text=IsSolved?"SEPARAÇÃO E CONEXÕES CONCLUÍDAS\nA zona infectada está liberada.":AnalysisComplete?"Canais conectados: "+LinkedCount+" / 4 · Selecione uma molécula preservada.":"Moléculas analisadas: "+ClassifiedCount+" / 8 · Erros: "+Errors;
    }
    void BuildUI()
    {
        canvas=new GameObject("Puzzle / interface",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;canvas.GetComponent<Canvas>().sortingOrder=220;
        var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        prompt=Label("Interagir",canvas.transform,"",new Vector2(0,-390),new Vector2(1200,60),25,false);
        overlay=Box("Puzzle das moléculas",canvas.transform,Vector2.zero,new Vector2(1600,900),new Color(.015f,.02f,.055f,.97f));var full=overlay.GetComponent<RectTransform>();full.anchorMin=Vector2.zero;full.anchorMax=Vector2.one;full.sizeDelta=Vector2.zero;
        Label("Título",overlay.transform,"PUZZLE DAS MOLÉCULAS",new Vector2(0,320),new Vector2(1250,80),43,true);
        instructions=Label("Instruções",overlay.transform,"",new Vector2(0,235),new Vector2(1250,95),30,false);
        molecules=new Button[badMolecules.Length];
        for(int i=0;i<molecules.Length;i++){int index=i;molecules[i]=ButtonUI("Molécula "+(i+1),overlay.transform,new Vector2(-450+(i%4)*300,105-(i/4)*145),new Vector2(260,115),()=>Select(index));molecules[i].gameObject.AddComponent<Outline>();molecules[i].GetComponentInChildren<Text>().fontSize=23;}
        status=Label("Estado",overlay.transform,"",new Vector2(0,-160),new Vector2(1300,110),23,false);
        preserve=ButtonUI("Preservar",overlay.transform,new Vector2(-210,-280),new Vector2(340,70),()=>{if(selected>=0)TryClassify(selected,false);});
        eliminate=ButtonUI("Eliminar",overlay.transform,new Vector2(210,-280),new Vector2(340,70),()=>{if(selected>=0)TryClassify(selected,true);});
        filters=new Button[filterSignatures.Length];for(int i=0;i<filters.Length;i++){int channel=i;filters[i]=ButtonUI("Canal "+(i+1),overlay.transform,new Vector2(-435+i*290,-280),new Vector2(250,75),()=>{if(selected>=0)TryConnect(selected,channel);});filters[i].GetComponentInChildren<Text>().fontSize=23;filters[i].gameObject.SetActive(false);}
        ButtonUI("Voltar ao jogo",overlay.transform,new Vector2(0,-390),new Vector2(380,64),Close);
        overlay.SetActive(false);
    }
    GameObject Box(string name,Transform parent,Vector2 pos,Vector2 size,Color color){var g=new GameObject(name,typeof(RectTransform),typeof(Image));g.transform.SetParent(parent,false);var r=g.GetComponent<RectTransform>();r.anchoredPosition=pos;r.sizeDelta=size;g.GetComponent<Image>().color=color;return g;}
    Button ButtonUI(string value,Transform parent,Vector2 pos,Vector2 size,UnityEngine.Events.UnityAction action){var g=new GameObject(value,typeof(RectTransform),typeof(GlassButtonImage),typeof(Button));g.transform.SetParent(parent,false);var r=g.GetComponent<RectTransform>();r.anchoredPosition=pos;r.sizeDelta=size;var b=g.GetComponent<Button>();Label(value,g.transform,value,Vector2.zero,size,26,false);MenuGlassStyle.Style(b);b.onClick.AddListener(action);return b;}
    Text Label(string name,Transform parent,string value,Vector2 pos,Vector2 size,int fontSize,bool title){var g=new GameObject(name,typeof(RectTransform),typeof(Text));g.transform.SetParent(parent,false);var r=g.GetComponent<RectTransform>();r.anchoredPosition=pos;r.sizeDelta=size;var text=g.GetComponent<Text>();text.text=value;text.font=title ? GameTypography.Title : GameTypography.Body;text.fontSize=fontSize;text.alignment=TextAnchor.MiddleCenter;text.color=Color.white;text.raycastTarget=false;return text;}
    void OnDisable(){Close();}
    void OnDestroy(){if(canvas!=null)Destroy(canvas);}
}
