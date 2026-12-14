using UnityEngine;

/// <summary>Shared typography for the lock, battle HUD and conversations.</summary>
public static class GuardianUIFonts
{
    static Font title,body,strong;
    public static Font Title => title!=null?title:title=Load("Blosta","Title",new[]{"Italiana","Georgia","Times New Roman"});
    public static Font Body => body!=null?body:body=Load("MyriadCondensed","Body",new[]{"Nunito","Segoe UI","Arial"});
    public static Font BodyStrong => strong!=null?strong:strong=Load("OpunMaiSemiBold","BodyStrong",new[]{"Nunito","Segoe UI","Arial"});
    static Font Load(string resource,string fallback,string[] preferred)
    {
        Font embedded=Resources.Load<Font>("GuardianFonts/"+resource) ?? Resources.Load<Font>("GuardianFonts/"+fallback);
        if(embedded!=null)return embedded;
        var installed=Font.GetOSInstalledFontNames();
        foreach(string candidate in preferred)foreach(string present in installed)
            if(string.Equals(candidate,present,System.StringComparison.OrdinalIgnoreCase)){
                var font=Font.CreateDynamicFontFromOSFont(present,64);
                font.hideFlags=HideFlags.DontSave;return font;
            }
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

}
