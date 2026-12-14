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

public static class EclipseMenu24
{
    public static void Layout(MainMenuController menu)
    {
        if (!menu || !menu.mainPanel || !menu.atmosphere || !menu.atmosphere.screen) return;
        var panel = (RectTransform)menu.mainPanel.transform; panel.anchorMin = Vector2.zero; panel.anchorMax = Vector2.one; panel.offsetMin = panel.offsetMax = Vector2.zero; var canvas = panel.parent as RectTransform;
        foreach (Transform child in panel) if (child != menu.startButton.transform && child != menu.settingsButton.transform && child.name != "Assinatura eclipse 24") child.gameObject.SetActive(false);
        foreach (var text in canvas.GetComponentsInChildren<UnityEngine.UI.Text>(true)) if (text.transform.parent == canvas && (text.name.StartsWith("Rodap") || text.name == "Linha superior")) text.gameObject.SetActive(false);
        var divider = canvas.Find("Linha superior"); if (divider) divider.gameObject.SetActive(false);
        var screen = menu.atmosphere.screen; screen.material = null; screen.color = Color.white; screen.uvRect = new Rect(0, 0, 1, 1); var rect = screen.rectTransform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); float w = canvas.rect.width, h = canvas.rect.height; float scale = Mathf.Min(w / 1600f, Mathf.Max(200, h - 165) / 800f); rect.sizeDelta = new Vector2(1600, 800) * scale; rect.anchoredPosition = new Vector2(0, 65);
        var bg = canvas.Find("Fundo preto eclipse 24"); if (!bg) { var go = new GameObject("Fundo preto eclipse 24", typeof(RectTransform), typeof(UnityEngine.UI.Image)); go.transform.SetParent(canvas, false); go.transform.SetAsFirstSibling(); var br = (RectTransform)go.transform; br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero; var image = go.GetComponent<UnityEngine.UI.Image>(); image.color = new Color(.006f, .004f, .003f, 1); image.raycastTarget = false; }
        var buttons = new[] { menu.startButton, menu.settingsButton }; for (int i = 0; i < buttons.Length; i++) { var b = buttons[i]; var r = (RectTransform)b.transform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, 0); r.sizeDelta = new Vector2(320, 62); r.anchoredPosition = new Vector2(i == 0 ? -180 : 180, 70); var label = b.GetComponentInChildren<UnityEngine.UI.Text>(true); if (label) { label.text = i == 0 ? "INICIAR JORNADA" : "CONFIGURAÇÕES"; label.fontSize = 23; label.color = new Color(1, .91f, .72f); label.resizeTextForBestFit = true; label.resizeTextMinSize = 16; label.resizeTextMaxSize = 23; } var colors = b.colors; colors.normalColor = Color.white; colors.highlightedColor = new Color(1, .88f, .55f); colors.selectedColor = colors.highlightedColor; colors.pressedColor = new Color(.72f, .5f, .18f); b.colors = colors; }
    }
}
