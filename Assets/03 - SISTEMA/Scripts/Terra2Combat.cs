using UnityEngine;
using UnityEngine.UI;

// The component name preserves existing scene and enemy references; it only handles survival.
public sealed class Terra2Combat : MonoBehaviour
{
    public int health=3;
    public int HitsTaken {get;private set;}
    float nextHit;
    Text hud;
    Terra2Dodge dodge;
    void Start()
    {
        dodge=GetComponent<Terra2Dodge>();
        var root=new GameObject("Vida e esquiva / Terra 2",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;root.GetComponent<Canvas>().sortingOrder=50;
        var scale=root.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1600,900);scale.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var label=new GameObject("Vida e esquiva",typeof(RectTransform),typeof(Text));label.transform.SetParent(root.transform,false);var r=label.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(65,-116);r.sizeDelta=new Vector2(650,100);
        hud=label.GetComponent<Text>();hud.font=GameTypography.Subtitle;hud.fontSize=18;hud.color=Color.white;hud.raycastTarget=false;var shadow=label.AddComponent<Shadow>();shadow.effectColor=Color.black;shadow.effectDistance=new Vector2(2,-2);
    }
    void Update(){if(hud!=null)hud.text="Q / botão direito · Esquiva "+(dodge==null||dodge.CooldownRemaining<=0?"pronta":dodge.CooldownRemaining.ToString("F1")+"s");}
    public void TakeHit() => ApplyHit(false);

    public void TakeNonLethalHit() => ApplyHit(true);

    void ApplyHit(bool nonLethal)
    {
        if (nonLethal && health <= 1) return;
        if(Time.timeScale==0||(dodge!=null&&dodge.IsInvulnerable)||Time.time<nextHit)return;nextHit=Time.time+1.2f;HitsTaken++;health--;
        if (PlayerStatusHUD.Instance) PlayerStatusHUD.Instance.PulseDamage();
        if(health<=0){var safety=GetComponent<Terra2Safety>();var cc=GetComponent<CharacterController>();cc.enabled=false;transform.position=safety.spawn;cc.enabled=true;health=3;nextHit=Time.time+2;}
    }
}

