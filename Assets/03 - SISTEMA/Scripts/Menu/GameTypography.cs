using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

internal static class GameTypography
{
    internal static Font Title { get; } = Resources.Load<Font>("Fonts/Nunito-Bold")
        ?? Resources.Load<Font>("Fonts/SourceSans3");
    internal static Font Subtitle { get; } = Resources.Load<Font>("Fonts/Nunito-Bold")
        ?? Resources.Load<Font>("Fonts/Nunito-Bold");
    internal static Font Body { get; } = Resources.Load<Font>("Fonts/SourceSans3")
        ?? Resources.Load<Font>("Fonts/SourceSans3");

    internal static readonly Color Orange = new Color32(255, 146, 51, 255);
    internal static readonly Color Peach = new Color32(255, 197, 148, 150);
    internal static readonly Color DarkInk = new Color32(38, 27, 25, 255);

    static GUISkin buttonSkin;
    static GUIStyle buttonStyle;

    internal static GUIStyle ButtonStyle
    {
        get
        {
            if (buttonStyle == null || buttonSkin != GUI.skin)
            {
                buttonSkin = GUI.skin;
                buttonStyle = new GUIStyle(buttonSkin.button) { font = Subtitle };
            }
            return buttonStyle;
        }
    }

    static TMP_FontAsset titleAsset;
    static TMP_FontAsset subtitleAsset;
    internal static TMP_FontAsset SubtitleSdf => Subtitle != null ? GetAsset(Subtitle, ref subtitleAsset) : null;
    static TMP_FontAsset bodyAsset;

    internal static void Apply(Text text)
    {
        var font = Select(text, text.font);
        if (font == null || text.font == font)
            return;

        text.font = font;
        if (text.text == "SUN OF MIDNIGHT")
        {
            text.color = Color.white;
            var glow = text.GetComponent<Outline>() ?? text.gameObject.AddComponent<Outline>();
            glow.effectColor = Peach;
            glow.effectDistance = new Vector2(0.55f, -0.55f);
        }
        else if (text.text == "recayd studios" || text.text == "Um instante entre as estrelas")
        {
            text.color = Orange;
        }
    }

    internal static TMP_FontAsset FontSdf(Font font)
    {
        if (font == null) return TMP_Settings.defaultFontAsset;
        if (font == Title) return GetAsset(font, ref titleAsset);
        if (font == Subtitle) return GetAsset(font, ref subtitleAsset);
        if (font == Body) return GetAsset(font, ref bodyAsset);
        return null;
    }

    internal static void Apply(TMP_Text text)
    {
        var font = Select(text, (titleAsset != null && text.font == titleAsset) || IsPreviousTitleFont(text.font) ? Title : null);
        if (font == null)
            return;

        var asset = font == Title ? GetAsset(font, ref titleAsset)
            : font == Subtitle ? GetAsset(font, ref subtitleAsset)
            : GetAsset(font, ref bodyAsset);

        if (asset != null && text.font != asset)
            text.font = asset;
    }

    internal static void Apply(TextMesh text)
    {
        var font = Select(text, text.font);
        if (font == null || text.font == font)
            return;

        text.font = font;
        if (text.TryGetComponent<MeshRenderer>(out var renderer))
            renderer.sharedMaterial = font.material;
    }

    static bool IsPreviousTitleFont(UnityEngine.Object font)
    {
        return font != null && (font.name.IndexOf("Romanus", StringComparison.OrdinalIgnoreCase) >= 0 || font.name.IndexOf("Blosta", StringComparison.OrdinalIgnoreCase) >= 0 || font.name.IndexOf("Italiana", StringComparison.OrdinalIgnoreCase) >= 0 || font.name.IndexOf("Orbitron", StringComparison.OrdinalIgnoreCase) >= 0 || font.name.IndexOf("Ramadhan", StringComparison.OrdinalIgnoreCase) >= 0);
    }

    static Font Select(Component label, Font current)
    {
        var name = label.name;
        if (name.StartsWith("Título", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("Titulo", StringComparison.OrdinalIgnoreCase)
            || name.Equals("Title", StringComparison.OrdinalIgnoreCase)
            || name == "Destino" || name == "PAUSA"
            || (current != null && current == Title) || IsPreviousTitleFont(current))
            return Title;

        if ((current != null && (current.name.IndexOf("Opun-Mai", StringComparison.OrdinalIgnoreCase) >= 0 || current.name.IndexOf("Myriad-Condensed", StringComparison.OrdinalIgnoreCase) >= 0)) || name.StartsWith("Subtítulo", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("Subtitulo", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("Subtitle", StringComparison.OrdinalIgnoreCase)
            || name == "Legenda" || name == "Texto da curiosidade" || name == "Um instante entre as estrelas"
            || name == "VIDA" || name == "PACIÊNCIA" || name == "100%" || name == "Vida e esquiva"
            || label.GetComponentInParent<Button>(true) != null)
            return Subtitle;

        return Body;
    }

    static TMP_FontAsset GetAsset(Font font, ref TMP_FontAsset asset)
    {
        if (asset != null)
            return asset;

        asset = TMP_FontAsset.CreateFontAsset(font, 112, 11, GlyphRenderMode.SDFAA_HINTED, 1024, 1024);
        if (asset != null) asset.name = font.name + " SDF";
        if (asset != null && TMP_Settings.defaultFontAsset != null)
            asset.fallbackFontAssetTable = new List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
        return asset;
    }
}


