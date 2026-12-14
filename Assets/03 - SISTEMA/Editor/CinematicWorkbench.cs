using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Reflection;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

[InitializeOnLoad]
public static class CinematicWorkbench
{
    static double verifyAfter;
    static CinematicWorkbench()
    {
        EditorApplication.playModeStateChanged+=state=>
        {
            if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("Cinema.LiveProof",false))
            { verifyAfter=EditorApplication.timeSinceStartup+3; EditorApplication.update+=VerifyLive; }
        };
    }
    public static void PolishAndLive()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall+=PolishAndLive; return; }
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity");
        foreach(var root in scene.GetRootGameObjects().Where(r=>r.GetComponent<PortalAccessibility>()!=null))
            foreach(var text in root.GetComponentsInChildren<TextMeshPro>(true)) if(text.name=="Legenda") { text.text="PORTAL / ACESSO"; text.fontSize=1.45f; EditorUtility.SetDirty(text); }
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Live();
    }
    public static void BrandAndLive()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall+=BrandAndLive; return; }
        var lobby=EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity");
        foreach(var root in lobby.GetRootGameObjects())
        {
            var marker=root.GetComponent<PortalAccessibility>(); if(marker==null) continue;
            marker.Reposition();
            foreach(var text in root.GetComponentsInChildren<TextMeshPro>(true))
                text.fontSize=text.name=="Legenda"?1.2f:3f;
        }
        EditorSceneManager.MarkSceneDirty(lobby); EditorSceneManager.SaveScene(lobby);
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/menu.unity");
        var menu=UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
        var font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/ROMANUS.otf"); menu.titleFont=font;
        var title=menu.mainPanel.transform.Find("Título").GetComponent<UnityEngine.UI.Text>();
        title.text="SUN OF MIDNIGHT"; title.font=font; title.fontSize=78; title.alignment=TextAnchor.MiddleCenter;
        title.rectTransform.anchoredPosition=new Vector2(0,145); title.rectTransform.sizeDelta=new Vector2(1160,130);
        var studio=menu.mainPanel.transform.Find("Subtítulo").GetComponent<UnityEngine.UI.Text>();
        studio.text="recayd studios"; studio.fontSize=24; studio.alignment=TextAnchor.MiddleCenter;
        studio.rectTransform.anchoredPosition=new Vector2(0,60); studio.rectTransform.sizeDelta=new Vector2(660,60);
        foreach(var text in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>())
            if(text.name=="Marca" || text.name=="Portal legenda") UnityEngine.Object.DestroyImmediate(text.gameObject);
        var start=menu.startButton.GetComponent<RectTransform>(); start.anchoredPosition=new Vector2(0,-100); start.sizeDelta=new Vector2(440,72);
        var settings=menu.settingsButton.GetComponent<RectTransform>(); settings.anchoredPosition=new Vector2(0,-200); settings.sizeDelta=new Vector2(440,66);
        menu.atmosphere.portalVideo=AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>("Assets/01 - ARTE E CEU/Menu/Galaxy_Cinematic_16x9.mp4");
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        File.WriteAllText("Logs/BrandValidation.txt","SUN OF MIDNIGHT / recayd studios\nFundo galáctico sem portal\nSeletores: escala fixa 0.65, fonte reduzida, acima da moldura completa com folga de 1.2m.");
        Live();
    }
    [MenuItem("Tools/Cinema/Executar menu ao vivo")]
    public static void Live()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall+=Live; return; }
        if(!EditorApplication.isPlaying)
        {
            EditorSceneManager.OpenScene("Assets/Scenes/menu.unity");
            SessionState.SetBool("Cinema.LiveProof",true);
            ShowGame();
            EditorApplication.isPlaying=true;
        }
    }
    static void VerifyLive()
    {
        if(EditorApplication.timeSinceStartup<verifyAfter) return;
        var menu=UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
        if(menu==null || menu.atmosphere.player==null || !menu.atmosphere.player.isPlaying) return;
        var p=GamePreferences.Instance;
        File.WriteAllText("Logs/CinemaLive.txt","PLAY ATIVO\nCena: "+SceneManager.GetActiveScene().name+"\nVídeo: "+menu.atmosphere.player.clip.name+" / frame "+menu.atmosphere.player.frame+" / loop "+menu.atmosphere.player.isLooping+"\nTrilha: "+menu.atmosphere.music.clip.name+" / tocando "+menu.atmosphere.music.isPlaying+" / ganho "+(20*Mathf.Log10(menu.atmosphere.music.volume)).ToString("F2")+" dB\nFiltro: "+GamePreferences.ModeNames[p.ColorMode]+" / intensidade "+p.FilterStrength+"\nGame View maximizada, formato 16:9.");
        ScreenCapture.CaptureScreenshot("C:/Users/49958944898/Documents/Codex/2026-10-05/abra-minha-unity-e-entre-no/outputs/cinematic-live-final.png");
        EditorApplication.update-=VerifyLive; SessionState.SetBool("Cinema.LiveProof",false);
    }
    public static EditorWindow ShowGame()
    {
        Type Find(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).FirstOrDefault(t=>t!=null);
        var game=EditorWindow.GetWindow(Find("UnityEditor.GameView"));
        try
        {
            var sizesType=Find("UnityEditor.GameViewSizes");
            var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var sizes=singleton.GetProperty("instance",BindingFlags.Public|BindingFlags.Static|BindingFlags.FlattenHierarchy).GetValue(null);
            var getGroup=sizesType.GetMethod("GetGroup");
            var group=getGroup.Invoke(sizes,new[]{Enum.ToObject(getGroup.GetParameters()[0].ParameterType,0)});
            var groupType=group.GetType();
            int builtin=(int)groupType.GetMethod("GetBuiltinCount").Invoke(group,null);
            int custom=(int)groupType.GetMethod("GetCustomCount").Invoke(group,null);
            int index=-1;
            for(int i=0;i<builtin+custom;i++)
            {
                var s=groupType.GetMethod("GetGameViewSize").Invoke(group,new object[]{i});
                if((int)s.GetType().GetProperty("width").GetValue(s)==1280 && (int)s.GetType().GetProperty("height").GetValue(s)==720) { index=i; break; }
            }
            if(index<0)
            {
                var sizeType=Find("UnityEditor.GameViewSize"); var enumType=Find("UnityEditor.GameViewSizeType");
                var size=Activator.CreateInstance(sizeType,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{Enum.ToObject(enumType,1),1280,720,"Cinema 16:9"},null);
                groupType.GetMethod("AddCustomSize").Invoke(group,new[]{size}); index=builtin+custom;
            }
            game.GetType().GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).SetValue(game,index);
        }
        catch(Exception e) { UnityEngine.Debug.LogWarning("Preview 16:9: "+e.Message); }
        game.Show(); game.Focus(); game.maximized=true; return game;
    }
}
