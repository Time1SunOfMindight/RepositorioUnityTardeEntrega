using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class AccessibleTextSize : MonoBehaviour
{
    Text legacy;
    TextMeshProUGUI tmp;
    float original;
    float min, max;
    bool initialized;
    VerticalWrapMode originalOverflow;
    void Awake(){Initialize();}
    void Initialize()
    {
        if(initialized)return;
        legacy=GetComponent<Text>(); tmp=GetComponent<TextMeshProUGUI>();
        if(legacy!=null){original=legacy.fontSize;min=legacy.resizeTextMinSize;max=legacy.resizeTextMaxSize;originalOverflow=legacy.verticalOverflow;}
        else if(tmp!=null){original=tmp.fontSize;min=tmp.fontSizeMin;max=tmp.fontSizeMax;}
        initialized=true;
    }
    void OnEnable(){Apply();}
    internal void SetBaseSize(int size)
    {
        Initialize();
        original = size;
        Apply();
    }
    public void Apply()
    {
        Initialize();
        float scale=GamePreferences.TextMultiplier;
        if(legacy!=null){legacy.fontSize=Mathf.RoundToInt(original*scale);legacy.resizeTextMinSize=Mathf.RoundToInt(min*scale);legacy.resizeTextMaxSize=Mathf.RoundToInt(max*scale);legacy.verticalOverflow=scale>1||IsInSettings(legacy.transform)?VerticalWrapMode.Overflow:originalOverflow;}
        if(tmp!=null){tmp.fontSize=original*scale;tmp.fontSizeMin=min*scale;tmp.fontSizeMax=max*scale;}
    }
    static bool IsInSettings(Transform label) => label.GetComponentInParent<SettingsGoldStyle>(true) != null;

    internal static void RefreshSizes()
    {
        foreach (var scaler in Object.FindObjectsByType<AccessibleTextSize>(FindObjectsInactive.Include))
        {
            scaler.Apply();
            if (scaler.TryGetComponent<CrispCanvasText>(out var display)) display.Sync();
        }
    }

    public static void Refresh()
    {
        foreach(var t in Object.FindObjectsByType<Text>(FindObjectsInactive.Include))
        {
            GameTypography.Apply(t);
            if(t.name=="Título"&&t.transform.parent!=null&&t.transform.parent.name=="Menu principal")continue;
            var scaler=t.GetComponent<AccessibleTextSize>();if(scaler==null)scaler=t.gameObject.AddComponent<AccessibleTextSize>();scaler.Apply();
            if (CrispCanvasText.UsesGameCanvas(t) && !t.TryGetComponent<CrispCanvasText>(out _))
                t.gameObject.AddComponent<CrispCanvasText>().Bind(t);
        }
        foreach (var text in Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include))
            GameTypography.Apply(text);

        foreach (var text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
        {
            if (text.name == CrispCanvasText.VisualName) continue;
            GameTypography.Apply(text);
            if (!(text is TextMeshProUGUI t))
                continue;
            var scaler=t.GetComponent<AccessibleTextSize>();
            if(scaler==null)scaler=t.gameObject.AddComponent<AccessibleTextSize>();
            scaler.Apply();
        }
    }
}


// Keeps existing Text references, layout and interaction while rendering with an SDF font.
internal sealed class CrispCanvasText : MonoBehaviour
{
    internal const string VisualName = "Texto nítido";
    Text source;
    TextMeshProUGUI visual;
    Font fontOverride;

    internal static bool UsesGameCanvas(Text text)
    {
        var canvas = text.GetComponentInParent<Canvas>(true);
        if (!canvas || !text.enabled || text.GetComponentInParent<InputField>(true)) return false;
        string name = canvas.rootCanvas.name;
        return name == "Menu da fase" || name == "Menu Canvas" ||
               name == "Barras - vida e paciencia" || name == "Puzzle / interface" ||
               name.Contains("Terra 2") || name.StartsWith("Campo de neutralização") ||
               name.StartsWith("Alavanca / legenda") || name == "Passagem liberada";
    }

    internal void UseFont(Font font)
    {
        fontOverride = font;
        Sync();
    }

    internal void Bind(Text text, Font font = null)
    {
        source = text;
        fontOverride = font;
        if (!GameTypography.FontSdf(fontOverride ? fontOverride : text.font)) return;

        var child = new GameObject(VisualName, typeof(RectTransform), typeof(TextMeshProUGUI));
        child.transform.SetParent(transform, false);
        var rect = (RectTransform)child.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        visual = child.GetComponent<TextMeshProUGUI>();
        visual.raycastTarget = false;
        visual.extraPadding = true;
        source.enabled = false;
        LateUpdate();
    }

    void LateUpdate() => Sync();

    internal void Sync()
    {
        if (!visual || !source) return;
        var font = GameTypography.FontSdf(fontOverride ? fontOverride : source.font);
        if (font && visual.font != font) visual.font = font;
        if (visual.text != source.text) visual.text = source.text;
        if (visual.color != source.color) visual.color = source.color;
        visual.fontSize = source.fontSize;
        visual.enableAutoSizing = !fontOverride && source.resizeTextForBestFit;
        visual.fontSizeMin = source.resizeTextMinSize;
        visual.fontSizeMax = source.resizeTextMaxSize;
        visual.textWrappingMode = source.horizontalOverflow == HorizontalWrapMode.Wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        visual.overflowMode = source.verticalOverflow == VerticalWrapMode.Truncate ? TextOverflowModes.Truncate : TextOverflowModes.Overflow;
        visual.richText = source.supportRichText;
        visual.fontStyle = source.fontStyle switch
        {
            FontStyle.Bold => FontStyles.Bold,
            FontStyle.Italic => FontStyles.Italic,
            FontStyle.BoldAndItalic => FontStyles.Bold | FontStyles.Italic,
            _ => FontStyles.Normal
        };
        visual.alignment = source.alignment switch
        {
            TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft,
            TextAnchor.UpperCenter => TextAlignmentOptions.Top,
            TextAnchor.UpperRight => TextAlignmentOptions.TopRight,
            TextAnchor.MiddleLeft => TextAlignmentOptions.Left,
            TextAnchor.MiddleCenter => TextAlignmentOptions.Center,
            TextAnchor.MiddleRight => TextAlignmentOptions.Right,
            TextAnchor.LowerLeft => TextAlignmentOptions.BottomLeft,
            TextAnchor.LowerCenter => TextAlignmentOptions.Bottom,
            _ => TextAlignmentOptions.BottomRight
        };
    }
}
