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

public static class EclipseVisibility24
{
    public static void Apply(MainMenuController menu)
    {
        if (!menu) return;
        foreach (var button in new[] { menu.startButton, menu.settingsButton })
        {
            if (!button) continue;
            foreach (var graphic in button.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
            {
                if (graphic.name == "Superficie eclipse24" || graphic.name == "Moldura eclipse24" || graphic is TMPro.TMP_Text) graphic.enabled = true;
            }
        }
    }
}
