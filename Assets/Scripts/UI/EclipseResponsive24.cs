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

public static class EclipseResponsive24
{
    static int width, height;
    public static void Update(MainMenuController menu) { if (width == Screen.width && height == Screen.height) return; width = Screen.width; height = Screen.height; Canvas.ForceUpdateCanvases(); EclipseMenu24.Layout(menu); Decorate(menu); }
    public static void Decorate(MainMenuController menu)
    {
        if (!menu || !menu.startButton || !menu.settingsButton) return; foreach (var button in new[] { menu.startButton, menu.settingsButton })
        {
            var surface = button.transform.Find("Superficie eclipse24"); if (!surface) { var go = new GameObject("Superficie eclipse24", typeof(RectTransform), typeof(UnityEngine.UI.Image)); go.transform.SetParent(button.transform, false); go.transform.SetAsFirstSibling(); var r = (RectTransform)go.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; surface = go.transform; var frame = new GameObject("Moldura eclipse24", typeof(RectTransform), typeof(SettingsGoldFrame)); frame.transform.SetParent(button.transform, false); frame.transform.SetAsLastSibling(); var f = (RectTransform)frame.transform; f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = f.offsetMax = Vector2.zero; var graphic = frame.GetComponent<SettingsGoldFrame>(); graphic.Thickness = 1.3f; graphic.color = new Color(1, .74f, .32f, .85f); graphic.raycastTarget = false; }
            foreach (var graphic in button.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) if (!(graphic is UnityEngine.UI.Text) && graphic.name != "Superficie eclipse24" && graphic.name != "Moldura eclipse24") graphic.enabled = false; var image = surface.GetComponent<UnityEngine.UI.Image>(); image.color = Color.white; image.raycastTarget = true; button.targetGraphic = image; var colors = button.colors; colors.normalColor = new Color(.055f, .035f, .015f, .9f); colors.highlightedColor = new Color(.2f, .12f, .04f, 1); colors.selectedColor = colors.highlightedColor; colors.pressedColor = new Color(.34f, .22f, .07f, 1); colors.fadeDuration = .15f; button.colors = colors;
        }
        if (menu.atmosphere && menu.atmosphere.screen) menu.atmosphere.screen.rectTransform.localScale = Vector3.one; EclipseVisibility24.Apply(menu); WorldMenuStyle24.Apply(menu);
    }
}


// Menu visibility normalization after the existing gold style initializes.
