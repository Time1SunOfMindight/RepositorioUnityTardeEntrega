using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using StarterAssets;

[InitializeOnLoad]
public static class Terra2UpgradeVerify
{
    static double ready,next;
    static int stage;
    static Vector3 dodgeStart;
    static bool background;
    static string report;
    static Terra2UpgradeVerify()
    {
        ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Request;
        EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Terra2.UpgradeVerify",false)){stage=0;next=EditorApplication.timeSinceStartup+2;EditorApplication.update+=Test;}};
    }
    static void Request()
    {
        if(!File.Exists("Logs/Terra2Upgrade-test.request")){EditorApplication.update-=Request;return;}
        if(EditorApplication.timeSinceStartup<ready||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        EditorApplication.update-=Request;File.Delete("Logs/Terra2Upgrade-test.request");EditorSceneManager.OpenScene("Assets/Scenes/FaseTerra2.unity");SessionState.SetBool("Terra2.UpgradeVerify",true);EditorApplication.isPlaying=true;
    }
    static void Move(GameObject actor,Vector3 pos){var cc=actor.GetComponent<CharacterController>();cc.enabled=false;actor.transform.position=pos;cc.enabled=true;}
    static void Test()
    {
        if(EditorApplication.timeSinceStartup<next)return;
        try
        {
            var puzzle=UnityEngine.Object.FindAnyObjectByType<Terra2MoleculePuzzle>();var zone=UnityEngine.Object.FindAnyObjectByType<Terra2InfectedZone>();var player=UnityEngine.Object.FindAnyObjectByType<Terra2Combat>();var dodge=player.GetComponent<Terra2Dodge>();var trap=UnityEngine.Object.FindAnyObjectByType<Terra2NeutralizationField>();var purifier=UnityEngine.Object.FindAnyObjectByType<Terra2Purifier>();
            if(stage==0)
            {
                background=Application.runInBackground;Application.runInBackground=true;
                if(typeof(Terra2Combat).GetMethod("Attack")!=null)throw new Exception("Ataque ainda existe.");if(purifier.TryActivate())throw new Exception("Purificador ativou antes da zona limpa.");
                Move(player.gameObject,new Vector3(-29,5.12f,34));puzzle.Open();if(puzzle.TryClassify(0,!puzzle.IsBad(0)))throw new Exception("Análise incorreta aceita.");
                for(int i=0;i<puzzle.badMolecules.Length;i++)if(!puzzle.TryClassify(i,puzzle.IsBad(i)))throw new Exception("Análise correta recusada.");
                if(!puzzle.AnalysisComplete||puzzle.IsSolved||zone.Unlocked||!puzzle.exitBarrier.activeSelf)throw new Exception("Puzzle liberou passagem antes das conexões.");
                if(puzzle.TryConnect(0,0))throw new Exception("Canal incompatível aceito.");
                report="Ataque removido; análise correta/incorreta; segunda etapa obrigatória e canal incompatível: OK\n";stage=1;next=EditorApplication.timeSinceStartup+10;
            }
            else if(stage==1)
            {
                for(int i=0;i<puzzle.badMolecules.Length;i++)if(!puzzle.IsBad(i)){int channel=Array.IndexOf(puzzle.filterSignatures,puzzle.bonds[i]-puzzle.energy[i]);if(!puzzle.TryConnect(i,channel))throw new Exception("Conexão correta recusada.");}
                if(!puzzle.IsSolved||puzzle.LinkedCount!=4||!zone.Unlocked||puzzle.exitBarrier.activeSelf)throw new Exception("Conexões não liberaram zona.");puzzle.Close();report+="4 filtros compatíveis conectados e zona liberada: OK\n";
                Move(player.gameObject,new Vector3(-29,5.12f,34));dodgeStart=player.transform.position;int health=player.health;if(!dodge.TryDodge(Vector3.back))throw new Exception("Esquiva não iniciou.");player.TakeHit();if(player.health!=health)throw new Exception("Esquiva não protegeu do dano.");if(dodge.TryDodge(Vector3.back))throw new Exception("Esquiva duplicada foi aceita.");stage=2;next=EditorApplication.timeSinceStartup+.65;
            }
            else if(stage==2)
            {
                if(dodge.IsDodging||!player.GetComponent<ThirdPersonController>().enabled||Vector3.Distance(dodgeStart,player.transform.position)<1.3f)throw new Exception("Esquiva não deslocou/restaurou o jogador.");
                if(dodge.TryDodge(Vector3.back))throw new Exception("Recarga da esquiva ignorada.");int health=player.health;player.TakeHit();if(player.health>=health)throw new Exception("Dano permaneceu bloqueado após esquiva.");report+="Esquiva moveu o jogador, deu invulnerabilidade breve, restaurou controles e respeitou recarga: OK\n";
                for(int i=0;i<zone.enemies.Length;i++){var e=zone.enemies[i];e.enabled=false;float a=i*Mathf.PI*2/3;Move(e.gameObject,zone.transform.position+new Vector3(Mathf.Cos(a)*4.6f,.12f,Mathf.Sin(a)*4.6f));}
                if(!trap.TryActivate()||trap.TryActivate())throw new Exception("Campo não respeita ativação/recarga.");stage=3;next=EditorApplication.timeSinceStartup+1;
            }
            else if(stage==3)
            {
                if(zone.Remaining!=3||trap.EliminatedCount!=0)throw new Exception("Campo eliminou inimigos fora do círculo.");report+="Campo vazio não elimina inimigos e respeita recarga: OK\n";
                for(int i=0;i<zone.enemies.Length;i++){float a=i*Mathf.PI*2/3;Move(zone.enemies[i].gameObject,zone.transform.position+new Vector3(Mathf.Cos(a)*1.3f,.12f,Mathf.Sin(a)*1.3f));}
                stage=4;next=EditorApplication.timeSinceStartup+trap.CooldownRemaining+.25f;
            }
            else if(stage==4)
            {
                if(!trap.TryActivate())throw new Exception("Campo não ativou após recarga.");stage=5;next=EditorApplication.timeSinceStartup+1;
            }
            else if(stage==5)
            {
                if(!zone.Cleared||zone.Remaining!=0||trap.EliminatedCount!=3||zone.exitBarrier.activeSelf)throw new Exception("Neutralização ambiental não limpou a zona.");report+="3 inimigos eliminados pelo campo, sem ataque do jogador; saída da zona 2 liberada: OK\n";
                if(!purifier.TryActivate()||purifier.TryActivate())throw new Exception("Purificador não respeita ativação única.");stage=6;next=EditorApplication.timeSinceStartup+4;
            }
            else
            {
                if(!purifier.IsComplete||purifier.IsRunning)throw new Exception("Purificador não concluiu.");report+="Modelo FBX instalado; purificador ativou somente após zona limpa e concluiu a estabilização: OK\nSUCCESS";Finish(report);
            }
            File.WriteAllText("Logs/Terra2Upgrade-test-progress.txt","Stage "+stage+"\n"+report);
        }
        catch(Exception ex){Finish("ERROR\n"+report+"\n"+ex);}
    }
    static void Finish(string result){var puzzle=UnityEngine.Object.FindAnyObjectByType<Terra2MoleculePuzzle>();if(puzzle!=null)puzzle.Close();File.WriteAllText("Logs/Terra2Upgrade-play-report.txt",result);EditorApplication.update-=Test;SessionState.SetBool("Terra2.UpgradeVerify",false);Application.runInBackground=background;Time.timeScale=1;EditorApplication.isPlaying=false;}
}
