using System.IO;
using UnityEditor;
using UnityEngine;

// Version 30 is integrated. Inspect it without rewriting game scripts on domain reload.
public static class VenusInstall30
{
    [MenuItem("Tools/Vênus/Verificar integração do núcleo")]
    public static void Verify()
    {
        const string folder = "Assets/03 - SISTEMA/Scripts/Venus/";
        var core = File.ReadAllText(folder + "VenusCoreSequence19.cs");
        var door = File.ReadAllText(folder + "VenusStructureDoor.cs");
        if (!core.Contains("VenusPatch30.CompleteRestoration()") || !door.Contains("VenusPatch30.Remember(this)"))
            Debug.LogError("Verifique a restauração do núcleo e o retorno das portas de Vênus.");
        else
            Debug.Log("Restauração do núcleo e retorno das portas de Vênus integrados.");
    }
}
