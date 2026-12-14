using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class VenusInteriorJob
{
    const string Pending="C:/Users/49958944898/Documents/Codex/2026-10-22/qu/work/venus-bridges/interior-job.pending";
    const string Result="C:/Users/49958944898/Documents/Codex/2026-10-22/qu/work/venus-bridges/interior-job-result.txt";
    static VenusInteriorJob(){if(File.Exists(Pending))EditorApplication.delayCall+=Run;}
    static void Run()
    {
        if(!File.Exists(Pending))return;
        if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Run;return;}
        string action=File.ReadAllText(Pending).Trim();File.Delete(Pending);
        try
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Editor em Play.");
            if(SceneManager.GetActiveScene().name!="FaseVenus")throw new InvalidOperationException("FaseVenus nao esta ativa.");
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            if(action=="build")VenusInteriorBuilder.Build();
            File.WriteAllText(Result,"OK: "+action);
            EditorApplication.delayCall+=VenusInteriorSmokeCheck.Start;
        }
        catch(Exception ex){File.WriteAllText(Result,"FALHA: "+ex);Debug.LogException(ex);}
    }
}
