using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class VenusTunnelFade : MonoBehaviour
{
    private const int OverlayOrder = 32760;
    private static bool running;
    private static VenusTunnelFade arrivalCover;
    private Image panel;

    public static float LastOpaqueAlpha { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        running = false;
        arrivalCover = null;
        LastOpaqueAlpha = 0f;
    }

    public static void Begin(string scene)
    {
        if (running)
            return;

        running = true;
        LastOpaqueAlpha = 1f;
        var overlay = Create("Escurecimento da passagem", 1f, OverlayOrder);
        DontDestroyOnLoad(overlay.gameObject);
        overlay.StartCoroutine(overlay.Transition(scene));
    }

    public static IEnumerator CoverLoadingExit()
    {
        var overlay = Create("Escurecimento após loading", 0f, OverlayOrder);
        yield return overlay.FadeTo(1f, .34f);
        // The loading scene owns this overlay until activation of the destination.
    }

    public static void CoverArrival()
    {
        if (!arrivalCover)
            arrivalCover = Create("Escurecimento da chegada", 1f, OverlayOrder + 1);
    }

    public static void RevealArrival()
    {
        if (!arrivalCover)
            return;

        arrivalCover.StartCoroutine(arrivalCover.Reveal());
        arrivalCover = null;
    }

    private static VenusTunnelFade Create(string name, float alpha, int order)
    {
        var root = new GameObject(name, typeof(Canvas));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;

        var child = new GameObject("Tela preta", typeof(RectTransform), typeof(Image));
        child.transform.SetParent(root.transform, false);
        var rect = child.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        var overlay = root.AddComponent<VenusTunnelFade>();
        overlay.panel = child.GetComponent<Image>();
        overlay.panel.raycastTarget = false;
        overlay.SetAlpha(alpha);
        return overlay;
    }

    private IEnumerator Transition(string scene)
    {
        var player = FindAnyObjectByType<StarterAssets.ThirdPersonController>();
        var follow = FindAnyObjectByType<SimpleFollowCamera>();
        bool playerEnabled = player && player.enabled;
        bool followEnabled = follow && follow.enabled;
        if (player) player.enabled = false;
        if (follow) follow.enabled = false;

        try
        {
            yield return null;
            LastOpaqueAlpha = panel.color.a;
            yield return null;
            yield return SceneManager.LoadSceneAsync(scene);
            if (scene == "Loading")
                yield return FadeTo(0f, .38f);
        }
        finally
        {
            if (player) player.enabled = playerEnabled;
            if (follow) follow.enabled = followEnabled;
            running = false;
            Destroy(gameObject);
        }
    }

    private IEnumerator Reveal()
    {
        yield return FadeTo(0f, .62f);
        Destroy(gameObject);
    }

    private IEnumerator FadeTo(float target, float duration)
    {
        float start = panel.color.a;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            SetAlpha(Mathf.SmoothStep(start, target, elapsed / duration));
            yield return null;
        }

        SetAlpha(target);
    }

    private void SetAlpha(float alpha) => panel.color = new Color(0f, 0f, 0f, alpha);
}
