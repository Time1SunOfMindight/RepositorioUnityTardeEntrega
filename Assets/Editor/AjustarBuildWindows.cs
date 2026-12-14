using UnityEditor;
using UnityEngine;

internal static class AjustarBuildWindows
{
    [MenuItem("Tools/Sun of Midnight/Ajustar build Windows")]
    private static void Aplicar()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
        {
            EditorUtility.DisplayDialog("Build Windows", "Selecione Windows no Build Profiles e tente de novo.", "OK");
            return;
        }

        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 960;
        PlayerSettings.defaultScreenHeight = 540;
        PlayerSettings.forceSingleInstance = false;
        PlayerSettings.graphicsJobs = false;
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Build Windows", "Configuração salva no projeto. Use Build And Run para gerar e testar a build.", "OK");
    }
}
