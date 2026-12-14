using System.Collections;
using System.Linq;
using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class LobbyOpening : MonoBehaviour
{
    static AudioClip pendingMusic;
    static bool pending;
    static LobbyOpening active;
    public static bool IsActive => active != null;
    public static int LastEndFrame { get; private set; } = -1;

    Camera cameraView;
    SimpleFollowCamera follow;
    ThirdPersonController player;
    Terra2Dodge dodge;
    PlayerInput playerInput;
    StarterAssetsInputs inputs;
    Canvas hud;
    Behaviour brain;
    bool followEnabled, playerEnabled, dodgeEnabled, inputEnabled, hudEnabled, brainEnabled;
    bool cursorLocked, cursorLook, cursorVisible, captured, skip;
    CursorLockMode cursorMode;
    Vector3 gameplayPosition;
    Quaternion gameplayRotation;
    float gameplayFov;
    Vector3 spawnPosition;
    Quaternion spawnRotation;
    CharacterController characterController;
    Animator animator;
    bool colliderEnabled, walking;
    AudioSource music;
    Image fade;
    CanvasGroup captions;
    Text title, subtitle;
    GameObject overlay;
    AudioClip soundtrack;
    LobbyNarration55 narration;
    AudioSource lobbyMusic;
    float lobbyMusicVolume;
    bool musicDucked;
    readonly System.Collections.Generic.Dictionary<Canvas,bool> cinemaCanvases55 = new System.Collections.Generic.Dictionary<Canvas,bool>();

    public static void Prepare(AudioClip musicClip)
    {
        pendingMusic = musicClip;
        pending = true;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession()
    {
        pending = false;
        pendingMusic = null;
        active = null;
        LastEndFrame = -1;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single)
            return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (pending && CampaignProgress26.IsLobby(scene.name))
        {
            var host = new GameObject("Lobby / abertura cinematográfica");
            SceneManager.MoveGameObjectToScene(host, scene);
            var opening = host.AddComponent<LobbyOpening>();
            var musicHost = scene.GetRootGameObjects().FirstOrDefault(root => root.name == "Lobby / Trilha sonora");
            if (musicHost && musicHost.TryGetComponent<AudioSource>(out var lobbySource)
                && lobbySource.isActiveAndEnabled && lobbySource.clip)
                opening.lobbyMusic = lobbySource;
            else
                opening.soundtrack = pendingMusic;
        }
        pending = false;
        pendingMusic = null;
    }

    void Awake()
    {
        active = this;
        BuildOverlay();
    }

    IEnumerator Start()
    {
        // Give the gameplay camera a frame to settle at the spawn point under the black screen.
        yield return null;
        float deadline = Time.realtimeSinceStartup + .8f;
        do
        {
            cameraView = Camera.main;
            follow = cameraView != null ? cameraView.GetComponent<SimpleFollowCamera>() : null;
            player = follow != null && follow.target != null ? follow.target.GetComponentInParent<ThirdPersonController>() : null;
            if(!player)player=FindAnyObjectByType<ThirdPersonController>();if (player != null && player.gameObject.scene == gameObject.scene)
                break;
            yield return null;
        } while (Time.realtimeSinceStartup < deadline);
        if (player == null || player.gameObject.scene != gameObject.scene)
        {
            Destroy(gameObject);
            yield break;
        }

        Capture();
        var origin = player.transform.position;
        var markers = FindObjectsByType<PortalAccessibility>()
            .Where(marker => marker.gameObject.scene == gameObject.scene && marker.target != null).ToArray();
        var center = markers.Length > 0
            ? markers.Aggregate(Vector3.zero, (sum, marker) => sum + marker.transform.position) / markers.Length
            : origin + player.transform.forward * 18f;
        center.y = origin.y + 2f;
        var venus = markers.FirstOrDefault(marker => marker.destination == "Venus");
        var portal = venus != null ? venus.target.position : center + player.transform.forward * 8f;
        portal.y = origin.y + 3f;
        var approach = Vector3.ProjectOnPlane(center - portal, Vector3.up).normalized;
        if (approach.sqrMagnitude < .001f)
            approach = -player.transform.forward;
        var side = Vector3.Cross(Vector3.up, approach);

        if (soundtrack != null)
        {
            music = gameObject.AddComponent<AudioSource>();
            GamePreferences.RouteSoundtrack(music);
            music.clip = soundtrack;
            music.spatialBlend = 0;
            music.volume = 0;
            music.loop = true;
            music.Play();
        }


        if (!skip) yield return WalkFromForest(center);
        if (animator)
        {
            animator.SetFloat("Speed", 0f);
            animator.SetFloat("MotionSpeed", 1f);
        }
        yield return Shot(9f,center+new Vector3(32,24,39),center+new Vector3(20,17,30),center+Vector3.up*3,57f,"SUN OF MIDNIGHT","");
        var destinations=new[]{"Venus","Terra","Jupiter","Marte"};
        foreach(var name in destinations){if(skip)break;var marker=markers.FirstOrDefault(m=>m.destination==name);var focus=marker?marker.target.position:portal;var toward=Vector3.ProjectOnPlane(center-focus,Vector3.up).normalized;var lateral=Vector3.Cross(Vector3.up,toward);yield return Shot(5f,focus+toward*13+lateral*5+Vector3.up*5,focus+toward*8+lateral*2+Vector3.up*3,focus+Vector3.up*2,54f,"","");}
        if (!skip && narration.SecondsRemaining > 0f)
            yield return Shot(narration.SecondsRemaining, origin + new Vector3(-12, 9, -16),
                origin + new Vector3(-7, 5, -10), origin + Vector3.up, 58f, "", "");
        while (!skip && narration.SecondsRemaining > 0f) yield return null;
        narration.Finish();
        captions.alpha = 0;
        float initialFade = fade.color.a;
        for (float t = 0; t < .22f; t += Time.unscaledDeltaTime)
        {
            float progress = Mathf.Clamp01(t / .22f);
            SetFade(Mathf.Lerp(initialFade, 1f, progress));
            if (music != null) music.volume *= 1f - progress;
            yield return null;
        }
        SetFade(1f);
        Restore();
        overlay.transform.Find("Letterbox").gameObject.SetActive(false);
        for (float t = 0; t < .48f; t += Time.unscaledDeltaTime)
        {
            float progress = Mathf.SmoothStep(0f, 1f, t / .48f);
            SetFade(1f - progress);
            if (musicDucked && lobbyMusic) lobbyMusic.volume = Mathf.Lerp(lobbyMusicVolume * .2f, lobbyMusicVolume, progress);
            yield return null;
        }
        Destroy(gameObject);
    }

    IEnumerator Shot(float duration, Vector3 from, Vector3 to, Vector3 aim, float fov, string heading, string detail)
    {
        title.text = heading;
        subtitle.text = detail;
        cameraView.fieldOfView = fov;
        SetFade(1f);
        for (float t = 0; t < duration && !skip; t += Time.unscaledDeltaTime)
        {
            if (cameraView == null)
            {
                skip = true;
                yield break;
            }
            float progress = Mathf.SmoothStep(0f, 1f, t / duration);
            Vector3 position = Vector3.Lerp(from, to, progress);
            cameraView.transform.SetPositionAndRotation(position, Quaternion.LookRotation(aim - position));
            float visibility = Mathf.Min(t / .48f, (duration - t) / .35f);
            SetFade(1f - Mathf.SmoothStep(0f, 1f, visibility));
            captions.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Min((t - .45f) / .48f, (duration - t - .22f) / .34f));
            if (music != null)
            {
                float targetVolume = narration.HasVoice ? .05f : .19f;
                music.volume = Mathf.MoveTowards(music.volume, targetVolume, Time.unscaledDeltaTime * .22f);
            }
            yield return null;
        }
    }

    IEnumerator WalkFromForest(Vector3 plaza)
    {
        var terrain = Terrain.activeTerrains.FirstOrDefault(t => t.gameObject.scene == gameObject.scene);
        var entry = FindForestEntry(terrain, plaza);
        var direction = Vector3.ProjectOnPlane(spawnPosition - entry, Vector3.up).normalized;
        if (direction.sqrMagnitude < .001f)
            yield break;

        var side = Vector3.Cross(Vector3.up, direction);
        float feetOffset = characterController != null
            ? (characterController.height * .5f - characterController.center.y) * player.transform.lossyScale.y
            : 0f;
        if (terrain == null)
            yield break;
        var terrainCollider = terrain.GetComponent<TerrainCollider>();
        var heading = Quaternion.LookRotation(direction);
        float distance = Vector3.Distance(entry, spawnPosition);
        float duration = 24f;var travelProfile=SolStairMotion55.WalkProfile(entry,spawnPosition,terrain,player.transform);Vector3 previousPosition55=entry;
        title.text = "";
        subtitle.text = "";
        cameraView.fieldOfView = 50f;
        walking = true;
        if (characterController != null)
            characterController.enabled = false;
        if (animator != null)
        {
            animator.SetBool("Grounded", true);
            animator.SetBool("Jump", false);
            animator.SetBool("FreeFall", false);
            animator.SetFloat("MotionSpeed", 1f);
        }

        for (float t = 0; t < duration && !skip; t += Time.unscaledDeltaTime)
        {
            float progress = t / duration;
            // Mostly linear travel, with softer first and last steps.
            float travel=SolStairMotion55.WalkProgress(travelProfile,Mathf.Lerp(progress,Mathf.SmoothStep(0,1,progress),.25f));
            Vector3 position = Vector3.Lerp(entry, spawnPosition, travel);
            // Put the bottom of the gameplay capsule on the actual terrain surface.
            float ground = terrain.SampleHeight(position) + terrain.GetPosition().y;
            if (terrainCollider != null && terrainCollider.Raycast(
                    new Ray(new Vector3(position.x, ground + 4f, position.z), Vector3.down), out var hit, 8f))
                ground = hit.point.y;
            ground = SolLobbyWalk24.Support(position,player.transform,ground,spawnPosition.y); position.y = ground + feetOffset + .055f;
            player.transform.SetPositionAndRotation(position, heading);
            if (animator != null)
            {
                float stride = Mathf.SmoothStep(0f, 1f, Mathf.Min(t / .52f, (duration - t) / .72f));
                animator.SetFloat("Speed",2f*stride);float actualSpeed55=Vector3.ProjectOnPlane(position-previousPosition55,Vector3.up).magnitude/Mathf.Max(.001f,Time.unscaledDeltaTime);animator.SetFloat("MotionSpeed",Mathf.Clamp(actualSpeed55/2f,.25f,1.1f));
            }

            previousPosition55=position;
            Vector3 aim = position + Vector3.up * 1.05f;
            Vector3 offset = direction * Mathf.Lerp(3.6f, 3.1f, progress)
                + side * Mathf.Lerp(3.1f, 1.7f, progress) + Vector3.up * .75f;
            float clear = follow.FindClearDistance(aim, aim + offset);
            // The second side keeps the framing clear if a trunk crosses the first angle.
            if (clear < 2.4f)
            {
                Vector3 alternative = offset - 2f * Vector3.Project(offset, side);
                float otherClear = follow.FindClearDistance(aim, aim + alternative);
                if (otherClear > clear)
                {
                    offset = alternative;
                    clear = otherClear;
                }
            }
            Vector3 cameraPosition = aim + offset.normalized * Mathf.Max(.25f, clear);
            cameraView.transform.SetPositionAndRotation(cameraPosition, Quaternion.LookRotation(aim - cameraPosition));

            float visibility = Mathf.Min(t / .6f, (duration - t) / .42f);
            SetFade(1f - Mathf.SmoothStep(0f, 1f, visibility));
            captions.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Min((t - 1.2f) / .65f, (duration - t - .2f) / .6f));
            yield return null;
        }
    }

    Vector3 FindForestEntry(Terrain terrain, Vector3 plaza)
    {
        var away = Vector3.ProjectOnPlane(spawnPosition - plaza, Vector3.up).normalized;
        if (away.sqrMagnitude < .001f)
            away = -player.transform.forward;
        var trees = terrain != null ? terrain.terrainData.treeInstances : System.Array.Empty<TreeInstance>();
        Vector3 terrainPosition = terrain != null ? terrain.GetPosition() : Vector3.zero;
        Vector3 terrainSize = terrain != null ? terrain.terrainData.size : Vector3.zero;
        var best = spawnPosition;
        float bestScore = float.NegativeInfinity;
        for (int i = 0; i < 16; i++)
        {
            Vector3 heading = Quaternion.Euler(0f, i * 22.5f, 0f) * away;
            foreach (float distance in new[] { 13f, 17f })
            {
                Vector3 entry = spawnPosition + heading * distance;
                if (terrain != null)
                {
                    Vector3 local = entry - terrainPosition;
                    if (local.x < 0f || local.z < 0f || local.x > terrainSize.x || local.z > terrainSize.z)
                        continue;
                    float slope = Mathf.Abs(terrain.SampleHeight(entry) - terrain.SampleHeight(spawnPosition));
                    if (slope > 2.4f)
                        continue;
                }

                Vector3 foot = spawnPosition + Vector3.up * .55f;
                Vector3 shoulder = spawnPosition + Vector3.up * 1.35f;
                var hits = Physics.CapsuleCastAll(foot, shoulder, .38f, heading, distance, ~0, QueryTriggerInteraction.Ignore);
                if (hits.Any(hit => hit.collider.gameObject.scene == gameObject.scene
                    && !hit.collider.transform.IsChildOf(player.transform)))
                    continue;

                float score = Vector3.Dot(heading, away) * 2f + distance * .04f;
                bool blocked = false;
                foreach (var tree in trees)
                {
                    Vector3 relative = terrainPosition + Vector3.Scale(tree.position, terrainSize) - spawnPosition;
                    relative.y = 0f;
                    float along = Vector3.Dot(relative, heading);
                    if (along > 0f && along < distance + .7f && (relative - heading * along).sqrMagnitude < .8f)
                    {
                        blocked = true;
                        break;
                    }
                    float separation = (relative - heading * distance).sqrMagnitude;
                    if (separation < 81f)
                        score += 1f - separation / 81f;
                }
                if (!blocked && score > bestScore)
                {
                    bestScore = score;
                    best = entry;
                }
            }
        }
        return best;
    }

    void Update()
    {
        if (!captured) return;
        var keyboard = Keyboard.current;
        var gamepad = Gamepad.current;
        skip |= (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
             || (gamepad != null && (gamepad.buttonEast.wasPressedThisFrame || gamepad.startButton.wasPressedThisFrame));
    }

    void Capture()
    {
        captured = true;
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            if (canvas.renderMode == RenderMode.WorldSpace || canvas.transform.IsChildOf(transform)) continue;
            cinemaCanvases55[canvas] = canvas.enabled;
            canvas.enabled = false;
        }
        narration = LobbyNarration55.Begin(this);
        if (narration.HasVoice && lobbyMusic)
        {
            lobbyMusicVolume = lobbyMusic.volume;
            lobbyMusic.volume = lobbyMusicVolume * .2f;
            musicDucked = true;
        }
        gameplayPosition = cameraView.transform.position;
        gameplayRotation = cameraView.transform.rotation;
        gameplayFov = cameraView.fieldOfView;
        spawnPosition = player.transform.position;
        spawnRotation = player.transform.rotation;
        characterController = player.GetComponent<CharacterController>();
        colliderEnabled = characterController != null && characterController.enabled;
        animator = player.GetComponent<Animator>();
        cursorMode = Cursor.lockState;
        cursorVisible = Cursor.visible;
        followEnabled = follow.enabled;
        playerEnabled = player.enabled;
        follow.enabled = false;
        player.enabled = false;

        brain = cameraView.GetComponents<Behaviour>().FirstOrDefault(b => b.GetType().Name == "CinemachineBrain");
        if (brain != null) { brainEnabled = brain.enabled; brain.enabled = false; }
        dodge = player.GetComponent<Terra2Dodge>();
        if (dodge != null) { dodgeEnabled = dodge.enabled; dodge.enabled = false; }
        playerInput = player.GetComponent<PlayerInput>();
        if (playerInput != null) { inputEnabled = playerInput.enabled; playerInput.enabled = false; }
        inputs = player.GetComponent<StarterAssetsInputs>();
        if (inputs != null)
        {
            cursorLocked = inputs.cursorLocked;
            cursorLook = inputs.cursorInputForLook;
            inputs.cursorLocked = false;
            inputs.cursorInputForLook = false;
            ClearInput();
        }
        hud = FindObjectsByType<Canvas>()
            .FirstOrDefault(c => c.gameObject.scene == gameObject.scene && c.name == "Menu da fase");
        if (hud != null) { hudEnabled = hud.enabled; hud.enabled = false; }
        Cursor.visible = false;
    }

    void ClearInput()
    {
        inputs.SprintInput(false);
        inputs.MoveInput(Vector2.zero);
        inputs.LookInput(Vector2.zero);
        inputs.JumpInput(false);
    }

    void Restore()
    {
        if (!captured) return;
        captured = false;foreach(var pair in cinemaCanvases55)if(pair.Key)pair.Key.enabled=pair.Value;cinemaCanvases55.Clear();
        if (cameraView != null)
        {
            cameraView.transform.SetPositionAndRotation(gameplayPosition, gameplayRotation);
            cameraView.fieldOfView = gameplayFov;
        }
        if (walking && player != null)
        {
            walking = false;
            player.transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            if (characterController != null)
                characterController.enabled = colliderEnabled;
            player.ResetInteractionLocomotion();
        }
        if (inputs != null)
        {
            ClearInput();
            inputs.cursorLocked = cursorLocked;
            inputs.cursorInputForLook = cursorLook;
        }
        if (playerInput != null) playerInput.enabled = inputEnabled;
        if (dodge != null) dodge.enabled = dodgeEnabled;
        if (player != null) player.enabled = playerEnabled;
        if (brain != null) brain.enabled = brainEnabled;
        if (follow != null) follow.enabled = followEnabled;
        if (hud != null) hud.enabled = hudEnabled;
        Cursor.lockState = cursorMode;
        Cursor.visible = cursorVisible;
    }

    void OnDisable()
    {
        StopAllCoroutines();
        if (narration) narration.Finish();
        if (musicDucked && lobbyMusic) lobbyMusic.volume = lobbyMusicVolume;
        musicDucked = false;
        Restore();
        if (active == this)
        {
            active = null;
            LastEndFrame = Time.frameCount;
        }
        if (overlay != null) overlay.SetActive(false);
    }

    void SetFade(float alpha) => fade.color = new Color(0, 0, 0, alpha);

    void BuildOverlay()
    {
        overlay = new GameObject("Abertura / tela", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        overlay.transform.SetParent(transform, false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var letterbox = Rect("Letterbox", overlay.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var ink = new Color(.012f, .01f, .025f, 1f);
        Panel("Faixa superior", letterbox, 1f, 58f, ink);
        Panel("Faixa inferior", letterbox, 0f, 74f, ink);
        var hint = Label("Pular abertura", letterbox, "ESPAÇO / ESC  ·  Pular", new Vector2(.98f, 0), new Vector2(.98f, 0),
            new Vector2(0, 32), new Vector2(320, 40), 21, TextAnchor.MiddleRight);
        hint.rectTransform.pivot = new Vector2(1, .5f);
        hint.color = new Color(1f, .87f, .65f);

        var group = Rect("Legendas", letterbox, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        captions = group.gameObject.AddComponent<CanvasGroup>();
        captions.alpha = 0;
        title = Label("Título / abertura", group, "", new Vector2(.06f, .59f), new Vector2(.94f, .59f),
            Vector2.zero, new Vector2(0, 100), 70, TextAnchor.MiddleCenter);
        title.font = GameTypography.Title ?? title.font;
        subtitle = Label("Subtítulo / abertura", group, "", new Vector2(.08f, .46f), new Vector2(.92f, .46f),
            Vector2.zero, new Vector2(0, 55), 27, TextAnchor.MiddleCenter);
        subtitle.font = GameTypography.Subtitle ?? subtitle.font;
        subtitle.color = new Color(1f, .85f, .59f);
        fade = Rect("Transição", overlay.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
        fade.raycastTarget = false;
        SetFade(1f);
    }

    static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    static void Panel(string name, Transform parent, float anchor, float height, Color color)
    {
        var image = Rect(name, parent, new Vector2(0, anchor), new Vector2(1, anchor),
            new Vector2(0, anchor == 0 ? height / 2 : -height / 2), new Vector2(0, height)).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    static Text Label(string name, Transform parent, string value, Vector2 min, Vector2 max,
        Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
    {
        var rect = Rect(name, parent, min, max, position, size);
        var text = rect.gameObject.AddComponent<Text>();
        text.text = value;
        text.font = GameTypography.Body ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Min(16, fontSize);
        text.resizeTextMaxSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        var outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(.08f, .035f, .02f, .96f);
        outline.effectDistance = new Vector2(1.6f, -1.6f);
        return text;
    }
}

