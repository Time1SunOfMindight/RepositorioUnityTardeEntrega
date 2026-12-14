using System.Collections;
using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class VenusDeathScreen : MonoBehaviour
{
    private static VenusDeathScreen activeScreen;

    public static void Respawn(ThirdPersonController player, Transform checkpoint, string cause)
    {
        if (activeScreen || !Application.isPlaying) return;
        var scene = player ? player.gameObject.scene : SceneManager.GetActiveScene();
        var canvas = new GameObject("Tela de morte de Vênus", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        SceneManager.MoveGameObjectToScene(canvas, scene);
        activeScreen = canvas.AddComponent<VenusDeathScreen>();
        activeScreen.StartCoroutine(activeScreen.Present(player, checkpoint, scene.name, cause));
    }

    private IEnumerator Present(ThirdPersonController player, Transform checkpoint, string scene, string cause)
    {
        var status = PlayerStatusHUD.Instance;
        if (status && status.Health > 0f) status.TakeDamage(status.MaxHealth);
        bool movementEnabled = player && player.enabled;
        var dodge = player ? player.GetComponent<Terra2Dodge>() : null;
        bool dodgeEnabled = dodge && dodge.enabled;
        if (player)
        {
            player.ResetInteractionLocomotion();
            player.enabled = false;
        }
        if (dodge) dodge.enabled = false;
        Time.timeScale = 0f;

        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;
        var scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        var group = GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.alpha = 0f;
        Panel(transform, new Color(.018f, .011f, .019f), 0f, 1f);
        Panel(transform, new Color(.078f, .025f, .024f), .18f, .39f);
        Panel(transform, new Color(.61f, .27f, .14f), .39f, .393f);
        Label("VOCÊ MORREU", GameTypography.Title, 104, .54f, .73f, new Color(1f, .72f, .48f));
        Label(cause, GameTypography.Subtitle, 36, .48f, .55f, Color.white);
        Label("VOCÊ SABIA?", GameTypography.Subtitle, 30, .31f, .38f, new Color(1f, .72f, .48f));
        string fact = LoadingManager.FactFor(scene);
        Label(fact, GameTypography.Body, 34, .19f, .32f, Color.white);
        var hint = Label("Enter / A  •  Tentar de novo", GameTypography.Subtitle, 27, .055f, .14f, Color.white);
        hint.gameObject.SetActive(false);

        float elapsed = 0f;
        while (elapsed < 9f)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .35f));
            if (elapsed >= 3.5f)
            {
                hint.gameObject.SetActive(true);
                if (Keyboard.current?.enterKey.wasPressedThisFrame == true ||
                    Gamepad.current?.buttonSouth.wasPressedThisFrame == true) break;
            }
            yield return null;
        }

        if (status) status.Heal(status.MaxHealth);
        if (!checkpoint || !player)
        {
            yield return SceneManager.LoadSceneAsync(scene);
            yield break;
        }

        var controller = player.GetComponent<CharacterController>();
        bool controllerEnabled = controller && controller.enabled;
        if (controller) controller.enabled = false;
        player.transform.SetPositionAndRotation(checkpoint.position, checkpoint.rotation);
        if (controller) controller.enabled = controllerEnabled;
        player.ResetInteractionLocomotion();
        player.enabled = movementEnabled;
        if (dodge) dodge.enabled = dodgeEnabled;
        for (float t = 0f; t < .3f; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / .3f;
            yield return null;
        }
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (activeScreen != this) return;
        activeScreen = null;
        Time.timeScale = 1f;
    }

    private static void Panel(Transform parent, Color color, float bottom, float top)
    {
        var panel = new GameObject("Faixa", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        panel.transform.SetParent(parent, false);
        Position(panel.rectTransform, 0f, 1f, bottom, top);
        panel.color = color;
        panel.raycastTarget = false;
    }

    private Text Label(string content, Font font, int size, float bottom, float top, Color color)
    {
        var label = new GameObject(content, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(transform, false);
        Position(label.rectTransform, .085f, .915f, bottom, top);
        label.font = font ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = size;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 16;
        label.resizeTextMaxSize = size;
        label.alignment = TextAnchor.MiddleCenter;
        label.text = content;
        label.color = color;
        label.raycastTarget = false;
        return label;
    }

    private static void Position(RectTransform rect, float left, float right, float bottom, float top)
    {
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}

