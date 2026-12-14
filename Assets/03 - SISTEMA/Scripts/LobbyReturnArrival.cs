using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using StarterAssets;

/// <summary>A short fade to black and back when returning to the Lobby.</summary>
public sealed class LobbyReturnArrival : MonoBehaviour
{
    public ThirdPersonController player;
    [Header("Escurecer e clarear a tela")]
    [Range(.6f,1.5f)] public float duration = .95f;
    static string pendingSource;
    static LobbyReturnArrival current;
    public static bool IsActive => current != null && current.running;
    public bool Completed { get; private set; }
    public bool WasSkipped { get; private set; }
    public string SourceScene { get; private set; }
    public float Progress { get; private set; }
    public float FadeOpacity => screenFade != null ? screenFade.color.a : 0;
    public string Stage { get; private set; } = "Inativo";
    bool running, positioned;
    GameObject overlay;
    Image screenFade;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession(){pendingSource=null;current=null;SceneManager.sceneLoaded-=SceneLoaded;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Subscribe(){SceneManager.sceneLoaded+=SceneLoaded;}
    static void SceneLoaded(Scene scene,LoadSceneMode mode)
    {
        if(mode==LoadSceneMode.Additive)return;
        if(!CampaignProgress26.IsLobby(scene.name)&&scene.name!="Loading")pendingSource=null;
    }
    public static void PrepareReturn(string sourceScene){pendingSource=sourceScene;}
    void Awake()
    {
        if(string.IsNullOrEmpty(pendingSource)||!CampaignProgress26.IsLobby(gameObject.scene.name))return;
        SourceScene=pendingSource;pendingSource=null;
        if(player==null)return;
        BeginFade();
    }
    void BeginFade()
    {
        current=this;running=true;positioned=false;Completed=false;WasSkipped=false;Progress=0;Stage="Escurecendo";
        overlay=new GameObject("Retorno / escurecimento da tela",typeof(RectTransform),typeof(Canvas));
        overlay.transform.SetParent(transform,false);
        var canvas=overlay.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32760;
        var panel=new GameObject("Tela preta",typeof(RectTransform),typeof(Image));panel.transform.SetParent(overlay.transform,false);
        screenFade=panel.GetComponent<Image>();screenFade.raycastTarget=false;screenFade.color=new Color(0,0,0,0);
        var rect=screenFade.rectTransform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;
    }
#if UNITY_EDITOR
    public void PreviewTransition()
    {
        if(!Application.isPlaying||running||player==null)return;
        SourceScene="Previa";
        BeginFade();
        StartCoroutine(Start());
    }
#endif
    IEnumerator Start()
    {
        if(!running)yield break;
        float elapsed=0;
        try{
            while(elapsed<duration&&running){
                Progress=Mathf.Clamp01(elapsed/duration);
                float alpha;
                if(Progress<.32f){Stage="Escurecendo";alpha=Mathf.SmoothStep(0,1,Progress/.32f);}
                else if(Progress<.45f){Stage="Tela escura";alpha=1;}
                else{Stage="Clareando";alpha=1-Mathf.SmoothStep(0,1,(Progress-.45f)/.55f);}
                if(!positioned&&Progress>=.32f)PositionPlayer();
                if(screenFade!=null)screenFade.color=new Color(0,0,0,alpha);
                elapsed+=Mathf.Min(Time.unscaledDeltaTime,.05f);
                yield return null;
            }
        }
        finally{Finish();}
    }
    void PositionPlayer()
    {
        positioned=true;if(player==null)return;
        var controller=player.GetComponent<CharacterController>();bool wasEnabled=controller!=null&&controller.enabled;
        if(controller!=null)controller.enabled=false;
        player.transform.position=transform.position;
        if(controller!=null)controller.enabled=wasEnabled;
    }
    public void RequestSkip(){if(!running)return;WasSkipped=true;Finish();}
    void Finish()
    {
        if(!running&&overlay==null)return;
        if(running&&!positioned)PositionPlayer();
        running=false;Completed=true;Progress=1;Stage="Concluido";
        if(screenFade!=null)screenFade.color=new Color(0,0,0,0);
        if(overlay!=null){overlay.SetActive(false);Destroy(overlay);}
        overlay=null;screenFade=null;
    }
    void OnDisable(){StopAllCoroutines();Finish();}
    void OnDestroy(){Finish();if(current==this)current=null;}
}
