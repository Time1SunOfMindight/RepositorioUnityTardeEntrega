using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using StarterAssets;

/// <summary>One-shot arena entrance cinematic. Uses the existing camera and restores its exact state.</summary>
[DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
public sealed class ArenaEntranceCinematic : MonoBehaviour
{
    [System.Serializable]
    public class Shot
    {
        public string label;
        public Vector3 startPosition, endPosition, lookAt;
        [Min(.1f)] public float duration = 3f;
        [Range(15,100)] public float fieldOfView = 55f;
    }
    public ArenaEntryPuzzle entrancePuzzle;
    public SolPortableController player;
    public SolPortableCamera followCamera;
    public Camera viewCamera;
    public Shot[] mapShots;
    public Vector3 revealPosition, revealLookAt;
    [Min(.1f)] public float pullBackSeconds = 4.5f;
    [Min(.1f)] public float returnSeconds = 1.2f;
    public bool playOnce = true;
    public bool IsPlaying { get; private set; }
    public bool HasPlayed { get; private set; }
    public event System.Action Completed;
    public string CurrentShot { get; private set; }
    public float SequenceTime { get; private set; }
    static ArenaEntranceCinematic active;
    Coroutine routine;
    Vector3 savedPosition;
    Quaternion savedRotation;
    float savedFov;
    bool followEnabled, movementEnabled, dodgeEnabled, rootMotion;
    SolPortableDodge dodge;
    Animator animator;
    Renderer[] body;
    bool[] visibility;
    SolPortableInputs inputs;
    bool skip;
    Vector3 previousCenter;
    bool hasPreviousCenter;
    internal static bool InsideArena(Vector3 position, Vector3 threshold, Vector3 target)
    {
        Vector3 inward = Vector3.ProjectOnPlane(target - threshold, Vector3.up);
        return inward.sqrMagnitude > .01f && Vector3.Dot(position - threshold, inward) >= 0f;
    }
    void LateUpdate()
    {
        if (IsPlaying || (playOnce && HasPlayed) || Time.timeScale <= 0f) return;
        if (!player && entrancePuzzle && entrancePuzzle.player)
            player = entrancePuzzle.player.GetComponent<SolPortableController>();
        if (!player || !player.isActiveAndEnabled) return;
        // Crossing during gate lift or a dodge can miss OnTriggerStay entirely.
        if (entrancePuzzle && entrancePuzzle.IsOpen && InsideArena(player.transform.position, transform.position, revealLookAt))
        {
            TryPlay();
            return;
        }
        var capsule = player.GetComponent<CharacterController>();
        var zone = GetComponent<BoxCollider>();
        if (capsule == null || !capsule.enabled || !zone.enabled) return;
        // Keep fast movement and low frame rates from tunnelling through the entrance trigger.
        var bounds = zone.bounds; var current = capsule.bounds.center;
        bool crossing = bounds.Intersects(capsule.bounds);
        if (!crossing && hasPreviousCenter)
        {
            bounds.Expand(capsule.bounds.size);
            var delta = current - previousCenter;
            if (delta.sqrMagnitude > .0001f)
                crossing = bounds.IntersectRay(new Ray(previousCenter,delta.normalized),out float distance) && distance <= delta.magnitude;
        }
        previousCenter = current; hasPreviousCenter = true;
        if (crossing) TryEnter(capsule);
    }
    void Reset() { GetComponent<BoxCollider>().isTrigger = true; }
    void OnTriggerEnter(Collider other) { TryEnter(other); }
    void OnTriggerStay(Collider other) { TryEnter(other); }
    void TryEnter(Collider other)
    {
        if (player == null || !(other.transform == player.transform || other.transform.IsChildOf(player.transform))) return;
        if (!player.Grounded) return;
        var d = player.GetComponent<SolPortableDodge>();
        if (d != null && d.IsDodging) return; // Retry on stay after the dodge finishes.
        TryPlay();
    }
    public bool TryPlay()
    {
        if (entrancePuzzle!=null&&!entrancePuzzle.IsOpen)return false;
        if (!isActiveAndEnabled || IsPlaying || active != null || (playOnce && HasPlayed) ||
            !player || !player.isActiveAndEnabled || Time.timeScale <= 0f) return false;
        if (entrancePuzzle && (entrancePuzzle.IsFocused || entrancePuzzle.IsCameraTransitioning)) return false;
        if (!viewCamera || !viewCamera.isActiveAndEnabled) viewCamera = Camera.main;
        if (!viewCamera || !viewCamera.isActiveAndEnabled) return false;
        if (!followCamera || !followCamera.gameObject.activeInHierarchy)
            followCamera = viewCamera.GetComponent<SolPortableCamera>();
        dodge = player.GetComponent<SolPortableDodge>();
        if (dodge != null && dodge.IsDodging) return false;
        active = this;
        savedPosition = viewCamera.transform.position; savedRotation = viewCamera.transform.rotation; savedFov = viewCamera.fieldOfView;
        movementEnabled = player.enabled; followEnabled = followCamera && followCamera.enabled;
        dodgeEnabled = dodge != null && dodge.enabled;
        inputs = player.GetComponent<SolPortableInputs>();
        animator = player.GetComponent<Animator>();
        rootMotion = animator != null && animator.applyRootMotion;
        body = player.GetComponentsInChildren<Renderer>(true); visibility = new bool[body.Length];
        var model = player.transform.Find("Sol_Modelagem");
        for (int i = 0; i < body.Length; i++) { visibility[i] = body[i].enabled; if (model != null && body[i].transform.IsChildOf(model)) body[i].enabled = true; }
        if (dodge != null) dodge.enabled = false;
        player.enabled = false; if (followCamera) followCamera.enabled = false;
        ClearInput();
        if (animator != null) { animator.applyRootMotion = false; animator.SetFloat("Speed",0); animator.SetFloat("MotionSpeed",1); }
        IsPlaying = true; HasPlayed = true; skip = false; SequenceTime = 0;
        routine = StartCoroutine(Play());
        return true;
    }
    void ClearInput() { if (inputs == null) return; inputs.move = inputs.look = Vector2.zero; inputs.jump = inputs.sprint = false; }
    void Update()
    {
        if (!IsPlaying) return;
        ClearInput();
        SequenceTime += Time.unscaledDeltaTime;
        var keyboard = Keyboard.current; var pad = Gamepad.current;
        if ((keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)) ||
            (pad != null && pad.startButton.wasPressedThisFrame)) skip = true;
    }
    public void RequestSkip() { if (IsPlaying) skip = true; }
    IEnumerator Play()
    {
        bool completed=false;
        try
        {
            var p = player.transform.position;
            var inward = revealLookAt - p; inward.y = 0; inward.Normalize();
            var close = p - inward * 7f + Vector3.Cross(Vector3.up,inward) * 2.5f + Vector3.up * 3.2f;
            CurrentShot = "Sol — entrada";
            var closeLook = p + Vector3.up * 1.8f;
            var closeEnd = close - inward * 3f + Vector3.up * .5f;
            // Cut straight to the opening composition, then keep travelling until the next shot.
            viewCamera.transform.SetPositionAndRotation(close,Quaternion.LookRotation(closeLook-close));
            viewCamera.fieldOfView = 46;
            yield return Move(close,closeEnd,closeLook,46,48,2f,viewCamera.transform.rotation);
            if (!skip) {
                CurrentShot = "Revelacao da arena";
                yield return Move(closeEnd,revealPosition,revealLookAt,48,62,pullBackSeconds,viewCamera.transform.rotation);
            }
            if (mapShots != null) foreach (var shot in mapShots)
            {
                if (skip) break;
                CurrentShot = shot.label;
                if (shot == mapShots[mapShots.Length-1] && shot.label != null && shot.label.StartsWith("Boss"))
                {
                    var guardian = FindAnyObjectByType<ArenaBossEmergence>();
                    if (guardian != null && guardian.cinematic == this)
                    {
                        yield return FollowEntrance(guardian, shot);
                        continue;
                    }
                }
                // Deliberate cinematic cut, followed by a slow travelling shot.
                viewCamera.transform.SetPositionAndRotation(shot.startPosition,Quaternion.LookRotation(shot.lookAt-shot.startPosition));
                viewCamera.fieldOfView = shot.fieldOfView;
                yield return Move(shot.startPosition,shot.endPosition,shot.lookAt,shot.fieldOfView,shot.fieldOfView,shot.duration,viewCamera.transform.rotation);
            }
            CurrentShot = "Retorno ao jogador";
            var start = viewCamera.transform.position; var rotation = viewCamera.transform.rotation; float fov = viewCamera.fieldOfView;
            float duration = skip ? .35f : Mathf.Max(.1f,returnSeconds);
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                float u = Mathf.SmoothStep(0,1,t/duration);
                if (viewCamera == null) yield break;
                viewCamera.transform.SetPositionAndRotation(Vector3.Lerp(start,savedPosition,u),Quaternion.Slerp(rotation,savedRotation,u));
                viewCamera.fieldOfView = Mathf.Lerp(fov,savedFov,u);
                yield return null;
            }
            completed=true;
        }
        finally { Restore(); routine = null; if(completed)Completed?.Invoke(); }
    }
    IEnumerator FollowEntrance(ArenaBossEmergence boss, Shot shot)
    {
        boss.TryStartEmergence();
        Vector3 forward = Vector3.ProjectOnPlane(boss.standingPosition-boss.insidePosition,Vector3.up).normalized;
        Vector3 start = shot.startPosition;
        float elapsed = 0f;
        float visibleTime = 0f;
        float timeout = Mathf.Max(shot.duration, boss.openingSeconds*1.18f + boss.EntranceWalkDuration + 1.5f);
        while (!skip && viewCamera != null && boss != null && elapsed < timeout)
        {
            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            if (boss.visual != null && boss.visual.gameObject.activeInHierarchy) visibleTime += dt;
            float push = Mathf.SmoothStep(0f,1f,Mathf.Clamp01(visibleTime/1.6f));
            Vector3 chest = boss.transform.position + Vector3.up*2.75f;
            Vector3 pos = Vector3.Lerp(start, chest + forward*11.4f + boss.transform.right*1.2f + Vector3.up*.55f, push);
            viewCamera.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(chest-pos));
            viewCamera.fieldOfView = Mathf.Lerp(shot.fieldOfView,43f,push);
            if (boss.HasEmerged && visibleTime >= 1.8f) break;
            yield return null;
        }
    }

    IEnumerator Move(Vector3 from,Vector3 to,Vector3 look,float fromFov,float toFov,float seconds,Quaternion rotation)
    {
        seconds = Mathf.Max(.1f,seconds);
        for (float t = 0; t < seconds && !skip; t += Time.unscaledDeltaTime)
        {
            if (viewCamera == null || player == null) yield break;
            float u = Mathf.Clamp01(t/seconds); var pos = Vector3.Lerp(from,to,u);
            viewCamera.transform.SetPositionAndRotation(pos,Quaternion.Slerp(rotation,Quaternion.LookRotation(look-pos),u));
            viewCamera.fieldOfView = Mathf.Lerp(fromFov,toFov,u);
            yield return null;
        }
        if (!skip && viewCamera != null) { viewCamera.transform.SetPositionAndRotation(to,Quaternion.LookRotation(look-to)); viewCamera.fieldOfView=toFov; }
    }
    void Restore()
    {
        if (!IsPlaying) return;
        if (viewCamera != null) { viewCamera.transform.SetPositionAndRotation(savedPosition,savedRotation); viewCamera.fieldOfView=savedFov; }
        if (body != null) for(int i=0;i<body.Length;i++) if(body[i]!=null) body[i].enabled=visibility[i];
        if (animator != null) animator.applyRootMotion=rootMotion;
        ClearInput();
        if (player != null) { player.ResumeAfterDodge(); player.enabled=movementEnabled; }
        if (dodge != null) dodge.enabled=dodgeEnabled;
        if (followCamera != null) followCamera.enabled=followEnabled;
        IsPlaying=false; CurrentShot="";
        if (active==this) active=null;
    }
    void OnDisable() { if (routine != null) StopCoroutine(routine); routine=null; Restore(); }
    void OnGUI()
    {
        if (!IsPlaying) return;
        float h=Screen.height*.09f; var old=GUI.color; GUI.color=Color.black;
        GUI.DrawTexture(new Rect(0,0,Screen.width,h),Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0,Screen.height-h,Screen.width,h),Texture2D.whiteTexture);
        GUI.color=Color.white;
        GUI.Label(new Rect(24,Screen.height-h+8,Screen.width-48,26),"ESPAÇO / ESC / START — pular introdução",new GUIStyle(GUI.skin.label){font=GuardianUIFonts.Body,fontSize=14}); GUI.color=old;
    }
}





