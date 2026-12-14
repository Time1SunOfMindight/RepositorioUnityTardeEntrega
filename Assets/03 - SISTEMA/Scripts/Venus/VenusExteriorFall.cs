using UnityEngine;
using StarterAssets;

public sealed class VenusExteriorFall : MonoBehaviour
{
    public ThirdPersonController player;
    public float lethalHeight = .72f;
    bool restarting;

    void Update()
    {
        if (restarting || !player || !player.enabled || Time.timeScale <= 0f ||
            VenusStructureDoor.HasPendingArrival || player.transform.position.y > lethalHeight) return;
        restarting = true;
        VenusDeathScreen.Respawn(player, null, "Queda nas ruínas de Vênus");
    }
}
