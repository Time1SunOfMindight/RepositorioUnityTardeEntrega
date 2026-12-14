using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class Terra2PuzzlePreview
{
    static double ready,next;
    static Terra2PuzzlePreview()
    {
        ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Request;
        EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Terra2.PuzzlePreview",false)){next=EditorApplication.timeSinceStartup+2;EditorApplication.update+=Show;}};
    }
    static void Request()
    {
        if(!File.Exists("Logs/Terra2Puzzle-preview.request")){EditorApplication.update-=Request;return;}
        if(EditorApplication.timeSinceStartup<ready||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isUpdating||EditorApplication.isCompiling)return;
        EditorApplication.update-=Request;File.Delete("Logs/Terra2Puzzle-preview.request");EditorSceneManager.OpenScene("Assets/Scenes/FaseTerra2.unity");SessionState.SetBool("Terra2.PuzzlePreview",true);EditorApplication.isPlaying=true;
    }
    static void Show()
    {
        if(EditorApplication.timeSinceStartup<next)return;EditorApplication.update-=Show;SessionState.SetBool("Terra2.PuzzlePreview",false);
        var puzzle=UnityEngine.Object.FindAnyObjectByType<Terra2MoleculePuzzle>();var player=UnityEngine.Object.FindAnyObjectByType<Terra2Combat>();var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=new Vector3(-29,5.12f,34);cc.enabled=true;puzzle.Open();
    }
}
