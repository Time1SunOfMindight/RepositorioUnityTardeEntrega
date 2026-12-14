using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class VenusFortressTrap : MonoBehaviour
{
    public Transform[] spikes;
    public Transform crusher;
    public Renderer warning;
    public Transform checkpoint;
    public float offset;

    private StarterAssets.ThirdPersonController player;
    private MaterialPropertyBlock properties;
    private float nextHit;

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        float phase = Mathf.Repeat(Time.time + offset, 3.1f);
        bool warned = phase >= 1.05f && phase < 1.7f;
        float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.7f, 1.84f, phase)) *
            (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.55f, 2.83f, phase)));
        if (crusher)
        {
            var position = crusher.localPosition;
            position.y = Mathf.Lerp(3.15f, .73f, rise);
            crusher.localPosition = position;
        }

        foreach (var spike in spikes)
        {
            Vector3 position = spike.localPosition;
            position.y = Mathf.Lerp(-.47f, .36f, rise);
            spike.localPosition = position;
        }

        properties ??= new MaterialPropertyBlock();
        var color = warned ? Color.Lerp(new Color(.6f, .19f, .02f), new Color(1f, .62f, .06f), .5f + .5f * Mathf.Sin(Time.time * 22f)) :
            rise > .4f ? new Color(.85f, .08f, .025f) : new Color(.27f, .17f, .07f);
        properties.SetColor("_BaseColor", color);
        properties.SetColor("_EmissionColor", warned ? color * 1.4f : color * .35f);
        warning.SetPropertyBlock(properties);

        if (!player) player = FindAnyObjectByType<StarterAssets.ThirdPersonController>();
        if (rise < .58f || !player || !player.enabled || Time.time < nextHit) return;
        Vector3 local = transform.InverseTransformPoint(player.transform.position);
        if (Mathf.Abs(local.x) > 1.24f || Mathf.Abs(local.z) > .49f || local.y > (crusher ? 2.35f : .67f) || local.y < -.45f) return;
        var health = PlayerStatusHUD.Instance;
        if (!health) return;
        nextHit = Time.time + 1f;
        health.TakeDamage(30f);
        if (health.Health <= 0f)
            VenusDeathScreen.Respawn(player, checkpoint, crusher ? "Esmagado pela armadilha" : "Atingido pelos espinhos");
    }
}
