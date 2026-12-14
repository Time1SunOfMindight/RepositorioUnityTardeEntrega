using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

 public static class VenusCoreQA19
{
    const string W = "C:/Users/49958944898/Documents/Codex/2026-11-19/new-chat/work/";
    static double due, started; static int stage; static bool running; static float contactError; static int contactSamples, doorFrame;
    static SceneAsset previousStart;
    static VenusCoreQA19() { EditorApplication.update += Tick; EditorApplication.playModeStateChanged += Changed; }
    static void Changed(PlayModeStateChange s)
    {
        if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("VenusQA19", false)) { running = true; stage = 0; started = EditorApplication.timeSinceStartup; due = started + 5; }
        if (s == PlayModeStateChange.EnteredEditMode && SessionState.GetBool("VenusQA19", false)) { SessionState.SetBool("VenusQA19", false); EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString("VenusQA19Start", "")); }
    }
    static void Shot(string name)
    {
        var actor=UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();
        var g=new GameObject("QA camera temporaria"); var cam=g.AddComponent<Camera>();
        var old=RenderTexture.active; RenderTexture rt=null; Texture2D tex=null;
        try{
            if(Camera.main)cam.CopyFrom(Camera.main);cam.enabled=false;
            cam.transform.position=actor.transform.position+actor.transform.forward*2.4f+actor.transform.right*1.6f+Vector3.up*1.6f;
            cam.transform.LookAt(actor.transform.position+Vector3.up*1.15f);cam.fieldOfView=48;cam.nearClipPlane=.05f;
            rt=new RenderTexture(1000,1000,24);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
            tex=new Texture2D(1000,1000,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1000,1000),0,0);tex.Apply();File.WriteAllBytes(W+name+".png",tex.EncodeToPNG());
        }finally{RenderTexture.active=old;if(tex)UnityEngine.Object.DestroyImmediate(tex);if(rt){rt.Release();UnityEngine.Object.DestroyImmediate(rt);}UnityEngine.Object.DestroyImmediate(g);}
    }
    static void Check(bool test, string message) { if (!test) throw new Exception(message); }
    static void Tick()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling && !EditorApplication.isUpdating && File.Exists(W + "qa-core19.request"))
        {
            File.Delete(W + "qa-core19.request");
            previousStart = EditorSceneManager.playModeStartScene;
            SessionState.SetString("VenusQA19Start", previousStart ? AssetDatabase.GetAssetPath(previousStart) : "");
            SessionState.SetBool("VenusQA19", true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/VenusInteriores/Venus_TorreCentral.unity");
            EditorApplication.isPlaying = true; return;
        }
        if (!running || !EditorApplication.isPlaying || EditorApplication.timeSinceStartup < due) return;
        try
        {
            if (EditorApplication.timeSinceStartup - started > 65) throw new Exception("Tempo limite de validaÃ§Ã£o excedido, etapa=" + stage);
            if (stage == 0)
            {
                var sequence = UnityEngine.Object.FindAnyObjectByType<VenusCoreSequence19>(); Check(sequence, "Alavanca nÃ£o encontrada");
                var actor = UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>(); Check(actor, "Jogador nÃ£o encontrado");
                var cc = actor.GetComponent<CharacterController>(); bool ce = cc && cc.enabled; if (cc) cc.enabled = false;
                actor.transform.SetPositionAndRotation(sequence.standPoint.position, sequence.standPoint.rotation); if (cc) cc.enabled = ce;
                VenusJourneyState.CollectTorch();
                var manager = UnityEngine.Object.FindAnyObjectByType<VenusJourneyState>(); Check(manager, "InventÃ¡rio nÃ£o encontrado");
                typeof(VenusJourneyState).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(manager, null);
                var prop = (GameObject)typeof(VenusJourneyState).GetField("carried", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(manager);
                var animator = actor.GetComponentInChildren<Animator>();
                Check(prop && prop.transform.parent == animator.GetBoneTransform(HumanBodyBones.RightHand), "Tocha nÃ£o estÃ¡ na mÃ£o direita");
                Check(Vector3.Dot(prop.transform.up, Vector3.up) > .98f, "Tocha inclinada/invertida");
                File.WriteAllText(W + "qa-core19.progress", "Tocha: mÃ£o direita, vertical; iniciando animaÃ§Ã£o.");
                // Wait one rendered frame after teleporting before testing the lever.
                Physics.SyncTransforms(); stage = 1; due = EditorApplication.timeSinceStartup + .4;
            }
            else if (stage == 1)
            {
                var sequence = UnityEngine.Object.FindAnyObjectByType<VenusCoreSequence19>();
                Shot("torch-tower19");
                Check(sequence.TryActivate(), "NÃ£o foi possÃ­vel interagir com a alavanca na posiÃ§Ã£o de contato");
                Check(!sequence.TryActivate(), "Alavanca aceitou ativaÃ§Ã£o duplicada");
                stage = 2;
            }
            else if (stage == 2)
            {
                var sequence = UnityEngine.Object.FindAnyObjectByType<VenusCoreSequence19>();
                if (sequence && sequence.ContactSamples > 0) { contactError = sequence.ContactError; contactSamples = sequence.ContactSamples; }
                if (VenusCoreSequence19.IsCinematic) return;
                Check(VenusCoreSequence19.Activated, "NÃºcleo nÃ£o ativou");
                Check(SceneManager.GetActiveScene().name == "FaseVenus", "CÃ¢mera nÃ£o retornou ao exterior");
                Check(contactSamples > 0 && contactError < .2f, "Contato da mÃ£o com alavanca: erro=" + contactError + ", amostras=" + contactSamples);
                var all = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true)).ToArray();
                var dome = all.FirstOrDefault(r => r.sharedMaterials.Any(m => m && (m.name.StartsWith("Cupula ambar", StringComparison.OrdinalIgnoreCase) || m.name.StartsWith("Vidro da cupula", StringComparison.OrdinalIgnoreCase))));
                Check(dome && !dome.gameObject.activeInHierarchy, "CÃºpula nÃ£o abriu");
                var actor = UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>(); Check(actor && actor.enabled, "Controle do jogador nÃ£o restaurado");
                Check(Camera.main && Camera.main.enabled, "CÃ¢mera de gameplay nÃ£o restaurada");
                File.AppendAllText(W + "qa-core19.progress", "\nNÃºcleo/cÃºpula/controle: OK. Contato=" + contactError + "; amostras=" + contactSamples);
                stage = 3; due = EditorApplication.timeSinceStartup + .5;
            }
            else if (stage == 3)
            {
                var actor = UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();
                var door = UnityEngine.Object.FindObjectsByType<VenusStructureDoor>().First(d => d.autoEnter && d.passageVolume && d.destinationScene == "Venus_Mina");
                var cc = actor.GetComponent<CharacterController>(); bool ce = cc && cc.enabled; if (cc) cc.enabled = false;
                actor.transform.position = door.passageVolume.bounds.center - Vector3.up * .9f; if (cc) cc.enabled = ce; Physics.SyncTransforms();
                doorFrame = Time.frameCount;
                Check(door.TryEnter(), "Porta nÃ£o aceitou interaÃ§Ã£o");
                stage = 4;
            }
            else if (stage == 4)
            {
                Check(SceneManager.GetActiveScene().name == "Loading", "Loading nÃ£o foi ativado imediatamente");
                Check(Time.frameCount - doorFrame <= 3, "Loading demorou mais de 3 frames");
                File.WriteAllText(W + "qa-core19.done", "PASS: mÃ£o direita e tocha vertical; alavanca sem repetiÃ§Ã£o; erro de contato=" + contactError + "m; nÃºcleo ativado; cÃºpula aberta; gameplay restaurado; loading em " + (Time.frameCount - doorFrame) + " frame(s).");
                stage = 5; due = EditorApplication.timeSinceStartup + 1;
            }
            else if(stage == 5)
            {
                if(SceneManager.GetActiveScene().name == "Loading") return;
                Check(SceneManager.GetActiveScene().name == "Venus_Mina", "Destino da porta incorreto");
                var actor=UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();
                var manager=UnityEngine.Object.FindAnyObjectByType<VenusJourneyState>();
                typeof(VenusJourneyState).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(manager,null);
                var prop=(GameObject)typeof(VenusJourneyState).GetField("carried",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(manager);
                Check(prop&&prop.transform.parent==actor.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand),"Tocha perdeu mao direita na Mina");
                Shot("torch-mine19");
                File.AppendAllText(W+"qa-core19.done", "\nPASS: chegada a Mina e tocha na mao direita apos troca de cena.");
                running=false;EditorApplication.isPlaying=false;
            }
        }
        catch (Exception e) { File.WriteAllText(W + "qa-core19.error", e.ToString()); Debug.LogException(e); running = false; EditorApplication.isPlaying = false; }
    }
}
