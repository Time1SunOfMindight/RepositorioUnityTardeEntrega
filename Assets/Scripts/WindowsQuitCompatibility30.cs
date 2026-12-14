using System;
using System.Collections;
using System.IO;
using UnityEngine;

// Windows compatibility: bypass the native Unity accessibility shutdown crash after saving.
// It runs only after the player explicitly requests closing the game.
public sealed class WindowsQuitCompatibility30 : MonoBehaviour
{
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    static WindowsQuitCompatibility30 instance;
    bool closing;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        if(instance)return;
        var root=new GameObject("Windows shutdown compatibility");
        DontDestroyOnLoad(root);instance=root.AddComponent<WindowsQuitCompatibility30>();
    }
    void Awake(){Application.wantsToQuit+=RequestQuit;}
    void OnDestroy(){Application.wantsToQuit-=RequestQuit;}
    bool RequestQuit()
    {
        if(!closing){closing=true;StartCoroutine(SaveAndExit());}
        return false;
    }
    IEnumerator SaveAndExit()
    {
        // Flush the same saves used by the campaign before terminating this process.
        try{CampaignProgress26.Save();PlayerPrefs.Save();}
        catch(Exception error){Debug.LogException(error);}
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        yield return null;
        yield return new WaitForSecondsRealtime(.15f);
        File.WriteAllText(Path.Combine(Application.persistentDataPath,"last-clean-exit.txt"),DateTime.UtcNow.ToString("O")+" Saved campaign and preferences before compatibility exit.");
        Environment.Exit(0);
    }
#endif
}
