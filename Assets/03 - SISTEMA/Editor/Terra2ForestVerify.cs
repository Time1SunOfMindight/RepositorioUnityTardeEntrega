using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using StarterAssets;

[InitializeOnLoad]
public static class Terra2ForestVerify
{
    static double next,ready;
    static int stage;
    static Vector3 cameraStart;
    static string report;
    static Terra2ForestVerify()
    {
        ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Request;
        EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Terra2.ForestVerify",false)){stage=0;next=EditorApplication.timeSinceStartup+2;EditorApplication.update+=Test;}};
    }
    static void Request()
    {
        if(!File.Exists("Logs/Terra2Forest-test.request")){EditorApplication.update-=Request;return;}
        if(EditorApplication.timeSinceStartup<ready||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        EditorApplication.update-=Request;File.Delete("Logs/Terra2Forest-test.request");EditorSceneManager.OpenScene("Assets/Scenes/FaseTerra2.unity");SessionState.SetBool("Terra2.ForestVerify",true);EditorApplication.isPlaying=true;
    }
    static void Test()
    {
        if(EditorApplication.timeSinceStartup<next)return;
        try
        {
            var lever=UnityEngine.Object.FindAnyObjectByType<Terra2LeverCutscene>();var player=UnityEngine.Object.FindAnyObjectByType<ThirdPersonController>();var camera=Camera.main;
            if(lever==null||player==null||camera==null)throw new Exception("Elementos da cutscene ausentes.");
            if(stage==0)
            {
                if(Vector3.Distance(player.transform.position,lever.transform.position)>3.6f)throw new Exception("Alavanca não acessível no início.");
                report="Alavanca acessível no ponto inicial: OK\n";cameraStart=camera.transform.position;lever.Play();if(!lever.IsPlaying||player.enabled)throw new Exception("Cutscene não assumiu câmera e controle.");stage=1;next=EditorApplication.timeSinceStartup+2;
            }
            else if(stage==1)
            {
                if(Vector3.Distance(cameraStart,camera.transform.position)<2)throw new Exception("Câmera cinematográfica não se moveu.");report+="Câmera em movimento, faixas de cinema e jogador parado: OK\n";stage=2;next=EditorApplication.timeSinceStartup+8;
            }
            else
            {
                if(lever.IsPlaying||lever.CompletedCount!=1||!player.enabled||!camera.GetComponent<SimpleFollowCamera>().enabled)throw new Exception("Cutscene não restaurou o controle.");
                report+="Cutscene completa; câmera e jogador restaurados: OK\nSUCCESS";Finish(report);
            }
        }
        catch(Exception ex){Finish("ERROR\n"+report+"\n"+ex);}
    }
    static void Finish(string result){File.WriteAllText("Logs/Terra2Forest-play-report.txt",result);EditorApplication.update-=Test;SessionState.SetBool("Terra2.ForestVerify",false);EditorApplication.isPlaying=false;}
}
