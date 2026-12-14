using UnityEngine;
using UnityEngine.UI;

public sealed class LobbyNarration55 : MonoBehaviour
{
    const string ClipPath = "Audio/NarracaoIntroducao";
    const float SubtitleEnd = 61.0f;
    static readonly (float start, float end, string text)[] Cues =
    {
        (1.34f, 5.62f, "Em Lactarys, o maior reino do universo,\ngoverna o grande rei Sol,"),
        (5.96f, 10.52f, "responsável por fornecer calor, energia e vida\naos seus oito pequenos reinados."),
        (11.69f, 16.77f, "Sob leis rigorosas, a principal regra determina\nque nenhum astro, nem mesmo o rei,"),
        (16.78f, 19.46f, "pode abandonar sua órbita ou suas funções,"),
        (19.49f, 21.72f, "pois isso colocaria todo o reino em perigo."),
        (23.15f, 25.59f, "Durante a tão aguardada Noite do Eclipse,"),
        (25.60f, 29.08f, "quando os astros se alinham para celebrar\no amor entre o Sol e a Lua,"),
        (29.09f, 30.75f, "algo inesperado acontece:"),
        (31.07f, 32.37f, "a Lua desaparece."),
        (32.74f, 35.53f, "Desesperado e temendo que sua amada tenha partido,"),
        (35.54f, 38.23f, "o Sol abandona seu posto para procurá-la,"),
        (38.29f, 40.58f, "quebrando a lei mais importante de Lactarys."),
        (41.30f, 44.30f, "Sua ausência provoca um grande desequilíbrio,"),
        (44.31f, 46.63f, "colocando os reinos e seus habitantes em risco."),
        (47.12f, 51.22f, "Diante do caos, o Sol precisa reconquistar\na confiança dos outros reinos,"),
        (51.32f, 54.32f, "ajudar os mais afetados, encontrar a Lua"),
        (54.33f, 56.98f, "e descobrir os verdadeiros motivos\ndo seu desaparecimento"),
        (56.98f, SubtitleEnd, "para, enfim, recuperar seu lugar e restaurar Lactarys.")
    };

    AudioSource voice;
    Text label;
    GameObject band;
    double dspStart;
    float fallbackStart;
    float duration;
    int displayedCue = -1;

    float Position => voice
        ? (float)(AudioSettings.dspTime - dspStart)
        : Time.unscaledTime - fallbackStart;

    internal float SecondsRemaining => Mathf.Max(0f, duration - Position);
    internal bool HasVoice => voice != null;

    internal static LobbyNarration55 Begin(LobbyOpening opening)
    {
        var root = new GameObject("Narração da introdução", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(opening.transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30001;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var band = new GameObject("Faixa de leitura", typeof(RectTransform), typeof(Image));
        band.transform.SetParent(root.transform, false);
        var bandRect = (RectTransform)band.transform;
        bandRect.anchorMin = new Vector2(.06f, 0f);
        bandRect.anchorMax = new Vector2(.94f, 0f);
        bandRect.anchoredPosition = new Vector2(0f, 136f);
        bandRect.sizeDelta = new Vector2(0f, 112f);
        var background = band.GetComponent<Image>();
        background.color = new Color(.01f, .015f, .02f, .78f);
        background.raycastTarget = false;

        var label = new GameObject("Fala do narrador", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        var rect = label.rectTransform;
        rect.SetParent(bandRect, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(24f, 10f);
        rect.offsetMax = new Vector2(-24f, -10f);
        label.font = GameTypography.Body ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 19;
        label.resizeTextMaxSize = label.fontSize = Mathf.RoundToInt(29 * GamePreferences.TextMultiplier);
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.raycastTarget = false;

        var runner = root.AddComponent<LobbyNarration55>();
        runner.band = band;
        runner.label = label;
        band.SetActive(false);
        runner.StartVoice();
        return runner;
    }

    void StartVoice()
    {
        var clip = Resources.Load<AudioClip>(ClipPath);
        fallbackStart = Time.unscaledTime;
        duration = SubtitleEnd;
        if (!clip || (clip.loadState != AudioDataLoadState.Loaded && !clip.LoadAudioData())) return;

        duration = clip.length;
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.spatialBlend = 0f;
        voice.clip = clip;
        GamePreferences.RouteSoundtrack(voice);
        // Schedule both speech and subtitles against the audio clock.
        dspStart = AudioSettings.dspTime + .1;
        voice.PlayScheduled(dspStart);
    }

    void Update()
    {
        float position = Position;
        int cue = -1;
        for (int i = 0; i < Cues.Length; i++)
        {
            if (position < Cues[i].start) break;
            if (position >= Cues[i].end) continue;
            cue = i;
            break;
        }
        if (cue == displayedCue) return;
        displayedCue = cue;
        if (cue >= 0) label.text = Cues[cue].text;
        band.SetActive(cue >= 0);
    }

    internal void Finish()
    {
        if (voice) voice.Stop();
        gameObject.SetActive(false);
    }
}
