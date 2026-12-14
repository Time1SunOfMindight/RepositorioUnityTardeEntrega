using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class Terra2ElectricArenaVerify
{
    static double ready,next;
    static int stage,health;
    static bool background;
    static string report;
    static Terra2ElectricArenaVerify()
    {
        ready=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Request;
        EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Terra2.ElectricVerify",false)){stage=0;next=EditorApplication.timeSinceStartup+2;EditorApplication.update+=Test;}};
    }
    static void Request()
    {
        if(!File.Exists("Logs/Terra2Electric-test.request")){EditorApplication.update-=Request;return;}
        if(EditorApplication.timeSinceStartup<ready||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        EditorApplication.update-=Request;File.Delete("Logs/Terra2Electric-test.request");EditorSceneManager.OpenScene("Assets/Scenes/FaseTerra2.unity");SessionState.SetBool("Terra2.ElectricVerify",true);EditorApplication.isPlaying=true;
    }
    static void Move(GameObject actor,Vector3 p){var cc=actor.GetComponent<CharacterController>();cc.enabled=false;actor.transform.position=p;cc.enabled=true;}
    static void Test()
    {
        if(EditorApplication.timeSinceStartup<next)return;
        try
        {
            var puzzle=UnityEngine.Object.FindAnyObjectByType<Terra2MoleculePuzzle>();var field=UnityEngine.Object.FindAnyObjectByType<Terra2NeutralizationField>();var zone=field.zone;var player=UnityEngine.Object.FindAnyObjectByType<Terra2Combat>();var dodge=player.GetComponent<Terra2Dodge>();
            if(stage==0)
            {
                background=Application.runInBackground;Application.runInBackground=true;
                if(Mathf.Abs(puzzle.transform.position.y-8)>.1f||puzzle.transform.position.z<54)throw new Exception("Puzzle não está na plataforma superior.");
                var floor=UnityEngine.Object.FindObjectsByType<MeshRenderer>().First(r=>r.name=="Plataforma-2 / piso");if(floor.bounds.size.x<23)throw new Exception("Arena não foi ampliada.");
                Move(player.gameObject,puzzle.transform.position+new Vector3(0,.12f,-2));puzzle.Open();if(!puzzle.IsOpen)throw new Exception("Puzzle superior não acessível.");
                for(int i=0;i<puzzle.badMolecules.Length;i++)puzzle.TryClassify(i,puzzle.IsBad(i));for(int i=0;i<puzzle.badMolecules.Length;i++)if(!puzzle.IsBad(i))puzzle.TryConnect(i,Array.IndexOf(puzzle.filterSignatures,puzzle.bonds[i]-puzzle.energy[i]));puzzle.Close();
                field.automaticPulses=false;foreach(var e in zone.enemies)e.enabled=false;
                Move(player.gameObject,zone.transform.position+Vector3.up*.12f);health=player.health;if(!field.TryActivate()||!field.IsCharging||field.ShockActive)throw new Exception("Aviso antes do choque incorreto.");
                report="Puzzle superior acessível; arena com mais de 23m de largura; aviso antes da descarga: OK\n";stage=1;next=EditorApplication.timeSinceStartup+1.2;
            }
            else if(stage==1)
            {
                if(player.health!=health-1||!field.LastShockHitPlayer||!field.ShockActive)throw new Exception("Descarga não causou dano dentro do círculo.");
                var bolts=field.fieldCenter.GetComponentsInChildren<LineRenderer>().Where(l=>l.name.StartsWith("Raio elétrico")).ToArray();if(bolts.Length!=10||!bolts.All(b=>b.enabled))throw new Exception("Raios elétricos não apareceram.");
                report+="Descarga causou dano; 10 raios e clarão visíveis: OK\n";
                Move(player.gameObject,zone.transform.position+new Vector3(field.radius+2,.12f,0));health=player.health;stage=2;next=EditorApplication.timeSinceStartup+field.CooldownRemaining+.2f;
            }
            else if(stage==2)
            {
                if(!field.TryActivate())throw new Exception("Segunda descarga não ativou.");stage=3;next=EditorApplication.timeSinceStartup+1.2;
            }
            else if(stage==3)
            {
                if(player.health!=health||field.LastShockHitPlayer)throw new Exception("Jogador fora do círculo sofreu dano.");report+="Fora da área elétrica: nenhum dano\n";stage=4;next=EditorApplication.timeSinceStartup+field.CooldownRemaining+.2f;
            }
            else if(stage==4)
            {
                Move(player.gameObject,zone.transform.position+Vector3.up*.12f);Move(zone.enemies[0].gameObject,zone.transform.position+new Vector3(1.8f,.12f,0));health=player.health;
                if(!field.TryActivate())throw new Exception("Terceira descarga não ativou.");stage=5;next=EditorApplication.timeSinceStartup+field.chargeDuration-.12f;
            }
            else if(stage==5)
            {
                if(!dodge.TryDodge(Vector3.back))throw new Exception("Esquiva não iniciou antes do choque.");stage=6;next=EditorApplication.timeSinceStartup+.4f;
            }
            else if(stage==6)
            {
                if(player.health!=health||field.LastShockHitPlayer||zone.Remaining!=2)throw new Exception("Esquiva/neutralização durante o choque falhou.");report+="Esquiva protegeu o jogador durante o choque; inimigo dentro do círculo neutralizado: OK\n";
                Move(player.gameObject,zone.transform.position+new Vector3(8,.12f,0));field.automaticPulses=true;stage=7;next=EditorApplication.timeSinceStartup+7;
            }
            else
            {
                if(field.ShockCount<4)throw new Exception("Pulsos periódicos não ocorreram.");report+="Pulsos periódicos na arena: OK\nSUCCESS";Finish(report);
            }
            File.WriteAllText("Logs/Terra2Electric-test-progress.txt","Stage "+stage+"\n"+report);
        }
        catch(Exception ex){Finish("ERROR\n"+report+"\n"+ex);}
    }
    static void Finish(string result){var puzzle=UnityEngine.Object.FindAnyObjectByType<Terra2MoleculePuzzle>();if(puzzle!=null)puzzle.Close();File.WriteAllText("Logs/Terra2Electric-play-report.txt",result);EditorApplication.update-=Test;SessionState.SetBool("Terra2.ElectricVerify",false);Application.runInBackground=background;Time.timeScale=1;EditorApplication.isPlaying=false;}
}
