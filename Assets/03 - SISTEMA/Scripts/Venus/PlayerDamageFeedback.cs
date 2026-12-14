using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(AudioSource))]
public sealed class PlayerDamageFeedback : MonoBehaviour
{
    const float PulseDuration = .62f;
    const float CriticalHealth = .25f;

    RawImage vignette;
    Texture2D mask;
    AudioSource heartbeat;
    AudioClip heartbeatClip;
    float pulseUntil;
    float nextBeat;

    public void Build(Transform canvas)
    {
        var overlay = new GameObject("Bordas de dano", typeof(RectTransform), typeof(RawImage));
        var rect = (RectTransform)overlay.transform;
        rect.SetParent(canvas, false);
        rect.SetAsFirstSibling();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        vignette = overlay.GetComponent<RawImage>();
        vignette.texture = mask = CreateMask();
        vignette.raycastTarget = false;
        vignette.enabled = false;

        heartbeat = GetComponent<AudioSource>();
        GamePreferences.RouteEffects(heartbeat);
        heartbeat.playOnAwake = false;
        heartbeat.spatialBlend = 0;
        heartbeatClip = CreateHeartbeat();
    }

    public void Pulse()
    {
        pulseUntil = Time.unscaledTime + PulseDuration;
    }

    public void ResetFeedback()
    {
        pulseUntil = 0;
        vignette.enabled = false;
        StopHeartbeat();
    }

    public void ShowHealth(float health, bool discreteHealth)
    {
        float now = Time.unscaledTime;
        float pulse = Mathf.Clamp01((pulseUntil - now) / PulseDuration);
        float redness = .66f * Mathf.Pow(1f - health, 1.55f) + .46f * pulse * pulse;
        vignette.enabled = redness > .005f;
        if (vignette.enabled)
            vignette.color = new Color(1, 1, 1, Mathf.Min(.9f, redness));

        float threshold = discreteHealth ? 1f / 3f : CriticalHealth;
        if (health <= 0f || health > threshold || Time.timeScale == 0f)
        {
            StopHeartbeat();
            return;
        }

        if (now < nextBeat) return;
        float urgency = 1f - health / threshold;
        heartbeat.PlayOneShot(heartbeatClip, Mathf.Lerp(.45f, .8f, urgency));
        nextBeat = now + Mathf.Lerp(.95f, .54f, urgency);
    }

    void StopHeartbeat()
    {
        if (heartbeat.isPlaying) heartbeat.Stop();
        nextBeat = 0;
    }

    static Texture2D CreateMask()
    {
        const int size = 256;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Vinheta de dano";
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = x / (size - 1f);
            float v = y / (size - 1f);
            float distanceX = Mathf.Min(u, 1 - u);
            float distanceY = Mathf.Min(v, 1 - v);
            float variation = Mathf.PerlinNoise(u * 7 + 1.3f, v * 7 + 4.1f);
            float grain = Mathf.PerlinNoise(u * 83, v * 83);
            float side = 1 - Mathf.SmoothStep(0, 1, distanceX / Mathf.Lerp(.11f, .20f, variation));
            float end = 1 - Mathf.SmoothStep(0, 1, distanceY / Mathf.Lerp(.07f, .15f, variation));
            float opacity = (1 - (1 - side) * (1 - end)) * Mathf.Lerp(.72f, 1f, grain);
            pixels[y * size + x] = new Color32(
                (byte)Mathf.Lerp(96, 180, variation), 6, 13, (byte)(255 * opacity));
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    static AudioClip CreateHeartbeat()
    {
        const int sampleRate = 44100;
        var samples = new float[(int)(sampleRate * .42f)];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / sampleRate;
            samples[i] = Thump(t, 52f) * .74f + Thump(t - .145f, 66f) * .48f;
        }
        var clip = AudioClip.Create("Batida de coração", samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    static float Thump(float t, float frequency)
    {
        if (t < 0) return 0;
        float envelope = Mathf.Clamp01(t / .012f) * Mathf.Exp(-t * 28f);
        return envelope * (Mathf.Sin(2 * Mathf.PI * frequency * t)
                         + .25f * Mathf.Sin(4 * Mathf.PI * frequency * t));
    }

    void OnDestroy()
    {
        Release(mask);
        Release(heartbeatClip);
    }

    static void Release(Object asset)
    {
        if (!asset) return;
        if (Application.isPlaying) Destroy(asset);
        else DestroyImmediate(asset);
    }
}



