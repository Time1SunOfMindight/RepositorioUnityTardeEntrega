using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class VenusInteractionRepairs30
{
    const string B="VenusPolishBackups/Nov30/Interaction/";
    static VenusInteractionRepairs30(){if(File.Exists(B+"apply.request"))EditorApplication.delayCall+=Apply;}
    static void Edit(string path,Func<string,string> change)
    {
        string s=File.ReadAllText(path).Replace("\r\n","\n");
        File.WriteAllText(B+Path.GetFileName(path)+".before.txt",s);
        File.WriteAllText(path,change(s));
    }
    static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||File.Exists(B+"applied.txt"))return;
        Directory.CreateDirectory(B);
        Edit("Assets/CampaignFlow26.cs",s=>s.Replace(
            "Add(letter,()=>StartCoroutine(ReadLetter(letter)),\"[E] Pegar a carta dos habitantes\",()=>!CampaignProgress26.Data.letterCollected);",
            "Add(letter,()=>{if(CampaignProgress26.Data.letterCollected)ReadStoredLetter();else StartCoroutine(ReadLetter(letter));},\"[E] Ler a carta dos habitantes\",()=>true);"));
        Edit("Assets/Scripts/Venus/VenusLetterPickup28.cs",s=>s.Replace("page.gameObject.SetActive(false); Destroy(this); return;",
            "page.SetPositionAndRotation(floor,rotation);page.localScale=scale;page.gameObject.SetActive(true); Destroy(this); return;"));
        Edit("Assets/03 - SISTEMA/Scripts/Menu/GameMenuNavigation.cs",s=>{
            s=s.Replace("        panel=new GameObject(\"Pausa\"",@"        if(scene.name==""Lobby""){
            var direct=MakeButton(""Configurações"",canvas.transform,Vector2.zero,new Vector2(220,40),ShowLobbySettings);
            var dr=direct.GetComponent<RectTransform>();dr.anchorMin=dr.anchorMax=dr.pivot=Vector2.one;dr.anchoredPosition=new Vector2(-192,-20);
        }
        panel=new GameObject(""Pausa""");
            s=s.Replace("    void Update(){",@"    public void ShowLobbySettings(){if(returning||!canvas)return;if(!paused)TogglePause();if(paused)OpenSettings();}
    void Update(){if(canvas&&SceneManager.GetActiveScene().name==""Lobby""&&!LobbyOpening.IsActive&&!LobbyReturnArrival.IsActive&&!CampaignFlow26.ModalOpen)canvas.GetComponent<Canvas>().enabled=true;if(Keyboard.current!=null&&Keyboard.current.f1Key.wasPressedThisFrame)ShowLobbySettings();");
            return s;
        });
        Edit("Assets/03 - SISTEMA/Scripts/Venus/VenusSecretPassage.cs",s=>{
            s=s.Replace("closed=panel.localPosition;closedRotation=panel.localRotation;", "closed=panel.localPosition;closedRotation=panel.localRotation;float h=panel.GetComponentsInChildren<Renderer>().Length>0?panel.GetComponentsInChildren<Renderer>().Max(r=>r.bounds.size.y):6.5f;slide=panel.parent?panel.parent.InverseTransformVector(Vector3.up*(h+1f)):Vector3.up*(h+1f);");
            s=s.Replace("using System.Collections;","using System.Collections;\nusing System.Linq;");
            int a=s.IndexOf(" if(IsOpen){opening="),end=s.IndexOf(" void OnDisable()",a);
            if(a<0||end<0)throw new Exception("Wall animation not found");
            s=s.Substring(0,a)+@" if(IsOpen){opening=Mathf.MoveTowards(opening,1,Time.deltaTime/4.5f);panel.localPosition=closed+slide*Mathf.SmoothStep(0,1,opening);panel.localRotation=closedRotation;if(opening>=1){foreach(var c in panel.GetComponentsInChildren<Collider>())c.enabled=false;panel.gameObject.SetActive(false);}}}
"+s.Substring(end);return s;
        });
        Edit("Assets/03 - SISTEMA/Scripts/Venus/VenusStructureDoor.cs",s=>s.Replace("passageVolume.bounds.Contains(player.position + Vector3.up * .9f)","Vector3.Distance(passageVolume.ClosestPoint(player.position + Vector3.up * .9f),player.position + Vector3.up * .9f)<=.35f"));
        string path="Assets/Scenes/VenusInteriores/Venus_Mina.unity";
        var scene=SceneManager.GetSceneByPath(path);bool close=!scene.isLoaded;if(close)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
		var previousScene = SceneManager.GetActiveScene(); SceneManager.SetActiveScene(scene); var report = new StringBuilder();
		try
		{
            EditorSceneManager.SaveScene(scene,B+"Mina-before-light-and-exit.unity",true);
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.19f,.21f,.25f);RenderSettings.ambientIntensity=1f;
            foreach(var light in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Light>(true))){if(light.type==LightType.Directional)continue;light.intensity=Mathf.Clamp(light.intensity*1.65f,1.5f,7f);light.range=Mathf.Min(28,light.range*1.2f);}
            foreach(var door in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<VenusStructureDoor>(true)).Where(d=>d.isReturn)){
                door.autoEnter=true;
                var box=door.passageVolume as BoxCollider;
                if(!box){var area=new GameObject("Area completa da passagem");area.transform.SetParent(door.transform,false);area.transform.localPosition=Vector3.up*1.6f;box=area.AddComponent<BoxCollider>();door.passageVolume=box;}
                box.isTrigger=true;var scale=box.transform.lossyScale;
                box.size=new Vector3(Mathf.Max(box.size.x,4.8f/Mathf.Abs(scale.x)),Mathf.Max(box.size.y,4f/Mathf.Abs(scale.y)),Mathf.Max(box.size.z,8f/Mathf.Abs(scale.z)));
                report.AppendLine("Exit "+door.name+": "+box.bounds);
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }finally{if(close)EditorSceneManager.CloseScene(scene,true);}
        File.WriteAllText(B+"applied.txt","Letter visible and rereadable, lobby settings shortcut and F1, brighter mine, full exit volume, candle walls rise vertically in 4.5 seconds.\n"+report);
        AssetDatabase.Refresh();
    }
}
