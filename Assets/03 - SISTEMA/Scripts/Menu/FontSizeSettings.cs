using UnityEngine;
using UnityEngine.UI;

public sealed class FontSizeSettings : MonoBehaviour
{
    Button[] sizes;
    GamePreferences preferences;
    bool listening;
    public static void Install(GameObject panel)
    {
        if(panel==null||panel.GetComponent<FontSizeSettings>()!=null)return;
        var component=panel.AddComponent<FontSizeSettings>();component.Build();
    }
    void Build()
    {
        var rect=GetComponent<RectTransform>();rect.sizeDelta=new Vector2(rect.sizeDelta.x,880);
        foreach(Transform child in transform)
        {
            var r=child as RectTransform;if(r==null)continue;
            if(child.name=="Voltar"||child.name=="Restaurar padrão")r.anchoredPosition=new Vector2(r.anchoredPosition.x,-395);
            else r.anchoredPosition+=new Vector2(0,60);
        }
        var title=Label("Tamanho do texto  /  acessibilidade",new Vector2(0,-228),24);title.alignment=TextAnchor.MiddleLeft;
        sizes=new Button[3];string[] names={"Padrão","Grande","Muito grande"};
        for(int i=0;i<3;i++)
        {
            int choice=i;
            var go=new GameObject("Fonte / "+names[i],typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(transform,false);
            var r=go.GetComponent<RectTransform>();r.sizeDelta=new Vector2(260,52);r.anchoredPosition=new Vector2(-285+i*285,-282);
            var image=go.GetComponent<Image>();image.color=new Color(.16f,.21f,.29f);
            var button=go.GetComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(()=>GamePreferences.Instance.SetTextSize(choice));
            var text=Label(names[i],Vector2.zero,20);text.transform.SetParent(go.transform,false);text.rectTransform.sizeDelta=new Vector2(250,48);
            sizes[i]=button;
        }
        Listen();
        SensitivitySettings.Install(gameObject); Sync();AccessibleTextSize.Refresh();
    }
    Text Label(string value,Vector2 position,int size)
    {
        var go=new GameObject(value,typeof(RectTransform),typeof(Text));go.transform.SetParent(transform,false);
        var r=go.GetComponent<RectTransform>();r.sizeDelta=new Vector2(850,50);r.anchoredPosition=position;
        var t=go.GetComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.text=value;t.fontSize=size;t.color=Color.white;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;return t;
    }
    void Listen(){if(!isActiveAndEnabled||listening)return;preferences=GamePreferences.Instance;if(preferences!=null){preferences.Changed+=Sync;listening=true;}}
    void StopListening(){if(listening&&preferences!=null)preferences.Changed-=Sync;listening=false;}
    void OnEnable(){if(sizes!=null){Listen();Sync();AccessibleTextSize.Refresh();}}
    void OnDisable(){StopListening();}
    void Sync()
    {
        if(this==null||sizes==null||GamePreferences.Instance==null)return;
        for (int i = 0; i < sizes.Length; i++)
            SettingsGoldStyle.SetSelected(sizes[i], i == GamePreferences.Instance.TextSize);
    }
    void OnDestroy(){StopListening();}
}
