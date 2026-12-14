using UnityEngine;
using UnityEngine.UI;
using StarterAssets;

public sealed class Terra2InfectedZone : MonoBehaviour
{
    public GameObject enemyRoot,exitBarrier,corruption; public Terra2Purifier purifier;
    public Terra2Enemy[] enemies;
    public bool Unlocked {get;private set;}
    public bool Cleared {get;private set;}
    public int Remaining {get{int count=0;foreach(var e in enemies)if(e!=null&&e.health>0)count++;return count;}}
    GameObject canvas;
    Text objective;
    ThirdPersonController player;
    void Start()
    {
        player=FindAnyObjectByType<ThirdPersonController>();
        canvas=new GameObject("Objetivo / Terra 2",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;canvas.GetComponent<Canvas>().sortingOrder=50;var s=canvas.GetComponent<CanvasScaler>();s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;s.referenceResolution=new Vector2(1600,900);
        var g=new GameObject("Objetivo",typeof(RectTransform),typeof(Text));g.transform.SetParent(canvas.transform,false);var r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(28,-125);r.sizeDelta=new Vector2(720,90);
        objective=g.GetComponent<Text>();objective.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");objective.fontSize=22;objective.color=Color.white;objective.raycastTarget=false;var shadow=g.AddComponent<Shadow>();shadow.effectColor=Color.black;shadow.effectDistance=new Vector2(2,-2);
    }
    public void Unlock(){Unlocked=true;if(enemyRoot!=null)enemyRoot.SetActive(true);}
    void Update()
    {
        if(Unlocked&&!Cleared&&Remaining==0){Cleared=true;Terra2GateDisintegration.Open(exitBarrier);if(corruption!=null)corruption.SetActive(false);if(player!=null){var safe=player.GetComponent<Terra2Safety>();if(safe!=null)safe.spawn=transform.position+Vector3.up*.12f;}}
        if(objective!=null)objective.text=purifier!=null&&purifier.IsComplete?"PURIFICAÇÃO CONCLUÍDA\nSiga para a plataforma 4.":Cleared?"3 · PURIFICADOR\nVá ao número 3 e ative o equipamento com E.":Unlocked?"2 · ZONA INFECTADA\nAtraia ao círculo. Q no choque azul. Restantes: "+Remaining:"1 · PUZZLE DAS MOLÉCULAS\nSuba até os pilares e use E no separador molecular.";
    }
    void OnDestroy(){if(canvas!=null)Destroy(canvas);}
}
