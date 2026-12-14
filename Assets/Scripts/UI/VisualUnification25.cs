using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Unity.VisualScripting.Antlr3.Runtime;
using static UnityEngine.Audio.GeneratorInstance;
using static TMPro.SpriteAssetUtilities.TexturePacker_JsonArray;

using UnityEngine.Analytics;
using static Unity.Burst.Intrinsics.X86;
using Unity.VisualScripting;


using TMPro;


#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

public sealed class VisualUnification25 : MonoBehaviour
{
    readonly System.Collections.Generic.HashSet<UnityEngine.UI.Button> styled = new System.Collections.Generic.HashSet<UnityEngine.UI.Button>();
    bool initializedScene;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Boot() { var g = new GameObject("Identidade visual dourada"); DontDestroyOnLoad(g); g.AddComponent<VisualUnification25>(); }
    void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; ApplySceneStyles(); }
    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }
    void OnSceneLoaded(Scene scene, LoadSceneMode mode) { initializedScene = false; styled.Clear(); ApplySceneStyles(); }
    void ApplySceneStyles()
    {
        if (initializedScene) return;
        var menu = FindAnyObjectByType<MainMenuController>();
        foreach (var button in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include))
            if (!WorldMenuStyle24.IsArtworkButton(menu, button))
                StyleButton(button);
        foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include)) StylePuzzleCanvas(canvas);
        initializedScene = true;
    }
    void LateUpdate()
    {
        var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
        if (!menu || !menu.atmosphere || !menu.atmosphere.screen || WorldMenuStyle24.UsesArtwork(menu)) return;
        var c = (RectTransform)menu.mainPanel.transform.parent;
        var r = menu.atmosphere.screen.rectTransform;
        float fit = Mathf.Min(c.rect.width / 1600, c.rect.height / 800);
        var wanted = new Vector2(1600, 800) * fit;
        if ((r.sizeDelta - wanted).sqrMagnitude < .1f && r.anchoredPosition.sqrMagnitude < .1f) return;
        r.sizeDelta = wanted; r.anchoredPosition = Vector2.zero;
        foreach (var button in new[] { menu.startButton, menu.settingsButton })
        {
            if (!button) continue;
            var br = (RectTransform)button.transform;
            br.anchoredPosition = new Vector2(button == menu.startButton ? -205 : 205, -c.rect.height * .265f);
        }
    }
    void StyleButton(UnityEngine.UI.Button button)
    {
        if (!button || !styled.Add(button)) return;
        var rect = (RectTransform)button.transform;
        foreach (var graphic in button.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
            if (!(graphic is UnityEngine.UI.Text) && !(graphic is TMPro.TMP_Text)) graphic.enabled = false;
        var bg = new GameObject("Superficie preta 25", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
        bg.transform.SetParent(rect, false); bg.transform.SetAsFirstSibling();
        var rr = (RectTransform)bg.transform; rr.anchorMin = Vector2.zero; rr.anchorMax = Vector2.one; rr.offsetMin = rr.offsetMax = Vector2.zero;
        bg.GetComponent<UnityEngine.UI.Image>().color = new Color(.025f, .022f, .015f, .96f);
        var edge = new GameObject("Ouro lapidado 25", typeof(RectTransform), typeof(CanvasRenderer), typeof(SettingsGoldFrame));
        edge.transform.SetParent(rect, false); edge.transform.SetAsLastSibling();
        var er = (RectTransform)edge.transform; er.anchorMin = Vector2.zero; er.anchorMax = Vector2.one; er.offsetMin = er.offsetMax = Vector2.zero;
        var frame = edge.GetComponent<SettingsGoldFrame>(); frame.Thickness = button.name.StartsWith("Mol") ? 5 : 3; frame.raycastTarget = false; button.targetGraphic = frame;
        var colors = UnityEngine.UI.ColorBlock.defaultColorBlock; colors.highlightedColor = colors.selectedColor = new Color(1, .93f, .6f); colors.pressedColor = new Color(.7f, .52f, .2f); button.colors = colors;
        foreach (var label in button.GetComponentsInChildren<UnityEngine.UI.Text>(true)) { label.color = Color.white; label.font = GameTypography.Subtitle; }
    }
    void StylePuzzleCanvas(Canvas canvas)
    {
        if (!canvas || canvas.name != "Puzzle / interface") return;
        foreach (var label in canvas.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            if (label.name.StartsWith("T")) { label.color = new Color(1, .9f, .6f); label.font = GameTypography.Title; }
        foreach (var panel in canvas.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            if (panel.name.StartsWith("Puzzle das"))
            {
                panel.color = new Color(.035f, .035f, .032f, .99f);
                if (panel.transform.Find("Moldura do painel 25")) continue;
                var edge = new GameObject("Moldura do painel 25", typeof(RectTransform), typeof(CanvasRenderer), typeof(SettingsGoldFrame));
                edge.transform.SetParent(panel.transform, false);
                var rect = (RectTransform)edge.transform; rect.anchorMin = new Vector2(.035f, .025f); rect.anchorMax = new Vector2(.965f, .975f); rect.offsetMin = rect.offsetMax = Vector2.zero;
                var frame = edge.GetComponent<SettingsGoldFrame>(); frame.Thickness = 4; frame.raycastTarget = false;
            }
    }
}