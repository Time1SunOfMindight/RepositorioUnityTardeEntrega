using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using StarterAssets;

public sealed class DialogoNPC : MonoBehaviour
{
    public Transform npc, pontoCamera, alvoCamera;
    public string nomeNPC = "Guardião";
    [TextArea(3,6)] public string fala = "Sol, Júpiter sabe onde a Lua está. Tome cuidado.";
    public float distanciaParaInteragir = 3.5f;
    public bool Conversando { get; private set; }
    ThirdPersonController player;
    Camera cam;
    StarterAssetsInputs inputs;
    Vector3 originalPosition, widePosition, wideTarget, closePosition, closeTarget;
    Quaternion originalRotation;
    float originalFov, originalTimeScale, elapsed;
    bool originalPlayerEnabled, originalLook, originalCursorVisible;
    CursorLockMode originalCursor;
    bool ending;
    float endElapsed;
    Vector3 endPosition;
    Quaternion endRotation;
    float endFov;
    readonly Dictionary<Behaviour,bool> drivers = new Dictionary<Behaviour,bool>();
    readonly Dictionary<Canvas,bool> canvases = new Dictionary<Canvas,bool>();
    readonly Dictionary<Renderer,bool> renderers = new Dictionary<Renderer,bool>();
    void Start()
    {
        cam = Camera.main;
        var follow = cam != null ? cam.GetComponent<SimpleFollowCamera>() : null;
        if (follow != null && follow.target != null) player = follow.target.GetComponentInParent<ThirdPersonController>();
        if (player == null) player = FindObjectsByType<ThirdPersonController>()
            .FirstOrDefault(p => p.GetComponent<PlayerInput>() != null && p.GetComponent<PlayerInput>().enabled);
    }
    bool Near() => player != null && npc != null && Vector3.Distance(player.transform.position,npc.position) <= distanciaParaInteragir;
    void Update()
    {
        if (Conversando)
        {
            elapsed += Time.unscaledDeltaTime;
            if (!ending && Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
            {
                if (elapsed < 1.3f + fala.Length / 32f) elapsed = 1.3f + fala.Length / 32f;
                else BeginReturn();
            }
            if (!ending && elapsed > Mathf.Max(10f,3.5f + fala.Length / 32f)) BeginReturn();
            return;
        }
        if (Time.timeScale == 0 || Terra2IntroCutscene.IsActive || Keyboard.current == null) return;
        if (Near() && Keyboard.current.eKey.wasPressedThisFrame) Iniciar();
    }
    public void Iniciar()
    {
        if (Conversando || player == null || cam == null || npc == null || Terra2IntroCutscene.IsActive) return;
        originalPosition = cam.transform.position; originalRotation = cam.transform.rotation; originalFov = cam.fieldOfView;
        originalTimeScale = Time.timeScale; originalPlayerEnabled = player.enabled;
        originalCursor = Cursor.lockState; originalCursorVisible = Cursor.visible;
        drivers.Clear(); canvases.Clear(); renderers.Clear();
        foreach (var b in cam.GetComponents<Behaviour>())
            if (b is SimpleFollowCamera || b is Terra2CameraCollision || b.GetType().Name == "CinemachineBrain") { drivers[b] = b.enabled; b.enabled = false; }
        foreach (var b in player.GetComponentsInChildren<PlayerInput>()) { drivers[b] = b.enabled; b.enabled = false; }
        foreach (var c in FindObjectsByType<Canvas>()) { canvases[c] = c.enabled; c.enabled = false; }
        foreach (var label in FindObjectsByType<TMPro.TMP_Text>())
        {
            var r = label.GetComponent<Renderer>();
            if (r != null && !renderers.ContainsKey(r)) { renderers[r] = r.enabled; r.enabled = false; }
        }
        inputs = player.GetComponent<StarterAssetsInputs>();
        if (inputs != null) { originalLook = inputs.cursorInputForLook; inputs.cursorInputForLook = false; ClearInput(); }
        player.enabled = false;
        BuildFraming();
        elapsed = 0; ending = false; Conversando = true;
        Time.timeScale = 0; Cursor.lockState = CursorLockMode.None; Cursor.visible = false;
    }
    void BuildFraming()
    {
        // Frame the actual actors, rather than a fixed point beside the lever.
        Vector3 head = npc.position + Vector3.up * 1.48f;
        Vector3 other = player.transform.position + Vector3.up * 1.35f;
        Vector3 axis = other - head; axis.y = 0;
        if (axis.sqrMagnitude < .1f) axis = npc.forward;
        axis.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up,axis).normalized;
        if (Vector3.Dot(side,originalPosition-head) < 0) side = -side;
        wideTarget = Vector3.Lerp(head,other,.42f);
        widePosition = wideTarget + side * 4.4f + Vector3.up * .85f + axis * .4f;
        closeTarget = head - Vector3.up * .1f;
        closePosition = closeTarget + axis * 2.35f + side * 1.25f + Vector3.up * .22f;
        widePosition = SafePosition(wideTarget,widePosition);
        closePosition = SafePosition(closeTarget,closePosition);
    }
    Vector3 SafePosition(Vector3 target, Vector3 desired)
    {
        Vector3 ray = desired-target; float distance = ray.magnitude;
        foreach (var hit in Physics.SphereCastAll(target,.18f,ray.normalized,distance,~0,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance))
        {
            if (hit.transform.IsChildOf(npc) || hit.transform.IsChildOf(player.transform) || hit.transform == npc || hit.transform == player.transform) continue;
            if (hit.distance > .7f) return target + ray.normalized * Mathf.Max(.65f,hit.distance-.25f);
        }
        return desired;
    }
    void LateUpdate()
    {
        if (!Conversando || cam == null) return;
        if (ending)
        {
            endElapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0,1,Mathf.Clamp01(endElapsed/.65f));
            cam.transform.SetPositionAndRotation(Vector3.Lerp(endPosition,originalPosition,t),Quaternion.Slerp(endRotation,originalRotation,t));
            cam.fieldOfView = Mathf.Lerp(endFov,originalFov,t);
            if (endElapsed >= .65f) Encerrar();
            return;
        }
        float enter = Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/1.1f));
        float close = Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed-2.6f)/1.4f));
        Vector3 target = Vector3.Lerp(wideTarget,closeTarget,close);
        Vector3 destination = Vector3.Lerp(widePosition,closePosition,close);
        // A restrained push-in holds the face while the warning is read.
        destination = Vector3.Lerp(destination,target,Mathf.Clamp01((elapsed-4)/8)*.07f);
        cam.transform.position = Vector3.Lerp(originalPosition,destination,enter);
        cam.transform.rotation = Quaternion.Slerp(originalRotation,Quaternion.LookRotation(target-cam.transform.position),enter);
        cam.fieldOfView = Mathf.Lerp(originalFov,Mathf.Lerp(52,43,close),enter);
    }
    void BeginReturn()
    {
        if (ending || cam == null) return;
        ending = true; endElapsed = 0; endPosition = cam.transform.position; endRotation = cam.transform.rotation; endFov = cam.fieldOfView;
    }
    void ClearInput() { if (inputs != null) { inputs.MoveInput(Vector2.zero); inputs.LookInput(Vector2.zero); inputs.jump = false; } }
    public void Encerrar()
    {
        if (!Conversando) return;
        Conversando = false; ending = false;
        if (cam != null) { cam.transform.SetPositionAndRotation(originalPosition,originalRotation); cam.fieldOfView = originalFov; }
        foreach (var p in drivers) if (p.Key != null) p.Key.enabled = p.Value;
        foreach (var p in canvases) if (p.Key != null) p.Key.enabled = p.Value;
        foreach (var p in renderers) if (p.Key != null) p.Key.enabled = p.Value;
        if (inputs != null) { inputs.cursorInputForLook = originalLook; ClearInput(); }
        if (player != null) player.enabled = originalPlayerEnabled;
        Time.timeScale = originalTimeScale; Cursor.lockState = originalCursor; Cursor.visible = originalCursorVisible;
    }
    void OnDisable() { Encerrar(); }
    void OnDestroy() { Encerrar(); }
    void OnGUI()
    {
        if (!Conversando)
        {
            if (Time.timeScale > 0 && Near()) GUI.Label(new Rect(24,Screen.height-54,650,40),"E · Conversar com " + nomeNPC,new GUIStyle(GUI.skin.label) { font = GameTypography.Body, fontSize = 20 });
            return;
        }
        var previousColor = GUI.color; var previousDepth = GUI.depth; GUI.depth = -1000;
        float scale = Mathf.Clamp(Screen.height/900f,.6f,1.6f) * GamePreferences.TextMultiplier;
        float band = Mathf.Min(Screen.height*.23f,170*scale);
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height*.075f),Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0,Screen.height-band,Screen.width,band),Texture2D.whiteTexture);
        GUI.color = Color.white;
        float margin = Mathf.Max(30,Screen.width*.1f), y = Screen.height-band+12*scale;
        var title = new GUIStyle(GUI.skin.label) { font = GameTypography.Title, fontSize = Mathf.RoundToInt(19*scale) };
        title.normal.textColor = Color.white;
        GUI.Label(new Rect(margin,y,Screen.width-2*margin,30*scale),nomeNPC.ToUpperInvariant(),title);
        var body = new GUIStyle(GUI.skin.label) { font = GameTypography.Body, fontSize = Mathf.RoundToInt(23*scale), wordWrap = true };
        body.normal.textColor = new Color(.95f,.96f,1);
        int count = Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(0,elapsed-1.1f)*32),0,fala.Length);
        GUI.Label(new Rect(margin,y+31*scale,Screen.width-2*margin,band-65*scale),fala.Substring(0,count),body);
        var hint = new GUIStyle(GUI.skin.label) { font = GameTypography.Subtitle, fontSize = Mathf.RoundToInt(14*scale), alignment = TextAnchor.MiddleRight };
        hint.normal.textColor = GameTypography.Orange;
        GUI.Label(new Rect(margin,Screen.height-29*scale,Screen.width-2*margin,25*scale),"ESPAÇO / ENTER · " + (count < fala.Length ? "REVELAR FALA" : "CONTINUAR"),hint);
        GUI.color = previousColor; GUI.depth = previousDepth;
    }
}
