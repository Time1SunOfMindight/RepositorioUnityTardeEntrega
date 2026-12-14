using UnityEngine;
using UnityEngine.InputSystem;

public sealed class VenusFortressChest : MonoBehaviour
{
    public bool directLaboratoryKey;
    public GameObject keyVisual;
    public GameObject lockVisual;
    public Transform lidHinge;
    public GameObject laboratoryKeyVisual;
    public Vector3 keyPosition;
    public Vector3 chestPosition;
    public float keyRadius=3.4f;
    public float chestRadius=3.2f;
    public static bool HasKey {get;private set;}
    public static bool ChestOpened {get;private set;}
    public static bool HasLaboratoryKey {get;private set;}
    public static bool LaboratoryKeyInserted {get;private set;}
    public static bool TryInsertLaboratoryKey()
    {
        if(!HasLaboratoryKey||LaboratoryKeyInserted)return false;
        HasLaboratoryKey=false;LaboratoryKeyInserted=true;return true;
    }
    Transform player;
    float animationStart=-100, noticeUntil;
    string notice;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession(){HasKey=false;ChestOpened=false;HasLaboratoryKey=false;LaboratoryKeyInserted=false;}
    void Start()
    {

        if (directLaboratoryKey)
        {
            if (keyVisual) keyVisual.SetActive(!HasLaboratoryKey && !LaboratoryKeyInserted);
            return;
        }
        if (keyVisual) keyVisual.SetActive(!HasKey && !ChestOpened);
        if(lockVisual)lockVisual.SetActive(!ChestOpened);
        if(lidHinge)lidHinge.localRotation=Quaternion.Euler(ChestOpened?105:0,0,0);
        if(laboratoryKeyVisual)laboratoryKeyVisual.SetActive(ChestOpened&&!HasLaboratoryKey&&!LaboratoryKeyInserted);
    }
    Transform Player()
    {
        if(!player){var controller=Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();if(controller)player=controller.transform;}
        return player;
    }
    bool Near(Vector3 position,float radius){return Player()&&Vector3.Distance(player.position,position)<=radius;}
    void Update()
    {
        if(Time.timeScale<=0)return;
        if(ChestOpened&&lidHinge&&Time.time-animationStart<.85f)
            lidHinge.localRotation=Quaternion.Euler(Mathf.SmoothStep(0,105,Mathf.Clamp01((Time.time-animationStart)/.75f)),0,0);
        bool pressed=(Keyboard.current!=null&&Keyboard.current.eKey.wasPressedThisFrame)||(Gamepad.current!=null&&Gamepad.current.buttonWest.wasPressedThisFrame);
        if(!pressed)return;
        if (directLaboratoryKey) { TryCollectKey(); return; }
        if(!HasKey&&!ChestOpened&&Near(keyPosition,keyRadius))TryCollectKey();
        else if(!ChestOpened&&Near(chestPosition,chestRadius))TryOpenChest();
        else if(ChestOpened&&!HasLaboratoryKey&&!LaboratoryKeyInserted&&Near(chestPosition,chestRadius))TryCollectLaboratoryKey();
    }
    public bool TryCollectKey()
    {
        if (directLaboratoryKey)
        {
            if (Time.timeScale <= 0 || HasLaboratoryKey || LaboratoryKeyInserted || !Near(keyPosition, keyRadius))
                return false;
            HasLaboratoryKey = true;
            if (keyVisual) keyVisual.SetActive(false);
            VenusPuzzleProgress19.Complete(VenusPuzzle19.Fortaleza);
            ShowNotice("Chave do laboratório adicionada ao inventário.");
            return true;
        }
        if(Time.timeScale<=0||HasKey||ChestOpened||!Near(keyPosition,keyRadius))return false;
        HasKey=true;if(keyVisual)keyVisual.SetActive(false);ShowNotice("Chave do baú coletada.");return true;
    }
    public bool TryOpenChest()
    {
        if(directLaboratoryKey||Time.timeScale<=0||ChestOpened||!Near(chestPosition,chestRadius))return false;
        if(!HasKey){ShowNotice("Baú trancado. Encontre a chave.");return false;}
        ChestOpened=true;animationStart=Time.time;VenusPuzzleProgress19.Complete(VenusPuzzle19.Fortaleza);
        if(laboratoryKeyVisual)laboratoryKeyVisual.SetActive(!HasLaboratoryKey&&!LaboratoryKeyInserted);
        if(lockVisual)lockVisual.SetActive(false);
        foreach(var collider in lidHinge.GetComponentsInChildren<Collider>())collider.enabled=false;
        ShowNotice("Baú aberto.");return true;
    }
    public bool TryCollectLaboratoryKey()
    {
        if(directLaboratoryKey||Time.timeScale<=0||!ChestOpened||HasLaboratoryKey||LaboratoryKeyInserted||!Near(chestPosition,chestRadius))return false;
        HasLaboratoryKey=true;if(laboratoryKeyVisual)laboratoryKeyVisual.SetActive(false);
        ShowNotice("Chave branca do laboratório adicionada ao inventário.");return true;
    }
    void ShowNotice(string text){notice=text;noticeUntil=Time.unscaledTime+3;}
    void OnGUI()
    {
        if(Time.timeScale<=0)return;
        float scale=Mathf.Clamp(Screen.height/900f,.7f,1.35f)*GamePreferences.TextMultiplier;
        var style=new GUIStyle(GUI.skin.box){ font = GameTypography.Body,fontSize=Mathf.RoundToInt(19*scale),alignment=TextAnchor.MiddleLeft,wordWrap=true};style.normal.textColor=Color.white;
        string objective=LaboratoryKeyInserted?"Fortaleza · Chave entregue na fechadura do laboratório":HasLaboratoryKey?"Fortaleza · Chave do laboratório coletada":ChestOpened?"Fortaleza · Colete a chave branca no baú":HasKey?"Fortaleza · Use a chave para abrir o baú":"Fortaleza · Encontre a chave do baú";
        if (directLaboratoryKey && !HasLaboratoryKey && !LaboratoryKeyInserted)
            objective = "Fortaleza • Encontre a chave do laboratório";
        GUI.Box(new Rect(18,145*scale,Mathf.Min(440*scale,Screen.width-36),52*scale),objective,style);
        string prompt=null;
        if(!ChestOpened&&!HasKey&&Near(keyPosition,keyRadius))prompt="[E] Coletar chave do baú";
        else if(!ChestOpened&&Near(chestPosition,chestRadius))prompt=HasKey?"[E] Abrir baú":"Baú trancado · Você precisa da chave";
        else if(ChestOpened&&!HasLaboratoryKey&&!LaboratoryKeyInserted&&Near(chestPosition,chestRadius))prompt="[E] Coletar chave branca do laboratório";
        if (directLaboratoryKey)
            prompt = !HasLaboratoryKey && !LaboratoryKeyInserted && Near(keyPosition, keyRadius)
                ? "[E] Coletar chave do laboratório" : null;
        if(Time.unscaledTime<noticeUntil)prompt=notice;
        if(prompt!=null)
        {
            style.alignment=TextAnchor.MiddleCenter;float width=Mathf.Min(540*scale,Screen.width-24);
            GUI.Box(new Rect((Screen.width-width)/2,Screen.height-115*scale,width,62*scale),prompt,style);
        }
    }
}


