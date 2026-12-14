using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using StarterAssets;

public sealed class Terra2LeverCutscene : MonoBehaviour
{
    public Transform handle;
    public Vector3[] shots, lookTargets;
    public float duration=8;
    public bool IsPlaying {get;private set;}
    public int CompletedCount {get;private set;}
    ThirdPersonController player;
    Camera camera;
    Text prompt;
    GameObject canvas, bars;
    Behaviour follow, collision;
    bool followEnabled, collisionEnabled, playerEnabled;
    Vector3 cameraPosition;
    Quaternion cameraRotation, leverRest;
    float fov;
    void Start()
    {
        player=FindAnyObjectByType<ThirdPersonController>();camera=Camera.main;leverRest=handle.localRotation;
        canvas=new GameObject("Alavanca / legenda",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;canvas.GetComponent<Canvas>().sortingOrder=150;
        var scale=canvas.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1600,900);
        bars=new GameObject("Faixas de cinema",typeof(RectTransform));bars.transform.SetParent(canvas.transform,false);var r=bars.GetComponent<RectTransform>();r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.sizeDelta=Vector2.zero;
        foreach(float y in new[]{0f,1f}) {var bar=new GameObject("Faixa",typeof(RectTransform),typeof(Image));bar.transform.SetParent(bars.transform,false);var br=bar.GetComponent<RectTransform>();br.anchorMin=new Vector2(0,y);br.anchorMax=new Vector2(1,y);br.pivot=new Vector2(.5f,y);br.sizeDelta=new Vector2(0,80);bar.GetComponent<Image>().color=Color.black;bar.GetComponent<Image>().raycastTarget=false;}
        bars.SetActive(false);
        var text=new GameObject("Interagir",typeof(RectTransform),typeof(Text));text.transform.SetParent(canvas.transform,false);var tr=text.GetComponent<RectTransform>();tr.anchorMin=tr.anchorMax=new Vector2(.5f,0);tr.pivot=new Vector2(.5f,0);tr.anchoredPosition=new Vector2(0,28);tr.sizeDelta=new Vector2(1000,55);
        prompt=text.GetComponent<Text>();prompt.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");prompt.fontSize=25;prompt.color=Color.white;prompt.alignment=TextAnchor.MiddleCenter;prompt.raycastTarget=false;var shadow=text.AddComponent<Shadow>();shadow.effectDistance=new Vector2(2,-2);shadow.effectColor=Color.black;
    }
    void Update()
    {
        if(player==null||Time.timeScale==0)return;
        if(IsPlaying) {prompt.text="O caminho das ruínas  ·  Espaço para pular";return;}
        bool near=Vector3.Distance(player.transform.position,transform.position)<3.6f;
        prompt.text=near?"E  ·  Acionar alavanca e revelar o percurso":"";
        if(near&&Keyboard.current!=null&&Keyboard.current.eKey.wasPressedThisFrame) Play();
    }
    public void Play() {if(IsPlaying||player==null||camera==null)return;StartCoroutine(Sequence());}
    IEnumerator Sequence()
    {
        IsPlaying=true;bars.SetActive(true);cameraPosition=camera.transform.position;cameraRotation=camera.transform.rotation;fov=camera.fieldOfView;
        follow=camera.GetComponent<SimpleFollowCamera>();collision=camera.GetComponent<Terra2CameraCollision>();followEnabled=follow!=null&&follow.enabled;collisionEnabled=collision!=null&&collision.enabled;playerEnabled=player.enabled;
        if(follow!=null)follow.enabled=false;if(collision!=null)collision.enabled=false;player.enabled=false;
        var input=player.GetComponent<StarterAssetsInputs>();if(input!=null){input.MoveInput(Vector2.zero);input.LookInput(Vector2.zero);input.jump=false;}
        float elapsed=0;
        while(elapsed<duration)
        {
            if(Keyboard.current!=null&&Keyboard.current.spaceKey.wasPressedThisFrame&&elapsed>.5f)break;
            elapsed+=Time.deltaTime;float t=Mathf.Clamp01(elapsed/duration);float path=t*(shots.Length-1);int i=Mathf.Min(shots.Length-2,(int)path);float fraction=Mathf.SmoothStep(0,1,path-i);
            var destination=Vector3.Lerp(shots[i],shots[i+1],fraction);var target=Vector3.Lerp(lookTargets[i],lookTargets[i+1],fraction);
            float enter=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/1.2f));camera.transform.position=Vector3.Lerp(cameraPosition,destination,enter);camera.transform.rotation=Quaternion.Slerp(cameraRotation,Quaternion.LookRotation(target-camera.transform.position),enter);camera.fieldOfView=Mathf.Lerp(fov,52,enter);
            handle.localRotation=Quaternion.Slerp(leverRest,leverRest*Quaternion.Euler(-55,0,0),Mathf.Clamp01(elapsed/.7f));yield return null;
        }
        Restore();CompletedCount++;
    }
    void Restore()
    {
        if(!IsPlaying)return;
        if(camera!=null){camera.transform.SetPositionAndRotation(cameraPosition,cameraRotation);camera.fieldOfView=fov;if(follow!=null)follow.enabled=followEnabled;if(collision!=null)collision.enabled=collisionEnabled;}
        if(player!=null)player.enabled=playerEnabled;
        if(handle!=null)handle.localRotation=leverRest;
        if(bars!=null)bars.SetActive(false);IsPlaying=false;
    }
    void OnDisable(){StopAllCoroutines();Restore();}
    void OnDestroy(){if(canvas!=null)Destroy(canvas);}
}
