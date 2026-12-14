using UnityEngine;
using UnityEngine.InputSystem;
public sealed class VenusMineTorch : MonoBehaviour
{
    public GameObject visual;
    public VenusMineEscape escape;
    Transform player;
    readonly RaycastHit[] hits = new RaycastHit[20];
    GUIStyle promptStyle;
    GUISkin promptSkin;
    bool inReach;
    void FindPlayer() { if (!player) { var p = Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>(); if (p) player = p.transform; } }
    bool InReach()
    {
        FindPlayer();
        if (!player || Vector3.Distance(player.position, transform.position) >= 2.4f) return false;
        var origin = player.position + Vector3.up * 1.1f; var target = transform.position + Vector3.up * .15f; var delta = target - origin;
        int count = Physics.RaycastNonAlloc(origin, delta.normalized, hits, delta.magnitude, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++) { var hit = hits[i]; if (hit.collider.gameObject.scene != gameObject.scene || hit.transform.IsChildOf(player) || hit.transform.IsChildOf(transform)) continue; return false; }
        return true;
    }
    public bool TryCollect() { if (VenusJourneyState.HasTorch || Time.timeScale <= 0 || (escape && !escape.CanTakeTorch) || !InReach()) return false; VenusJourneyState.CollectTorch(); VenusPuzzleProgress19.Complete(VenusPuzzle19.Mina); if (visual) visual.SetActive(false); inReach = false; return true; }
    void Update()
    {
        if (visual) visual.SetActive(!VenusJourneyState.HasTorch);
        FindPlayer(); inReach = !VenusJourneyState.HasTorch && Time.timeScale > 0 && !(escape && !escape.CanTakeTorch) && InReach();
        if (!inReach) return;
        if ((Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) || (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame)) TryCollect();
    }
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || !inReach) return;
        if (promptStyle == null || promptSkin != GUI.skin) { promptSkin = GUI.skin; promptStyle = new GUIStyle(GUI.skin.box) { font = GameTypography.Body, fontSize = 18, alignment = TextAnchor.MiddleCenter }; }
        GUI.Box(new Rect((Screen.width - 420) / 2, Screen.height - 125, 420, 52), "[E] Recolher tocha · próximo destino: Fortaleza", promptStyle);
    }
}