using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(12000)]
public sealed class VenusMineDrag : MonoBehaviour
{
    public Transform movable;
    public BoxCollider solid;
    public float reach = 3.2f;
    public bool IsDragging { get; private set; }
    StarterAssets.ThirdPersonController player;
    StarterAssets.StarterAssetsInputs inputs;
    Vector3 previousPlayer;
    static VenusMineDrag active;
    readonly RaycastHit[] reachHits = new RaycastHit[24];
    readonly RaycastHit[] groundHits = new RaycastHit[24];
    readonly RaycastHit[] moveHits = new RaycastHit[48];
    GUIStyle promptStyle;
    GUISkin promptSkin;
    bool canReach;
    bool standingOnStone;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() { active = null; }

    bool Held() => (Keyboard.current != null && Keyboard.current.eKey.isPressed) ||
                   (Gamepad.current != null && Gamepad.current.buttonWest.isPressed);

    void FindPlayer()
    {
        if (player) return;
        player = Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();
        if (player) inputs = player.GetComponent<StarterAssets.StarterAssetsInputs>();
    }

    bool Own(Collider c) => c && (c == solid || c.transform.IsChildOf(movable));

    bool CanReach()
    {
        FindPlayer();
        if (!player || !player.enabled || !solid || !movable) return false;
        Vector3 origin = player.transform.position + Vector3.up * .9f;
        Vector3 target = solid.bounds.ClosestPoint(origin), delta = target - origin;
        if (delta.magnitude > (IsDragging ? Mathf.Clamp(reach + .65f, 1.9f, 2.5f) : Mathf.Clamp(reach, 1.25f, 1.8f))) return false;
        int count = Physics.RaycastNonAlloc(origin, delta.normalized, reachHits, delta.magnitude, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var hit = reachHits[i];
            if (!Own(hit.collider) && !hit.transform.IsChildOf(player.transform) && hit.collider.gameObject.scene == gameObject.scene) return false;
        }
        return true;
    }

    bool IsStandingOnStone()
    {
        if (!player || !solid || !movable) return false;
        var cc = player.GetComponent<CharacterController>();
        float radius = cc ? Mathf.Max(.12f, cc.radius * .55f) : .22f;
        Vector3 origin = player.transform.position + Vector3.up * .18f;
        int count = Physics.SphereCastNonAlloc(origin, radius, Vector3.down, groundHits, .48f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var hit = groundHits[i];
            if (Own(hit.collider) && Vector3.Dot(hit.normal, Vector3.up) > .55f) return true;
        }
        return false;
    }

    public bool BeginDrag()
    {
        FindPlayer();
        if (Time.timeScale <= 0 || (active && active != this) || standingOnStone || !CanReach()) return false;
        active = this; IsDragging = true; previousPlayer = player.transform.position; return true;
    }

    public void Release() { IsDragging = false; if (active == this) active = null; }

    public Vector3 MoveWithPlayer(Vector3 delta)
    {
        if (!IsDragging || !solid || !movable || standingOnStone) return Vector3.zero;
        delta.y = 0; if (delta.sqrMagnitude < .000001f) return Vector3.zero;
        var b = solid.bounds;
        Vector3 scale = solid.transform.lossyScale;
        Vector3 half = Vector3.Scale(solid.size * .46f, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        float distance = delta.magnitude, allowed = distance;
        int count = Physics.BoxCastNonAlloc(b.center, half, delta.normalized, moveHits, solid.transform.rotation, distance + .025f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var h = moveHits[i];
            if (Own(h.collider) || (player && h.transform.IsChildOf(player.transform)) || h.collider.gameObject.scene != gameObject.scene) continue;
            if (h.collider.bounds.max.y <= b.min.y + .12f) continue;
            if (h.distance <= .001f && Vector3.Dot(delta.normalized, h.normal) >= -.01f) continue;
            allowed = Mathf.Min(allowed, Mathf.Max(0, h.distance - .025f));
        }
        Vector3 moved = delta.normalized * allowed; movable.position += moved; Physics.SyncTransforms(); return moved;
    }

    void LateUpdate()
    {
        FindPlayer();
        standingOnStone = IsStandingOnStone();
        canReach = Time.timeScale > 0 && !(active && active != this) && CanReach();
        if (Time.timeScale <= 0 || !Held() || !player && IsDragging || player && !player.enabled || standingOnStone) { Release(); return; }
        if (!IsDragging) { if (Held()) BeginDrag(); return; }
        if (!canReach) { Release(); return; }
        Vector3 now = player.transform.position;
        Vector3 delta = Vector3.ClampMagnitude(now - previousPlayer, .3f);
        if (inputs && inputs.move.sqrMagnitude > .01f && Camera.main)
        {
            Vector3 forward = Camera.main.transform.forward, right = Camera.main.transform.right;
            forward.y = right.y = 0;
            Vector3 desired = (forward.normalized * inputs.move.y + right.normalized * inputs.move.x).normalized;
            Vector3 toObject = solid.bounds.center - now; toObject.y = 0;
            Vector3 contact = now + Vector3.up * .85f;
            float gap = Vector3.Distance(contact, solid.bounds.ClosestPoint(contact));
            if (Vector3.Dot(desired, toObject.normalized) > .25f && gap < .75f)
            {
                float pushStep = Mathf.Min(.22f, 2.65f * Time.deltaTime);
                float actual = Vector3.Dot(delta, desired);
                if (actual < pushStep) delta += desired * (pushStep - Mathf.Max(0f, actual));
            }
        }
        MoveWithPlayer(delta); previousPlayer = now;
    }

    void OnDisable() { Release(); }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || Time.timeScale <= 0 || (active && active != this) || !canReach || standingOnStone) return;
        if (promptStyle == null || promptSkin != GUI.skin)
        {
            promptSkin = GUI.skin;
            promptStyle = new GUIStyle(GUI.skin.box) { font = GameTypography.Body, fontSize = 17, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        }
        float width = Mathf.Min(510, Screen.width - 30);
        GUI.Box(new Rect((Screen.width - width) * .5f, Screen.height - 120, width, 52), IsDragging ? "Ande para empurrar ou puxar · Solte [E] para largar" : "Segure [E] e ande para empurrar ou puxar", promptStyle);
    }
}