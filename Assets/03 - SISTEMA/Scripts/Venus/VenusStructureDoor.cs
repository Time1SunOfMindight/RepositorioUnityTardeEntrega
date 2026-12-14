using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class VenusStructureDoor : MonoBehaviour
{
    public string structureName;
    public string destinationScene;
    public string arrivalMarker = "InicioInterior";
    public bool isReturn;
    public float interactionRadius = 3f;
    public Renderer buttonRenderer;
    public bool autoEnter, requireMineTorch;
    public Collider passageVolume;
    public Transform liftGate;
    public float gateTravel = 4f;
    public Transform walkingEntrance;
    static readonly List<VenusStructureDoor> doors = new List<VenusStructureDoor>();
    static string pendingScene, pendingMarker;
    static bool transitioning;
    static readonly HashSet<string> seenIntros = new HashSet<string>();
    public static bool HasPendingArrival => transitioning && !string.IsNullOrEmpty(pendingScene);
    Transform player;
    float nextPlayerLookup;
    MaterialPropertyBlock block;
    GUIStyle promptStyle;
    GUISkin promptSkin;
    public bool IsAvailable => !transitioning && Time.timeScale > 0f && player &&
        (!requireMineTorch || VenusJourneyState.HasTorch) &&
        (autoEnter
            ? passageVolume && Vector3.Distance(passageVolume.ClosestPoint(player.position + Vector3.up * .9f),player.position + Vector3.up * .9f)<=Mathf.Max(.35f, interactionRadius)
            : Vector3.Distance(player.position, transform.position) <= interactionRadius);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession()
    {
        doors.Clear(); pendingScene = pendingMarker = null; transitioning = false; seenIntros.Clear();
        SceneManager.sceneLoaded -= Arrive;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Subscribe() { SceneManager.sceneLoaded += Arrive; }
    void OnEnable() { if (!doors.Contains(this)) doors.Add(this); }
    void OnDisable() { doors.Remove(this); }
    void Update()
    {
        if(CampaignFlow26.ModalOpen)return;FindPlayer();
        bool near = IsAvailable && Nearest() == this;
        if (buttonRenderer)
        {
            if (block == null) block = new MaterialPropertyBlock();
            buttonRenderer.GetPropertyBlock(block);
            block.SetColor("_EmissionColor", new Color(.08f, .8f, .65f) * (near ? 1.3f + .3f * Mathf.Sin(Time.unscaledTime * 3) : .15f));
            buttonRenderer.SetPropertyBlock(block);
        }
        if (!near) return;
        if ((Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame)) TryEnter();
    }
    void FindPlayer()
    {
        if (player || Time.unscaledTime < nextPlayerLookup) return;
        nextPlayerLookup = Time.unscaledTime + .3f;
        var controller = Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();
        if (controller) player = controller.transform;
    }
    static VenusStructureDoor Nearest()
    {
        VenusStructureDoor nearest = null; float distance = float.PositiveInfinity;
        foreach (var door in doors)
        {
            if (!door || !door.IsAvailable) continue;
            Vector3 center = door.autoEnter && door.passageVolume ? door.passageVolume.bounds.center : door.transform.position;
            float candidate = (door.player.position + Vector3.up * .9f - center).sqrMagnitude;
            if (candidate < distance) { distance = candidate; nearest = door; }
        }
        return nearest;
    }
    public bool TryEnter()
    {
        FindPlayer();
        if (!IsAvailable || Nearest() != this) return false;
        if (!Application.CanStreamedLevelBeLoaded(destinationScene))
        { Debug.LogError("Entrada de " + structureName + ": cena indisponivel: " + destinationScene, this); return false; }
        VenusPatch30.Remember(this);
        transitioning = true; pendingScene = destinationScene; pendingMarker = arrivalMarker;
        Time.timeScale = 1;
        PlayerPrefs.SetString("ProximaCena", destinationScene);
        VenusTunnelFade.Begin(Application.CanStreamedLevelBeLoaded("Loading") ? "Loading" : destinationScene);

        return true;
    }
    private IEnumerator LiftAndEnter() { yield return EntranceSequence(true); }
    public IEnumerator PreviewEntrance() { FindPlayer(); yield return EntranceSequence(false); }
    private IEnumerator EntranceSequence(bool load)
    {
        var mover=player?player.GetComponent<StarterAssets.ThirdPersonController>():null;
        var cc=player?player.GetComponent<CharacterController>():null;
        var input=player?player.GetComponent<UnityEngine.InputSystem.PlayerInput>():null;
        var animator=player?player.GetComponentInChildren<Animator>():null;
        var camera=Camera.main;var follow=camera?camera.GetComponent<SimpleFollowCamera>():null;
        bool me=mover&&mover.enabled,ce=cc&&cc.enabled,ie=input&&input.enabled,fe=follow&&follow.enabled;
        Vector3 saved=player?player.position:Vector3.zero,cp=camera?camera.transform.position:Vector3.zero;Quaternion cr=camera?camera.transform.rotation:Quaternion.identity,pr=player?player.rotation:Quaternion.identity;
        Vector3 closed=liftGate?liftGate.localPosition:Vector3.zero;
        try {
            if(player){if(animator)animator.SetFloat("Speed",0);if(mover){mover.ResetInteractionLocomotion();mover.enabled=false;}if(input)input.enabled=false;if(cc)cc.enabled=false;if(follow)follow.enabled=false;
                var direction=Vector3.ProjectOnPlane((walkingEntrance?walkingEntrance.position:player.position+player.forward)-player.position,Vector3.up).normalized;
                if(camera){camera.transform.position=player.position-direction*4+Vector3.up*2.1f;camera.transform.LookAt(player.position+direction*1.6f+Vector3.up*1.2f);}
            }
            for(float t=0;t<1.25f;t+=Time.unscaledDeltaTime){if(liftGate)liftGate.localPosition=closed+Vector3.up*gateTravel*Mathf.SmoothStep(0,1,t/1.25f);yield return null;}
            if(liftGate)liftGate.localPosition=closed+Vector3.up*gateTravel;
            if(walkingEntrance&&player) yield return VenusEntranceWalk23.Walk(player,animator,liftGate,walkingEntrance);
            if(load)LoadDestination();
        }finally{if(!load){if(player)player.SetPositionAndRotation(saved,pr);if(liftGate)liftGate.localPosition=closed;if(camera)camera.transform.SetPositionAndRotation(cp,cr);if(mover)mover.enabled=me;if(cc)cc.enabled=ce;if(input)input.enabled=ie;if(follow)follow.enabled=fe;if(animator)animator.SetFloat("Speed",0);}}
    }
    private void LoadDestination() =>
        SceneManager.LoadScene(Application.CanStreamedLevelBeLoaded("Loading") ? "Loading" : destinationScene);

    static void Arrive(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive || scene.name == "Loading") return;
        if (VenusCoreSequence19.IsCinematic) { transitioning=false; pendingScene=pendingMarker=null; return; }
        transitioning = false;
        bool fromPassage = scene.name == pendingScene;
        var shot = VenusStructureArrival.GetIntro(scene.name);
        bool firstVisit = shot.HasValue && seenIntros.Add(scene.name);
        bool playIntro = shot.HasValue && (firstVisit || (fromPassage && scene.name != "FaseVenus"));
        if (!fromPassage && (!playIntro || Terra2IntroCutscene.HandlesPortalArrival(scene.name)))
        {
            pendingScene = pendingMarker = null;
            return;
        }

        VenusTunnelFade.CoverArrival();
        var arrival = new GameObject("Chegada da estrutura").AddComponent<VenusStructureArrival>();
        arrival.markerName = fromPassage ? pendingMarker : null;
        if (playIntro) arrival.intro = shot;
        pendingScene = pendingMarker = null;
    }
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || !IsAvailable || Nearest() != this) return;
        float scale = Mathf.Clamp(Screen.height / 900f, .7f, 1.4f) * GamePreferences.TextMultiplier;
        float width = Mathf.Min(540 * scale, Screen.width - 24);
        var rect = new Rect((Screen.width - width) / 2, Screen.height - 116 * scale, width, 66 * scale);
        var style = new GUIStyle(GUI.skin.button) { font = GameTypography.Subtitle, fontSize = Mathf.RoundToInt(21 * scale), alignment = TextAnchor.MiddleCenter, wordWrap = true };
        style.normal.textColor = Color.white;
        string key = Gamepad.current != null && (Keyboard.current == null || !Keyboard.current.anyKey.isPressed) ? "E / X" : "E";
        string label = "[" + key + "] " + (isReturn ? "Voltar para Vênus" : "Entrar: " + structureName);
        GUI.Box(rect, label, style);
    }
}

public sealed class VenusStructureArrival : MonoBehaviour
{
    private const float IntroDuration = 3.2f;

    public string markerName;
    internal (string title, Vector3 offset, float lookAhead)? intro;
    private float introProgress;
    private bool showingIntro;

    internal static (string title, Vector3 offset, float lookAhead)? GetIntro(string scene)
    {
        return scene switch
        {
            "FaseVenus" => ("VÊNUS", new Vector3(.95f, 2.02f, -2.35f), 2.6f),
            "Venus_Mina" => ("MINA DE VÊNUS", new Vector3(.92f, 1.72f, -1.75f), 1.4f),
            "Venus_Fortaleza" => ("FORTALEZA", new Vector3(.93f, 1.86f, -2.15f), 2.15f),
            "Venus_Laboratorio" => ("LABORATÓRIO", new Vector3(-.68f, 1.68f, -1.42f), 1.05f),
            "Venus_Usina" => ("USINA", new Vector3(.95f, 1.92f, -2.28f), 2f),
            "Venus_TorreCentral" => ("TORRE CENTRAL", new Vector3(-.80f, 1.79f, -1.72f), 1.5f),
            _ => null
        };
    }

    private IEnumerator Start()
    {
        // Let the player initialize before applying the arrival marker.
        yield return null;
        var marker = string.IsNullOrEmpty(markerName) ? null : GameObject.Find(markerName);
        var player = FindAnyObjectByType<StarterAssets.ThirdPersonController>();
        var follow = FindAnyObjectByType<SimpleFollowCamera>();
        if (marker && player)
        {
            var cc = player.GetComponent<CharacterController>();
            bool enabled = cc && cc.enabled;
            if (cc) cc.enabled = false;
            player.transform.SetPositionAndRotation(marker.transform.position, marker.transform.rotation);
            if (cc) cc.enabled = enabled;
            Physics.SyncTransforms();
            if (follow) follow.transform.position = player.transform.position + new Vector3(0, 2, -4);
        }

        if (intro.HasValue && player && follow && follow.target == player.transform &&
            follow.currentMode == SimpleFollowCamera.CameraMode.ThirdPerson)
            yield return PlayIntro(player, follow);
        else
            VenusTunnelFade.RevealArrival();

        Destroy(gameObject);
    }

    private IEnumerator PlayIntro(StarterAssets.ThirdPersonController player, SimpleFollowCamera follow)
    {
        bool playerEnabled = player.enabled;
        bool cameraEnabled = follow.enabled;
        var input = player.GetComponent<StarterAssets.StarterAssetsInputs>();
        player.enabled = false;
        follow.enabled = false;
        showingIntro = true;

        var target = player.transform;
        Vector3 focus = target.position + Vector3.up * 1.5f;
        Quaternion orbit = Quaternion.Euler(15f, target.eulerAngles.y, 0f);
        Vector3 end = target.position + orbit * follow.thirdPersonOffset;
        var shot = intro.Value;
        Vector3 start = target.position + target.rotation * shot.offset;
        Vector3 otherShoulder = start - target.right * (2f * shot.offset.x);
        if (follow.FindClearDistance(focus, otherShoulder) > follow.FindClearDistance(focus, start) + .25f)
            start = otherShoulder;

        try
        {
            VenusTunnelFade.RevealArrival();
            for (float elapsed = 0f; elapsed < IntroDuration; elapsed += Time.deltaTime)
            {
                introProgress = elapsed / IntroDuration;
                float ease = Mathf.SmoothStep(0f, 1f, introProgress);
                Vector3 desired = Vector3.Lerp(start, end, ease);
                Vector3 offset = desired - focus;
                follow.transform.position = focus + offset.normalized * follow.FindClearDistance(focus, desired);
                Vector3 lookAt = focus + target.forward * Mathf.Lerp(shot.lookAhead, 0f, ease);
                Vector3 look = lookAt - follow.transform.position;
                if (look.sqrMagnitude > .001f)
                    follow.transform.rotation = Quaternion.LookRotation(look);
                yield return null;
            }
        }
        finally
        {
            showingIntro = false;
            if (input) input.JumpInput(false);
            if (player) player.enabled = playerEnabled;
            if (follow) follow.enabled = cameraEnabled;
        }
    }

    private void OnGUI()
    {
        if (!showingIntro || Event.current.type != EventType.Repaint)
            return;

        int oldDepth = GUI.depth;
        Color oldColor = GUI.color;
        GUI.depth = -50;
        float opacity = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.68f, 1f, introProgress));
        float bar = Screen.height * .095f * opacity;
        GUI.color = new Color(0f, 0f, 0f, opacity);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, bar), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0f, Screen.height - bar, Screen.width, bar), Texture2D.whiteTexture);
        GUI.color = new Color(1f, .87f, .67f, opacity);
        var title = new GUIStyle(GUI.skin.label)
        {
            font = GameTypography.Title,
            fontSize = Mathf.Clamp(Screen.height / 24, 20, 44),
            alignment = TextAnchor.MiddleCenter
        };
        GUI.Label(new Rect(0f, Screen.height * .73f, Screen.width, Screen.height * .11f), intro.Value.title, title);
        GUI.color = oldColor;
        GUI.depth = oldDepth;
    }
}


