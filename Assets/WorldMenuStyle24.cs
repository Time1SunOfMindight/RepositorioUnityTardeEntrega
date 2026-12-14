using UnityEngine;
using UnityEngine.UI;
public static class WorldMenuStyle24
{
 public static void Apply(MainMenuController menu){if(!menu||!menu.mainPanel||!menu.atmosphere||!menu.atmosphere.screen)return;if(IsArtwork(menu.atmosphere.stillBackground)){ ApplyArtwork(menu); return; }var canvas=menu.mainPanel.GetComponentInParent<Canvas>();if(!canvas)return;canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;var scaler=canvas.GetComponent<CanvasScaler>();scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;scaler.matchWidthOrHeight=.5f;Vector2 size=((RectTransform)canvas.transform).rect.size;float fit=Mathf.Min(1f,size.x/1100f,size.y/900f);var image=menu.atmosphere.screen.rectTransform;float artExpected=Mathf.Min(size.x*.92f/1600f,size.y*.72f/800f);float buttonY=Mathf.Max(-size.y*.42f,size.y*.095f-400*artExpected-90*fit);var firstRect=(RectTransform)menu.startButton.transform;if(image.sizeDelta==new Vector2(1600,800)*artExpected && firstRect.anchorMin==new Vector2(.5f,.5f) && firstRect.anchoredPosition==new Vector2(-205*fit,buttonY))return;image.anchorMin=image.anchorMax=image.pivot=new Vector2(.5f,.5f);float art=Mathf.Min(size.x*.92f/1600f,size.y*.72f/800f);image.sizeDelta=new Vector2(1600,800)*art;image.anchoredPosition=new Vector2(0,size.y*.095f);image.localScale=Vector3.one;
 foreach(var button in new[]{menu.startButton,menu.settingsButton}){bool first=button==menu.startButton;var r=(RectTransform)button.transform;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.localScale=Vector3.one;SettingsGoldStyle.PlaceButton(button,(first?-205:205)*fit,buttonY,370*fit,60*fit);foreach(var g in button.GetComponentsInChildren<Graphic>(true)){bool modern=g.name=="Área do botão"||g.name=="Moldura dourada";if(g is Text||g is TMPro.TMP_Text)continue;g.enabled=modern;}var frame=button.transform.Find("Moldura dourada");if(frame){if(!frame.GetComponent<CanvasRenderer>())frame.gameObject.AddComponent<CanvasRenderer>();frame.GetComponent<Graphic>().enabled=true;button.targetGraphic=frame.GetComponent<Graphic>();var colors=ColorBlock.defaultColorBlock;colors.normalColor=Color.white;colors.highlightedColor=colors.selectedColor=new Color(1,.95f,.67f);colors.pressedColor=new Color(.78f,.65f,.42f);button.colors=colors;frame.GetComponent<Graphic>().color=Color.white;frame.GetComponent<Graphic>().canvasRenderer.SetColor(Color.white);frame.GetComponent<Graphic>().SetAllDirty();}var text=button.GetComponentInChildren<Text>(true);if(text){text.font=GameTypography.Subtitle;text.fontSize=Mathf.RoundToInt(26*fit);text.color=Color.white;text.resizeTextForBestFit=false;text.rectTransform.sizeDelta=new Vector2(350,60)*fit;if(text.TryGetComponent<AccessibleTextSize>(out var access))access.SetBaseSize(Mathf.RoundToInt(26*fit));}foreach(var shadow in button.GetComponentsInChildren<Shadow>(true))shadow.enabled=false;}
 }

    const string ArtworkHitArea = "Realce do botão na arte";

    public static bool IsArtwork(Texture texture) => texture && texture.name == "SunOfMidnightMenu";

    internal static bool UsesArtwork(MainMenuController menu) =>
        menu && menu.atmosphere && IsArtwork(menu.atmosphere.stillBackground);

    internal static bool IsArtworkButton(MainMenuController menu, Button button) =>
        UsesArtwork(menu) && button && (button == menu.startButton || button == menu.settingsButton);

    internal static bool HasArtworkHitArea(Button button) =>
        button && button.transform.Find(ArtworkHitArea) != null;

    static void ApplyArtwork(MainMenuController menu)
    {
        var panel = (RectTransform)menu.mainPanel.transform;
        var canvas = panel.GetComponentInParent<Canvas>();
        if (!canvas) return;

        var canvasRect = (RectTransform)canvas.transform;
        var screen = menu.atmosphere.screen;
        screen.enabled = menu.mainPanel.activeSelf;
        Hide(canvasRect.Find("Rodapé"));
        Hide(canvasRect.Find("Linha superior"));
        var artRect = screen.rectTransform;
        float fit = Mathf.Min(canvasRect.rect.width / 1600f, canvasRect.rect.height / 900f);
        Vector2 artSize = new Vector2(1600, 900) * fit;
        if (HasArtworkHitArea(menu.startButton) && HasArtworkHitArea(menu.settingsButton)
            && artRect.sizeDelta == artSize) return;

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.worldCamera = null;
        var backdrop = canvasRect.Find("Fundo preto eclipse 24");
        if (!backdrop)
        {
            var black = new GameObject("Fundo preto eclipse 24", typeof(RectTransform), typeof(Image));
            Stretch((RectTransform)black.transform, canvasRect);
            backdrop = black.transform;
        }
        backdrop.SetAsFirstSibling();
        var background = backdrop.GetComponent<Image>();
        background.color = Color.black;
        background.raycastTarget = false;

        screen.material = null;
        screen.color = Color.white;
        screen.uvRect = new Rect(0, 0, 1, 1);
        artRect.anchorMin = artRect.anchorMax = artRect.pivot = Vector2.one * .5f;
        artRect.sizeDelta = artSize;
        artRect.anchoredPosition = Vector2.zero;
        artRect.localScale = Vector3.one;

        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = panel.offsetMax = Vector2.zero;
        foreach (Transform child in panel)
            if (child != menu.startButton.transform && child != menu.settingsButton.transform)
                child.gameObject.SetActive(false);
        MatchArtworkButton(menu.startButton, -90, fit);
        MatchArtworkButton(menu.settingsButton, -265, fit);
    }

    static void MatchArtworkButton(Button button, float y, float fit)
    {
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
        rect.anchoredPosition = new Vector2(0, y * fit);
        rect.sizeDelta = new Vector2(230, 120) * fit;
        rect.localScale = Vector3.one;
        if (HasArtworkHitArea(button)) return;

        foreach (var graphic in button.GetComponentsInChildren<Graphic>(true))
            graphic.enabled = false;

        var target = new GameObject(ArtworkHitArea, typeof(RectTransform), typeof(Image));
        Stretch((RectTransform)target.transform, rect);
        var image = target.GetComponent<Image>();
        image.canvasRenderer.cullTransparentMesh = false;
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.colors = new ColorBlock
        {
            normalColor = new Color(1, 1, 1, 0),
            highlightedColor = new Color(1, .83f, .43f, .24f),
            pressedColor = new Color(1, .70f, .23f, .4f),
            selectedColor = new Color(1, .85f, .47f, .15f),
            disabledColor = new Color(0, 0, 0, .45f),
            colorMultiplier = 1,
            fadeDuration = .15f
        };
    }

    static void Hide(Transform element)
    {
        if (element && element.gameObject.activeSelf) element.gameObject.SetActive(false);
    }

    static void Stretch(RectTransform child, RectTransform parent)
    {
        child.SetParent(parent, false);
        child.anchorMin = Vector2.zero;
        child.anchorMax = Vector2.one;
        child.offsetMin = child.offsetMax = Vector2.zero;
    }
}
