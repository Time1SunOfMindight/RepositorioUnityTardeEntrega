using System.Linq;
using UnityEngine;
using UnityEngine.UI;

internal sealed class SettingsGoldStyle : MonoBehaviour
{
    internal static readonly Color Gold = new Color32(239, 187, 62, 255);
    static readonly Color ButtonSurface = new Color(.09f, .065f, .035f, .24f);
    static readonly Color Selected = new Color32(93, 63, 19, 178);
    Image screenShade;
    static readonly Vector2 PanelSize = new Vector2(1100, 864);

    internal static (Slider slider, Text value) Install(GameObject panel, Image preview)
    {
        var style = panel.AddComponent<SettingsGoldStyle>();
        var root = (RectTransform)panel.transform;
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, .5f);
        root.sizeDelta = PanelSize;
        root.anchoredPosition = Vector2.zero;
        var background = panel.GetComponent<Image>();
        background.sprite = null;
        background.material = null;
        background.color = new Color(.024f, .022f, .028f, .97f);
        background.raycastTarget = false;
        background.enabled = true;
        style.screenShade = ImageChild((RectTransform)root.parent, "Fundo das configurações", new Color(0, 0, 0, .42f));
        style.screenShade.raycastTarget = true;
        style.screenShade.transform.SetSiblingIndex(root.GetSiblingIndex());
        style.screenShade.gameObject.SetActive(panel.activeInHierarchy);
        Frame(root, 4);

        var texts = panel.GetComponentsInChildren<Text>(true);
        PlaceLabel(texts, "Título configurações", "CONFIGURAÇÕES", 352, 63, 1010);
        var effectsLabel = CreateText(root, "Efeitos sonoros");
        var effectsValue = CreateText(root, "Volume dos efeitos");
        PlaceLabel(texts, "Áudio", "Música", 268, 28, 370);
        PlaceLabel(new[] { effectsLabel }, effectsLabel.name, "Efeitos sonoros", 268, 28, 370);
        effectsLabel.rectTransform.anchoredPosition += new Vector2(535, 0);
        PlaceLabel(texts, "Brilho", "Brilho", 186, 28);
        PlaceLabel(texts, "Daltonismo", "Daltonismo / Filtro Global", 96, 28);
        PlaceLabel(texts, "Intensidade", "Intensidade do filtro", -18, 26);
        PlaceLabel(texts, "Modo atual", null, -101, 25, 625);
        PlaceLabel(texts, "Tamanho do texto  /  acessibilidade", "Tamanho de texto / Acessibilidade", -171, 28);
        PlaceLabel(texts, "Valor sensibilidade", null, -293, 26);
        PlaceValue(texts, "Valor áudio", 268, -80);
        PlaceValue(new[] { effectsValue }, effectsValue.name, 268);
        PlaceValue(texts, "Valor brilho", 186);
        PlaceValue(texts, "Valor filtro", -18);

        var buttons = panel.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < GamePreferences.ModeNames.Length; i++)
            PlaceButton(buttons.First(b => b.name == GamePreferences.ModeNames[i]), -378 + 252 * i, 42, 234, 48);
        var sizes = buttons.Where(b => b.name.StartsWith("Fonte / ")).ToArray();
        int selectedSize = GamePreferences.Instance ? GamePreferences.Instance.TextSize : 0;
        for (int i = 0; i < sizes.Length; i++)
        {
            PlaceButton(sizes[i], -340 + 340 * i, -222, 314, 48);
            SetSelected(sizes[i], i == selectedSize);
        }
        PlaceButton(buttons.First(b => b.name == "Voltar"), -358, -388, 292, 48);
        PlaceButton(buttons.First(b => b.name == "Restaurar padrão"), 358, -388, 292, 48);

        var sliders = panel.GetComponentsInChildren<Slider>(true);
        var musicSlider = sliders.First(s => s.name == "Volume");
        var effectsSlider = Instantiate(musicSlider, root, false);
        effectsSlider.name = "Volume dos efeitos sonoros";
        effectsSlider.onValueChanged = new Slider.SliderEvent();
        PlaceSlider(musicSlider, 235, -267.5f, 475);
        PlaceSlider(effectsSlider, 235, 267.5f, 475);
        PlaceSlider(sliders.First(s => s.name == "Brilho"), 153);
        PlaceSlider(sliders.First(s => s.name == "Intensidade do filtro"), -51);
        PlaceSlider(sliders.First(s => s.name == "Sensibilidade da câmera"), -328);
        InstallPreview(root, preview);

        foreach (var text in panel.GetComponentsInChildren<Text>(true))
        {
            text.color = Color.white;
            GameTypography.Apply(text);
            if (!text.TryGetComponent<AccessibleTextSize>(out _))
            {
                int baseSize = text.fontSize;
                text.gameObject.AddComponent<AccessibleTextSize>().SetBaseSize(baseSize);
            }

            var readableFont = text.name == "Título configurações" ? GameTypography.Title : GameTypography.Body;
            if (text.TryGetComponent<CrispCanvasText>(out var display))
                display.UseFont(readableFont);
            else if (text.enabled)
                text.gameObject.AddComponent<CrispCanvasText>().Bind(text, readableFont);
        }
        style.FitCanvas();
        return (effectsSlider, effectsValue);
    }

    internal static void SetSelected(Button button, bool selected)
    {
        var surface = button.transform.Find("Área do botão");
        if (surface != null)
            surface.GetComponent<Image>().color = selected ? Selected : ButtonSurface;
    }

    void OnEnable()
    {
        if (screenShade) screenShade.gameObject.SetActive(true);
        FitCanvas();
    }
    void OnDisable() { if (screenShade) screenShade.gameObject.SetActive(false); }
    void OnDestroy() { if (screenShade) Destroy(screenShade.gameObject); }
    void OnRectTransformDimensionsChange() => FitCanvas();

    void FitCanvas()
    {
        var canvas = GetComponentInParent<Canvas>(true);
        if (canvas == null)
            return;
        var available = Vector2.Scale(((RectTransform)canvas.transform).rect.size, new Vector2(.84f, .86f));
        if (available.x < 1f || available.y < 1f) return;
        float scale = Mathf.Min(1f, available.x / PanelSize.x, available.y / PanelSize.y);
        transform.localScale = Vector3.one * Mathf.Max(.01f, scale);
    }

    static void PlaceLabel(Text[] texts, string name, string value, float y, int size, float width = 1010)
    {
        var label = texts.First(t => t.name == name);
        if (value != null)
            label.text = value;
        if (name != "Título configurações" && name != "Modo atual")
            label.name = "Subtítulo " + name;
        label.alignment = TextAnchor.MiddleLeft;
        label.fontSize = size;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        Rect(label.rectTransform, -505 + width / 2, y, width, name == "Título configurações" ? 90 : 48);
        if (label.TryGetComponent<AccessibleTextSize>(out var scaler))
            scaler.SetBaseSize(size);
    }

    internal static Text CreateText(Transform parent, string name)
    {
        var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = GameTypography.Body;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    static void PlaceValue(Text[] texts, string name, float y, float x = 455)
    {
        var label = texts.First(t => t.name == name);
        label.gameObject.SetActive(true);
        if (!label.TryGetComponent<CrispCanvasText>(out _)) label.enabled = true;
        label.alignment = TextAnchor.MiddleRight;
        label.fontSize = 26;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        Rect(label.rectTransform, x, y, 100, 40);
        if (label.TryGetComponent<AccessibleTextSize>(out var scaler))
            scaler.SetBaseSize(26);
    }

    internal static void PlaceButton(Button button, float x, float y, float width, float height)
    {
        var rect = (RectTransform)button.transform;
        Rect(rect, x, y, width, height);
        if (rect.Find("Área do botão") != null) return;
        foreach (var image in button.GetComponentsInChildren<Image>(true))
            image.enabled = false;
        if (button.TryGetComponent<Outline>(out var outline))
            outline.enabled = false;

        // A transparent hit area retains pointer and keyboard navigation.
        var surface = ImageChild(rect, "Área do botão", ButtonSurface);
        surface.rectTransform.SetAsFirstSibling();
        surface.raycastTarget = true;
        var frame = Frame(rect, 2);
        frame.transform.SetSiblingIndex(1);
        button.transition = Selectable.Transition.ColorTint;
        // The frame receives hover/focus tint while the hit area shows the chosen option.
        button.targetGraphic = frame;
        var colors = ColorBlock.defaultColorBlock;
        colors.highlightedColor = colors.selectedColor = new Color(1f, .95f, .67f);
        colors.pressedColor = new Color(.78f, .65f, .42f);
        colors.fadeDuration = .10f;
        button.colors = colors;

        var label = button.GetComponentInChildren<Text>(true);
        label.fontSize = 26;
        if (label.TryGetComponent<AccessibleTextSize>(out var scaler))
            scaler.SetBaseSize(26);
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        Rect(label.rectTransform, 0, 0, width - 12, height);
    }

    internal static void AddSun(Button button)
    {
        // The settings control is intentionally text-only.  Remove an icon that
        // may have been created by an older menu session without moving its label.
        var oldIcon = button.transform.Find("Sol dourado");
        if (oldIcon != null)
            Destroy(oldIcon.gameObject);
    }

    static void PlaceSlider(Slider slider, float y, float x = 0, float width = 1010)
    {
        Rect((RectTransform)slider.transform, x, y, width, 34);
        var track = (RectTransform)slider.transform.Find("Trilho");
        Rect(track, 0, 0, width, 13);
        track.GetComponent<Image>().color = new Color(.08f, .045f, .015f, .45f);
        Frame(track, 2);
        ((RectTransform)slider.fillRect.parent).sizeDelta = new Vector2(width - 8, 7);
        ((RectTransform)slider.handleRect.parent).sizeDelta = new Vector2(width - 8, 34);
        slider.fillRect.GetComponent<Image>().color = Gold;
        WhiteStarSliderHandle.Apply(slider);
        slider.handleRect.GetComponent<Image>().sprite = PlayerStatusHUD.SunIcon;
        slider.handleRect.GetComponent<Image>().color = Color.white;
        var edge = slider.handleRect.gameObject.AddComponent<Outline>();
        edge.effectColor = new Color(.22f, .11f, .025f);
        edge.effectDistance = new Vector2(1.5f, -1.5f);
    }

    static void InstallPreview(RectTransform root, Image preview)
    {
        Rect(preview.rectTransform, 242, -101, 115, 38);
        Frame(preview.rectTransform, 2);
        var go = new GameObject("Prévia", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(root, false);
        var label = new GameObject("Texto", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(go.transform, false);
        label.text = "Prévia";
        label.font = GameTypography.Subtitle;
        label.alignment = TextAnchor.MiddleCenter;
        var button = go.GetComponent<Button>();
        PlaceButton(button, 428, -101, 154, 40);
        button.onClick.AddListener(() => preview.gameObject.SetActive(!preview.gameObject.activeSelf));
    }

    static void Rect(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, y);
    }

    static Image ImageChild(RectTransform parent, string name, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.rectTransform.anchorMin = Vector2.zero;
        image.rectTransform.anchorMax = Vector2.one;
        image.rectTransform.sizeDelta = Vector2.zero;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static SettingsGoldFrame Frame(RectTransform parent, float thickness)
    {
        var frame = new GameObject("Moldura dourada", typeof(RectTransform), typeof(SettingsGoldFrame)).GetComponent<SettingsGoldFrame>();
        frame.transform.SetParent(parent, false);
        frame.rectTransform.anchorMin = Vector2.zero;
        frame.rectTransform.anchorMax = Vector2.one;
        frame.rectTransform.sizeDelta = Vector2.zero;
        frame.raycastTarget = false;
        frame.Thickness = thickness;
        return frame;
    }
}


