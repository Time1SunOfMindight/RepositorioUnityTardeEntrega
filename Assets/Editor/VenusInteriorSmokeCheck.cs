using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;

[InitializeOnLoad]
public static class VenusInteriorSmokeCheck
{
    const string Key="Venus.InteriorSmoke.";
    static readonly string[] Destinations={"Venus_Mina","Venus_Usina","Venus_Laboratorio","Venus_Fortaleza","Venus_TorreCentral"};
    const string Report="C:/Users/49958944898/Documents/Codex/2026-10-22/qu/work/venus-bridges/interior-smoke-report.txt";
    static VenusInteriorSmokeCheck(){EditorApplication.update+=Update;}
    [MenuItem("Tools/Venus/Testar entradas e retornos")]
    public static void Start()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Encerre Play antes do teste.");
        if(SceneManager.GetActiveScene().name!="FaseVenus")throw new InvalidOperationException("Abra FaseVenus.");
        SessionState.SetInt(Key+"limit",Destinations.Length);SessionState.SetString(Key+"phase","boot");SessionState.SetInt(Key+"index",0);SessionState.SetString(Key+"report","");
        SessionState.SetFloat(Key+"started",(float)EditorApplication.timeSinceStartup);EditorApplication.isPlaying=true;
    }
    [MenuItem("Tools/Venus/Testar somente Fortaleza")] public static void StartFortressCheck(){Start();SessionState.SetInt(Key+"index",3);SessionState.SetInt(Key+"limit",4);}
    static void Phase(string phase){SessionState.SetString(Key+"phase",phase);SessionState.SetFloat(Key+"started",(float)EditorApplication.timeSinceStartup);}
    static void Update()
    {
        string phase=SessionState.GetString(Key+"phase","");if(string.IsNullOrEmpty(phase))return;
        if(!EditorApplication.isPlaying)return;
        double elapsed=EditorApplication.timeSinceStartup-SessionState.GetFloat(Key+"started",0);
        if(elapsed>45){Finish("FALHA: tempo excedido na etapa "+phase+" em "+SceneManager.GetActiveScene().name);return;}
        if(elapsed<1.2)return;
        int index=SessionState.GetInt(Key+"index",0);string destination=Destinations[index];
        try
        {
            if(phase=="boot" && SceneManager.GetActiveScene().name=="FaseVenus")
            {
                var doors=UnityEngine.Object.FindObjectsByType<VenusStructureDoor>();
                if(doors.Count(d=>!d.isReturn)!=5)throw new InvalidOperationException("Esperadas cinco entradas no exterior.");
                var door=doors.Single(d=>d.destinationScene==destination&&!d.isReturn);
                MoveToDoor(door);if(!door.TryEnter())throw new InvalidOperationException("Entrada recusada: "+destination);
                Phase("interior");
            }
            else if(phase=="interior" && SceneManager.GetActiveScene().name==destination) { Phase("settleInterior"); }
            else if(phase=="settleInterior" && SceneManager.GetActiveScene().name==destination)
            {
                var player=UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();
                if(!player)throw new InvalidOperationException("Jogador ausente em "+destination);
                CheckGround(player);
                var door=UnityEngine.Object.FindObjectsByType<VenusStructureDoor>().Single(d=>d.isReturn&&d.destinationScene=="FaseVenus");
                if(!GameObject.Find("InicioInterior"))throw new InvalidOperationException("Marcador interior ausente.");
                Append("OK: entrada em "+destination+", jogador e piso presentes.");
                MoveToDoor(door);if(!door.TryEnter())throw new InvalidOperationException("Retorno recusado: "+destination);
                Phase("return");
            }
            else if(phase=="return" && SceneManager.GetActiveScene().name=="FaseVenus") { Phase("settleReturn"); }
            else if(phase=="settleReturn" && SceneManager.GetActiveScene().name=="FaseVenus")
            {
                var player=UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();
                var marker=GameObject.Find("Retorno - "+destination);
                if(!player||!marker||Vector3.Distance(player.transform.position,marker.transform.position)>1.8f)throw new InvalidOperationException("Retorno fora da entrada de "+destination);
                CheckGround(player);Append("OK: retorno de "+destination+" na entrada correta.");
                index++;if(index>=SessionState.GetInt(Key+"limit",Destinations.Length)){Finish("PASSOU: entradas e retornos solicitados, chegada correta e piso verificados.");return;}
                SessionState.SetInt(Key+"index",index);Phase("boot");
            }
        }
        catch(Exception error){Finish("FALHA: "+error.Message);}
    }
    static void MoveToDoor(VenusStructureDoor door)
    {
        var player=UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();
        var controller=player.GetComponent<CharacterController>();bool enabled=controller.enabled;controller.enabled=false;
        player.transform.position=door.transform.position-door.transform.forward*1.8f+Vector3.up*.2f;
        controller.enabled=enabled;Physics.SyncTransforms();
    }
    static void CheckGround(StarterAssets.ThirdPersonController player)
    {
        var hits=Physics.RaycastAll(player.transform.position+Vector3.up,Vector3.down,4,~0,QueryTriggerInteraction.Ignore);
        if(!hits.Any(h=>!h.collider.transform.IsChildOf(player.transform)))throw new InvalidOperationException("Jogador sem piso abaixo.");
    }
    static void Append(string line){SessionState.SetString(Key+"report",SessionState.GetString(Key+"report","")+line+"\n");Debug.Log("Teste interiores Venus: "+line);}
    static void Finish(string result)
    {
        Append(result);File.WriteAllText(Report,SessionState.GetString(Key+"report",""));SessionState.SetString(Key+"phase","");
        EditorApplication.isPlaying=false;
    }
}


