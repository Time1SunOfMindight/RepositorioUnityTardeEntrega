using UnityEngine;
using UnityEngine.UI;

internal static class MenuInitialPolish
{
    internal static void Apply(GameObject panel, Button start, Button settings)
    {
        if (panel == null || panel.transform.Find("Placa dourada discreta") != null) return;
        var card = new GameObject("Placa dourada discreta", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(panel.transform, false); card.transform.SetAsFirstSibling();
        var rect = card.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(650, 435); rect.anchoredPosition = new Vector2(0,-10);
        card.GetComponent<Image>().raycastTarget=false;
        card.GetComponent<Image>().color = new Color(.025f,.018f,.012f,.60f);
        var border=new GameObject("Moldura",typeof(RectTransform),typeof(SettingsGoldFrame));border.transform.SetParent(card.transform,false);
        var borderRect=border.GetComponent<RectTransform>();borderRect.anchorMin=Vector2.zero;borderRect.anchorMax=Vector2.one;borderRect.offsetMin=borderRect.offsetMax=Vector2.zero;
        var frame = border.GetComponent<SettingsGoldFrame>();frame.raycastTarget=false; frame.Thickness = 1.4f; frame.color = new Color(1f,.77f,.30f,.42f);
        foreach (var button in new[] { start, settings })
            if (button != null) button.transform.SetAsLastSibling();
    }
}
