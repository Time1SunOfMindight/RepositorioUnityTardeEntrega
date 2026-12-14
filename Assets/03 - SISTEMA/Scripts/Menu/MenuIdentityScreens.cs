using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;

internal sealed class MenuIdentityScreens : MonoBehaviour
{
    const string ResourcesPath = "MenuIdentidade/";
    const string HitAreaName = "Realce do botão na arte";
    static readonly Vector2 ReferenceSize = new Vector2(1600f, 900f);
    static readonly Vector2[] StarPositions =
    {
        new Vector2(.035f, .20f), new Vector2(.09f, .12f), new Vector2(.12f, .44f),
        new Vector2(.105f, .67f), new Vector2(.20f, .16f), new Vector2(.265f, .216f),
        new Vector2(.375f, .22f), new Vector2(.421f, .153f), new Vector2(.65f, .17f),
        new Vector2(.68f, .51f), new Vector2(.76f, .79f), new Vector2(.86f, .67f),
        new Vector2(.97f, .45f), new Vector2(.94f, .17f)
    };

    RectTransform artwork;
    RawImage picture;
    VideoPlayer player;
    RenderTexture videoTexture;
    VideoClip menuIntro, creditsIntro;
    Texture2D menuFirstFrame, creditsFirstFrame, menuStill, creditsStill, currentStill;
    Image[] stars;
    Button play, settings, credits, back;
    long firstStillFrame;
    float prepareDeadline;

    internal bool ShowingCredits { get; private set; }

    internal static MenuIdentityScreens Install(MainMenuController menu)
    {
        var menuIntro = Resources.Load<VideoClip>(ResourcesPath + "MenuEntrada");
        var creditsIntro = Resources.Load<VideoClip>(ResourcesPath + "CreditosEntrada");
        var menuStill = Resources.Load<Texture2D>(ResourcesPath + "Menu");
        var creditsStill = Resources.Load<Texture2D>(ResourcesPath + "Creditos");
        if (!menuStill || !creditsStill) return null;

        var screens = menu.gameObject.AddComponent<MenuIdentityScreens>();
        screens.menuIntro = menuIntro;
        screens.creditsIntro = creditsIntro;
        screens.menuStill = menuStill;
        screens.creditsStill = creditsStill;
        screens.menuFirstFrame = Resources.Load<Texture2D>(ResourcesPath + "MenuInicial");
        screens.creditsFirstFrame = Resources.Load<Texture2D>(ResourcesPath + "CreditosInicial");
        screens.Build(menu);
        return screens;
    }

    void Build(MainMenuController menu)
    {
        var canvas = menu.mainPanel.GetComponentInParent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.worldCamera = null;
        var canvasRect = (RectTransform)canvas.transform;
        menu.atmosphere.screen.gameObject.SetActive(false);

        var backdrop = new GameObject("Fundo do menu", typeof(RectTransform), typeof(Image));
        var background = (RectTransform)backdrop.transform;
        Place(background, canvasRect, Vector2.zero, Vector2.one);
        background.SetAsFirstSibling();
        backdrop.GetComponent<Image>().color = Color.black;
        backdrop.GetComponent<Image>().raycastTarget = false;

        artwork = new GameObject("Identidade visual do menu", typeof(RectTransform), typeof(AspectRatioFitter))
            .GetComponent<RectTransform>();
        Place(artwork, canvasRect, Vector2.zero, Vector2.one);
        var fit = artwork.GetComponent<AspectRatioFitter>();
        fit.aspectRatio = ReferenceSize.x / ReferenceSize.y;
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

        picture = new GameObject("Arte", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        Place(picture.rectTransform, artwork, Vector2.zero, Vector2.one);
        picture.raycastTarget = false;
        BuildStars();

        play = menu.startButton;
        settings = menu.settingsButton;
        credits = new GameObject("Créditos", typeof(RectTransform), typeof(Button)).GetComponent<Button>();
        back = new GameObject("Voltar dos créditos", typeof(RectTransform), typeof(Button)).GetComponent<Button>();
        SetHitArea(settings, new Vector2(.318f, .382f), new Vector2(.145f, .134f));
        SetHitArea(play, new Vector2(.5f, .382f), new Vector2(.145f, .134f));
        SetHitArea(credits, new Vector2(.682f, .382f), new Vector2(.145f, .134f));
        SetHitArea(back, new Vector2(.5f, .065f), new Vector2(.088f, .083f));

        foreach (Transform child in menu.mainPanel.transform) child.gameObject.SetActive(false);
        if (menu.mainPanel.TryGetComponent<Image>(out var mainBackground)) mainBackground.enabled = false;
        credits.onClick.AddListener(() => ShowCredits(menu));
        back.onClick.AddListener(() => menu.ShowSettings(false));
        SetNavigation(settings, credits, play);
        SetNavigation(play, settings, credits);
        SetNavigation(credits, play, settings);
        SetNavigation(back, back, back);

        videoTexture = new RenderTexture(1920, 1080, 0) { name = "Animação da identidade visual" };
        player = gameObject.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.isLooping = false;
        player.waitForFirstFrame = true;
        player.skipOnDrop = true;
        player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        player.audioOutputMode = VideoAudioOutputMode.None;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = videoTexture;
        player.sendFrameReadyEvents = true;
        player.prepareCompleted += PlayIntro;
        player.frameReady += DisplayFrame;
        player.errorReceived += OnVideoError;
        player.loopPointReached += EndIntro;
    }

    internal void ShowMain()
    {
        if (artwork.gameObject.activeSelf && !ShowingCredits && currentStill == menuStill) return;
        ShowingCredits = false;
        SetButtons(true);
        Enter(menuIntro, menuFirstFrame, menuStill, 1.48);
    }

    internal void Hide()
    {
        ShowingCredits = false;
        artwork.gameObject.SetActive(false);
        player.Stop();
    }

    void ShowCredits(MainMenuController menu)
    {
        ShowingCredits = true;
        menu.mainPanel.SetActive(false);
        SetButtons(false);
        Enter(creditsIntro, creditsFirstFrame, creditsStill, 2.97);
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(back.gameObject);
    }

    void SetButtons(bool showMain)
    {
        settings.gameObject.SetActive(showMain);
        play.gameObject.SetActive(showMain);
        credits.gameObject.SetActive(showMain);
        back.gameObject.SetActive(!showMain);
    }

    void Enter(VideoClip clip, Texture2D firstFrame, Texture2D still, double holdTime)
    {
        player.Stop();
        currentStill = still;
        picture.texture = clip && firstFrame ? firstFrame : still;
        picture.color = Color.white;
        artwork.gameObject.SetActive(true);
        if (!clip) return;

        firstStillFrame = (long)System.Math.Ceiling(holdTime * clip.frameRate);
        prepareDeadline = Time.unscaledTime + 4f;
        player.clip = clip;
        player.Prepare();
    }

    void PlayIntro(VideoPlayer source)
    {
        if (artwork.gameObject.activeInHierarchy) source.Play();
    }

    void DisplayFrame(VideoPlayer source, long frame)
    {
        if (frame >= firstStillFrame)
        {
            EndIntro(source);
            return;
        }

        if (picture.texture != videoTexture)
        {
            prepareDeadline = 0f;
            picture.texture = videoTexture;
            picture.color = Color.white;
        }
    }

    void OnVideoError(VideoPlayer source, string message)
    {
        Debug.LogWarning("A animação do menu não pôde ser reproduzida. " + message, this);
        EndIntro(source);
    }

    void EndIntro(VideoPlayer source)
    {
        prepareDeadline = 0f;
        picture.texture = currentStill;
        picture.color = Color.white;
        source.Stop();
    }

    void BuildStars()
    {
        stars = new Image[StarPositions.Length];
        for (int i = 0; i < stars.Length; i++)
        {
            var star = new GameObject("Brilho de fundo", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            Place(star.rectTransform, artwork, StarPositions[i], StarPositions[i]);
            float size = 2f + i % 3;
            star.rectTransform.sizeDelta = Vector2.one * (size * artwork.rect.height / ReferenceSize.y);
            star.sprite = PlayerStatusHUD.SunIcon;
            star.raycastTarget = false;
            stars[i] = star;
        }
    }

    void Update()
    {
        if (!artwork || !artwork.gameObject.activeInHierarchy) return;
        float time = Time.unscaledTime;
        if (prepareDeadline > 0f && time >= prepareDeadline) EndIntro(player);
        for (int i = 0; i < stars.Length; i++)
        {
            var star = stars[i];
            float glow = .5f + .5f * Mathf.Sin(time * (.85f + .17f * (i % 4)) + i * 2.3f);
            star.color = new Color(.78f, .85f, 1f, Mathf.Lerp(.06f, .45f, glow));
            star.rectTransform.sizeDelta = Vector2.one * ((2f + i % 3) * artwork.rect.height / ReferenceSize.y);
        }
    }

    void SetHitArea(Button button, Vector2 center, Vector2 size)
    {
        Vector2 half = size * .5f;
        Place((RectTransform)button.transform, artwork, center - half, center + half);
        foreach (var graphic in button.GetComponentsInChildren<Graphic>(true)) graphic.enabled = false;
        var hit = new GameObject(HitAreaName, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        Place(hit.rectTransform, (RectTransform)button.transform, Vector2.zero, Vector2.one);
        hit.canvasRenderer.cullTransparentMesh = false;
        button.targetGraphic = hit;
        button.transition = Selectable.Transition.ColorTint;
        var colors = ColorBlock.defaultColorBlock;
        colors.normalColor = Color.clear;
        colors.highlightedColor = new Color(1f, .82f, .37f, .18f);
        colors.selectedColor = new Color(1f, .85f, .50f, .24f);
        colors.pressedColor = new Color(1f, .70f, .25f, .35f);
        colors.disabledColor = new Color(0f, 0f, 0f, .35f);
        button.colors = colors;
    }

    static void SetNavigation(Button button, Button left, Button right)
    {
        button.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnLeft = left,
            selectOnRight = right,
            selectOnUp = left,
            selectOnDown = right
        };
    }

    static void Place(RectTransform rect, RectTransform parent, Vector2 min, Vector2 max)
    {
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    void OnDestroy()
    {
        if (player)
        {
            player.prepareCompleted -= PlayIntro;
            player.frameReady -= DisplayFrame;
            player.errorReceived -= OnVideoError;
            player.loopPointReached -= EndIntro;
            player.Stop();
        }
        if (videoTexture)
        {
            videoTexture.Release();
            Destroy(videoTexture);
        }
    }
}
