using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;

public sealed class MainMenuController : MonoBehaviour
{
    public GameObject mainPanel, settingsPanel;
    public Button startButton, settingsButton, backButton, defaultsButton;
    public Slider audioSlider, brightnessSlider;
    public Slider filterSlider;
    Slider effectsSlider;
    Text effectsValue;
    MenuIdentityScreens identityScreens;
    public Text filterValue;
    public Text audioValue, brightnessValue, modeValue;
    public Button[] modeButtons;
    public Image preview;
    public MenuAtmosphere atmosphere;
    public Button motionButton;
    public Font titleFont;
    static readonly Color Ink = new Color(.035f,.055f,.10f);
    static readonly Color Card = new Color(.07f,.10f,.16f);
    static Color Accent => GamePreferences.UiAccent(GamePreferences.Instance != null ? GamePreferences.Instance.ColorMode : 0);
    Font font;
    bool UsesArtwork => atmosphere && WorldMenuStyle24.IsArtwork(atmosphere.stillBackground);
    void Start()
    {
        MenuInputRouting.Ensure();
        Time.timeScale = 1; Cursor.visible = true; Cursor.lockState = CursorLockMode.None;
        startButton.interactable = true;
        startButton.onClick.RemoveListener(StartGame);startButton.onClick.AddListener(StartGame);
        FontSizeSettings.Install(settingsPanel);
        (effectsSlider, effectsValue) = SettingsGoldStyle.Install(settingsPanel, preview);
        identityScreens = MenuIdentityScreens.Install(this);
        if (!identityScreens && !UsesArtwork)
        {
            StyleMainButton(startButton);
            StyleMainButton(settingsButton);
            SettingsGoldStyle.AddSun(settingsButton);
            MenuInitialPolish.Apply(mainPanel, startButton, settingsButton);
        }
        settingsButton.onClick.AddListener(() => ShowSettings(true));
        backButton.onClick.AddListener(() => ShowSettings(false));
        defaultsButton.onClick.AddListener(() => { GamePreferences.Instance.RestoreDefaults(); Sync(); });
        audioSlider.onValueChanged.AddListener(v => { GamePreferences.Instance.SetMusicVolume(v); SyncLabels(); });
        effectsSlider.onValueChanged.AddListener(v => { GamePreferences.Instance.SetEffectsVolume(v); SyncLabels(); });
        brightnessSlider.onValueChanged.AddListener(v => { GamePreferences.Instance.SetBrightness(v); SyncLabels(); });
        if(filterSlider!=null) filterSlider.onValueChanged.AddListener(v=>{ GamePreferences.Instance.SetFilterStrength(v); SyncLabels(); });
        for (int i = 0; i < modeButtons.Length; i++) { int mode = i; modeButtons[i].onClick.AddListener(() => { GamePreferences.Instance.SetColorMode(mode); Sync(); }); }
        Sync(); ShowSettings(false);
    }
    void OnEnable()
    {
        MenuInputRouting.Ensure();
        if (startButton != null) { startButton.interactable = true;startButton.onClick.RemoveListener(StartGame);startButton.onClick.AddListener(StartGame); }
    }
    void Update()
    {
        if (!identityScreens)
        {
            if (!UsesArtwork) EclipseResponsive24.Update(this);
            WorldMenuStyle24.Apply(this);
        }
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && (settingsPanel.activeSelf || (identityScreens && identityScreens.ShowingCredits))) ShowSettings(false);
        var keyboard = Keyboard.current;
        var events = EventSystem.current;
        if (mainPanel.activeSelf && events && !events.currentSelectedGameObject && keyboard != null
            && (keyboard.tabKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame
                || keyboard.downArrowKey.wasPressedThisFrame))
            events.SetSelectedGameObject(startButton.gameObject);
    }
    public void StartGame()
    {
        if (!Application.CanStreamedLevelBeLoaded(CampaignProgress26.LobbyScene)) { Debug.LogError("A cena Lobby precisa estar habilitada na lista de cenas."); return; }
        startButton.interactable = false;
        LobbyOpening.Prepare(atmosphere != null ? atmosphere.galaxyMusic : null);
        SceneManager.LoadSceneAsync(CampaignProgress26.LobbyScene);
    }
    public void ShowSettings(bool show)
    {
        mainPanel.SetActive(!show); settingsPanel.SetActive(show);
        var canvas = mainPanel.transform.parent;
        var footer = canvas.Find("Rodapé");
        var divider = canvas.Find("Linha superior");
        if (footer != null) footer.gameObject.SetActive(!show && !identityScreens);
        if (divider != null) divider.gameObject.SetActive(!show && !identityScreens);
        if (EventSystem.current)
            EventSystem.current.SetSelectedGameObject(show ? audioSlider.gameObject : null);
        if (show) Sync();
        if (identityScreens)
        {
            if (show) identityScreens.Hide();
            else identityScreens.ShowMain();
            return;
        }
        if (UsesArtwork) WorldMenuStyle24.Apply(this);
        else
        {
            EclipseMenu24.Layout(this);
            EclipseResponsive24.Decorate(this);
        }
    }
    void Sync()
    {
        var p = GamePreferences.Instance;
        audioSlider.SetValueWithoutNotify(p.MusicVolume);
        effectsSlider.SetValueWithoutNotify(p.EffectsVolume);
        brightnessSlider.SetValueWithoutNotify(p.Brightness);
        if(filterSlider!=null) { filterSlider.SetValueWithoutNotify(p.FilterStrength); filterSlider.interactable=p.ColorMode!=0; }
        for (int i = 0; i < modeButtons.Length; i++)
            SettingsGoldStyle.SetSelected(modeButtons[i], i == p.ColorMode);
        SyncLabels();

    }
    static void StyleMainButton(Button button)
    {
        var position = ((RectTransform)button.transform).anchoredPosition;
        SettingsGoldStyle.PlaceButton(button, position.x, position.y, 400, 61);
        var label = button.GetComponentInChildren<Text>(true);
        label.font = GameTypography.Subtitle;
        label.color = Color.white;
    }

    void SyncLabels()
    {
        var p = GamePreferences.Instance;
        audioValue.text = Mathf.RoundToInt(p.MusicVolume * 100) + "%";
        effectsValue.text = Mathf.RoundToInt(p.EffectsVolume * 100) + "%";
        brightnessValue.text = Mathf.RoundToInt(p.Brightness * 100) + "%";
        modeValue.text = "Selecionado: " + GamePreferences.ModeNames[p.ColorMode] + "\nFiltro global persistente em todas as cenas.";
        if(filterValue!=null) filterValue.text=Mathf.RoundToInt(p.FilterStrength*100)+"%";
        // UI preview remains legible even though world postprocessing excludes overlay canvases.
        preview.color = Color.Lerp(new Color(.13f,.21f,.29f), new Color(.53f,.73f,.76f), p.Brightness - .5f);
    }
    public void BuildUI()
    {
        font = GameTypography.Body ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleFont = GameTypography.Title ?? Resources.Load<Font>("Fonts/ROMANUS");
        var canvasGO = new GameObject("Menu Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera=Camera.main; canvas.planeDistance=1;
        var scale = canvasGO.GetComponent<CanvasScaler>(); scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scale.referenceResolution = new Vector2(1600,900); scale.matchWidthOrHeight = 1;
        var videoGO=new GameObject("Fundo galáctico",typeof(RectTransform),typeof(RawImage)); videoGO.transform.SetParent(canvasGO.transform,false);
        var background=videoGO.GetComponent<RectTransform>(); background.anchorMin=Vector2.zero; background.anchorMax=Vector2.one; background.sizeDelta=Vector2.zero;
        atmosphere=gameObject.AddComponent<MenuAtmosphere>(); atmosphere.screen=videoGO.GetComponent<RawImage>(); atmosphere.screen.raycastTarget=false;
        Box("Linha superior", canvasGO.transform, new Vector2(0,350), new Vector2(1320,1), new Color(.65f,.62f,.85f,.25f));
        Label("Rodapé", canvasGO.transform, "ESC para voltar  •  Use o mouse ou Tab e Enter", new Vector2(0,-400), new Vector2(1000,40), 18, new Color(.6f,.68f,.76f));
        mainPanel = Box("Menu principal", canvasGO.transform, Vector2.zero, new Vector2(1200,650), Color.clear).gameObject;
        var heading=Label("Título", mainPanel.transform, "SUN OF MIDNIGHT", new Vector2(0,145), new Vector2(1160,130), 78, Color.white);
        heading.font = titleFont != null ? titleFont : font;
        Label("Subtítulo", mainPanel.transform, "recayd studios", new Vector2(0,60), new Vector2(660,60), 24, new Color(.78f,.80f,.89f));
        startButton = ButtonUI("Iniciar", mainPanel.transform, new Vector2(0,-100), new Vector2(440,72), Accent, Ink);
        settingsButton = ButtonUI("Configurações", mainPanel.transform, new Vector2(0,-200), new Vector2(440,66), Card, Color.white);
        settingsPanel = Box("Configurações", canvasGO.transform, new Vector2(0,-5), new Vector2(1000,750), Card).gameObject;
        Label("Título configurações", settingsPanel.transform, "CONFIGURAÇÕES", new Vector2(0,310), new Vector2(860,60), 42, Color.white, TextAnchor.MiddleLeft);
        Label("Áudio", settingsPanel.transform, "Áudio  /  volume geral", new Vector2(-190,220), new Vector2(480,40), 24, Color.white, TextAnchor.MiddleLeft);
        audioValue = Label("Valor áudio", settingsPanel.transform, "100%", new Vector2(375,220), new Vector2(100,40), 24, Accent);
        audioSlider = SliderUI("Volume", settingsPanel.transform, new Vector2(0,175), 0, 1);
        Label("Brilho", settingsPanel.transform, "Brilho", new Vector2(-190,110), new Vector2(480,40), 24, Color.white, TextAnchor.MiddleLeft);
        brightnessValue = Label("Valor brilho", settingsPanel.transform, "100%", new Vector2(375,110), new Vector2(100,40), 24, Accent);
        brightnessSlider = SliderUI("Brilho", settingsPanel.transform, new Vector2(0,65), .5f, 1.5f);
        Label("Daltonismo", settingsPanel.transform, "Daltonismo  /  filtro global", new Vector2(-150,-20), new Vector2(560,40), 24, Color.white, TextAnchor.MiddleLeft);
        modeButtons = new Button[4];
        for (int i = 0; i < 4; i++)
        {
            modeButtons[i] = ButtonUI(GamePreferences.ModeNames[i], settingsPanel.transform, new Vector2(-318+i*212,-75), new Vector2(200,50), new Color(.16f,.21f,.29f), Color.white, 19);
            var border=modeButtons[i].gameObject.AddComponent<Outline>(); border.effectColor=Color.white; border.effectDistance=new Vector2(3,3); border.enabled=i==0;
        }
        Label("Intensidade",settingsPanel.transform,"Intensidade do filtro",new Vector2(-190,-135),new Vector2(480,35),20,Color.white,TextAnchor.MiddleLeft);
        filterValue=Label("Valor filtro",settingsPanel.transform,"80%",new Vector2(375,-135),new Vector2(100,35),20,Accent);
        filterSlider=SliderUI("Intensidade do filtro",settingsPanel.transform,new Vector2(0,-178),0,1);
        modeValue = Label("Modo atual", settingsPanel.transform, "Selecionado: Desativado\nFiltro global persistente em todas as cenas.", new Vector2(-125,-235), new Vector2(620,60), 17, new Color(.76f,.79f,.87f), TextAnchor.MiddleLeft);
        preview = Box("Prévia de brilho", settingsPanel.transform, new Vector2(345,-240), new Vector2(155,45), Accent).GetComponent<Image>();
        Label("Prévia", preview.transform, "PRÉVIA", Vector2.zero, new Vector2(150,40), 16, Color.white);
        backButton = ButtonUI("Voltar", settingsPanel.transform, new Vector2(-285,-315), new Vector2(285,60), Accent, Ink);
        defaultsButton = ButtonUI("Restaurar padrão", settingsPanel.transform, new Vector2(260,-315), new Vector2(330,60), new Color(.16f,.21f,.29f), Color.white, 20);
        settingsPanel.SetActive(false);
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }
    RectTransform Box(string name, Transform parent, Vector2 position, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent,false);
        var r = go.GetComponent<RectTransform>(); r.sizeDelta = size; r.anchoredPosition = position;
        var img = go.GetComponent<Image>(); img.color = color; img.raycastTarget = false; return r;
    }
    Text Label(string name, Transform parent, string text, Vector2 pos, Vector2 size, int fontSize, Color color, TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        var go = new GameObject(name,typeof(RectTransform),typeof(Text)); go.transform.SetParent(parent,false);
        var r = go.GetComponent<RectTransform>(); r.sizeDelta = size; r.anchoredPosition = pos;
        var t = go.GetComponent<Text>(); t.font = name.StartsWith("Título") && titleFont != null ? titleFont : font; t.text = text; t.fontSize = fontSize; t.color = color; t.alignment = alignment; t.raycastTarget = false; GameTypography.Apply(t); return t;
    }
    Button ButtonUI(string text, Transform parent, Vector2 pos, Vector2 size, Color bg, Color fg, int fontSize = 25)
    {
        var r = Box(text,parent,pos,size,bg); r.GetComponent<Image>().raycastTarget = true;
        var button = r.gameObject.AddComponent<Button>(); button.targetGraphic = r.GetComponent<Image>();
        var colors = button.colors; colors.highlightedColor = new Color(.78f,1, .94f); colors.selectedColor = colors.highlightedColor; colors.pressedColor = new Color(.5f,.75f,.7f); button.colors = colors;
        Label("Texto",r,text,Vector2.zero,size,fontSize,fg); return button;
    }
    Slider SliderUI(string name, Transform parent, Vector2 pos, float min, float max)
    {
        var r = Box(name,parent,pos,new Vector2(850,34), Color.clear);
        var bar = Box("Trilho",r,Vector2.zero,new Vector2(850,8),new Color(.18f,.24f,.32f));
        var fillArea = new GameObject("Área preenchimento",typeof(RectTransform)).GetComponent<RectTransform>(); fillArea.SetParent(r,false); fillArea.sizeDelta = new Vector2(826,8);
        var fill = Box("Preenchimento",fillArea,Vector2.zero,Vector2.zero,Accent);
        fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one;
        var handleArea = new GameObject("Área controle",typeof(RectTransform)).GetComponent<RectTransform>(); handleArea.SetParent(r,false); handleArea.sizeDelta = new Vector2(826,34);
        var handle = Box("Controle",handleArea,Vector2.zero,new Vector2(24,30),Color.white); handle.GetComponent<Image>().raycastTarget = true;
        var slider = r.gameObject.AddComponent<Slider>(); slider.minValue = min; slider.maxValue = max; slider.fillRect = fill; slider.handleRect = handle; slider.targetGraphic = handle.GetComponent<Image>(); slider.value = 1;
        WhiteStarSliderHandle.Apply(slider); bar.GetComponent<Image>().raycastTarget = true; return slider;
    }
}
