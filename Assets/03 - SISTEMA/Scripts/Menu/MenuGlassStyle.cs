using UnityEngine;
using UnityEngine.UI;

public static class MenuGlassStyle
{
    public static void Apply(MainMenuController menu)
    {
        Style(menu.startButton);
        Style(menu.settingsButton);
        if(menu.startButton!=null) menu.startButton.GetComponent<RectTransform>().sizeDelta=new Vector2(480,78);
        if(menu.settingsButton!=null) menu.settingsButton.GetComponent<RectTransform>().sizeDelta=new Vector2(480,78);
    }
    public static void Style(Button button)
    {
        if(button==null) return;
        var glass=button.GetComponentInChildren<GlassButtonImage>(true);
        if(glass==null)
        {
            var old=button.GetComponent<Image>();
            if(Application.isPlaying)
            {
                if(old!=null) old.enabled=false;
                var surface=new GameObject("Vidro",typeof(RectTransform),typeof(GlassButtonImage)); surface.transform.SetParent(button.transform,false); surface.transform.SetAsFirstSibling();
                var rect=surface.GetComponent<RectTransform>(); rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one; rect.sizeDelta=Vector2.zero;
                glass=surface.GetComponent<GlassButtonImage>();
            }
            else { if(old!=null) Object.DestroyImmediate(old); glass=button.gameObject.AddComponent<GlassButtonImage>(); }
        }
        glass.color=Color.white; glass.raycastTarget=true; button.targetGraphic=glass;
        var colors=button.colors;
        colors.normalColor=Color.white; colors.highlightedColor=new Color(1.16f,1.12f,1.25f,1); colors.selectedColor=colors.highlightedColor;
        colors.pressedColor=new Color(.78f,.73f,.94f,1); colors.disabledColor=new Color(1,1,1,.45f); colors.fadeDuration=.15f;
        button.colors=colors;
        foreach(var text in button.GetComponentsInChildren<Text>(true)) { text.color=Color.white; GameTypography.Apply(text); }
    }
}
