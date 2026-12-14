using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Unity.VisualScripting.Antlr3.Runtime;
using static UnityEngine.Audio.GeneratorInstance;
using static TMPro.SpriteAssetUtilities.TexturePacker_JsonArray;

using UnityEngine.Analytics;
using static Unity.Burst.Intrinsics.X86;
using Unity.VisualScripting;


using TMPro;


#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

public static class VenusFinalPass22Editor
{
    const string Backup = "VenusPolishBackups/Final22/";
    const string Scripts = "Assets/03 - SISTEMA/Scripts/Venus/";
    const string Output = "Assets/Resources/Venus/Final22";
    static readonly string[] Names = { "FaseVenus", "Venus_Mina", "Venus_Laboratorio", "Venus_Fortaleza", "Venus_Usina", "Venus_TorreCentral" };
    static string PathOf(string n) => "Assets/Scenes/" + (n == "FaseVenus" ? "" : "VenusInteriores/") + n + ".unity";
    static T[] All<T>(Scene scene) where T : Component => scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();
    static void CopyOnce(string source, string destination)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        if (!File.Exists(destination)) File.Copy(source, destination);
    }
    static void Patch(string name, string old, string replacement)
    {
        string path = Scripts + name + ".cs", text = File.ReadAllText(path);
        if (text.Contains(replacement)) return;
        if (!text.Contains(old)) throw new Exception("Trecho esperado ausente: " + name + " / " + old.Substring(0, Math.Min(40, old.Length)));
        CopyOnce(path, Backup + "Gameplay/Scripts/" + name + ".cs");
        File.WriteAllText(path, text.Replace(old, replacement), new System.Text.UTF8Encoding(false));
    }
    [MenuItem("Tools/Finalizacao/1 - Corrigir gameplay e limites")]
    public static void Gameplay()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Encerre Play antes de aplicar.");
        EditorSceneManager.SaveOpenScenes();
        if (File.Exists(Backup + "gameplay.done")) { Debug.Log("Final22 gameplay ja aplicado."); return; }
        foreach (string n in Names) CopyOnce(PathOf(n), Backup + "Gameplay/" + n + ".unity");
        Patch("VenusStructureDoor", "        LoadDestination();\n\n        return true;", "        StartCoroutine(LiftAndEnter());\n\n        return true;");
        Patch("VenusStructureDoor", "if(walkingEntrance&&player){if(mover)", "if(player){if(animator)animator.SetFloat(\"Speed\",0);if(mover)");
        Patch("VenusStructureDoor", "walkingEntrance.position-player.position", "(walkingEntrance?walkingEntrance.position:player.position+player.forward)-player.position");
        Patch("VenusLabRiddle", "if(insertedKeyVisual&&keySocket)insertedKeyVisual.transform.position=keySocket.position-keySocket.forward*Mathf.Lerp(.32f,0,Mathf.SmoothStep(0,1,Mathf.Clamp01(keyInsertElapsed/.8f)));if(keyInsertElapsed>=.8f)", "if(keyInsertElapsed>=2.4f)");
        Patch("VenusLabRiddle", "insertedKeyVisual.SetActive(true);}return true;", "insertedKeyVisual.SetActive(true);}VenusFinalPass22.BeginKey(this,movement);return true;");
        Patch("VenusJourneyState", "if (!HasTorch || !TorchEquipped || !player || !hand)", "if (VenusFinalPass22.Busy || !HasTorch || !TorchEquipped || !player || !hand)");
        Patch("VenusJourneyState", "Quaternion.LookRotation(player.forward,Vector3.up)*Quaternion.Inverse(Quaternion.LookRotation(fingers,across))", "Quaternion.LookRotation(player.forward,player.right)*Quaternion.Inverse(Quaternion.LookRotation(fingers,across))");
        Patch("VenusJourneyState", "hand.position + player.forward * .025f", "hand.position + player.forward * .085f - Vector3.up * .045f");
        Patch("VenusLeverPullAnimation", "new Vector3(.2f,0,0)", "new Vector3(.06f,0,0)");
        Patch("VenusLeverPullAnimation", "Solve(Vector3.Lerp(hand.position,target,weight));handDistance", "Solve(Vector3.Lerp(hand.position,target,weight));VenusFinalPass22.OrientHand(animator,transform,weight);handDistance");
        var setup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach (string n in Names)
            {
                var scene = EditorSceneManager.OpenScene(PathOf(n));
                if (n == "Venus_Mina") Mine(scene);
                if (n == "Venus_Fortaleza") Castle(scene);
                Boundaries(scene);
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
            File.WriteAllText(Backup + "gameplay.done", DateTime.Now.ToString("O"));
            Debug.Log("FINAL22 GAMEPLAY OK: paredes da mina, ala inicial direita fechada, flechas extras, limites, porta com bloqueio e cutscene da chave.");
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); AssetDatabase.Refresh(); }
    }
    static GameObject Box(Scene scene, Transform parent, string name, Vector3 point, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
        if (parent) go.transform.SetParent(parent, true); else SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.position = point; go.transform.localScale = size;
        if (material) go.GetComponent<Renderer>().sharedMaterial = material;
        else UnityEngine.Object.DestroyImmediate(go.GetComponent<Renderer>());
        return go;
    }
    static void Mine(Scene scene)
    {
        if (All<Transform>(scene).Any(t => t.name == "Parede de fundo - saida da teia Final22")) return;
        var passage = All<Transform>(scene).First(t => t.name == "Passagem de saida - exige tocha");
        var side = passage.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "Lateral rochosa da passagem");
        Box(scene, passage, "Parede de fundo - saida da teia Final22", new Vector3(14, 3.5f, 34.35f), new Vector3(3.25f, 3.1f, .4f), side.sharedMaterial);
        var background = passage.Find("Fundo escuro do tunel"); if (background) background.gameObject.SetActive(false);
    }
    static void Castle(Scene scene)
    {
        var all = All<Transform>(scene);
        var dungeon = all.First(t => t.name == "Fortaleza - Dungeon Gridness");
        if (!all.Any(t => t.name == "Fechamento da ala inicial direita Final22"))
        {
            // Remove the obsolete right starting room, preserving the north gallery and quest objects.
            foreach (Transform t in dungeon)
            {
                Vector3 p = t.position;
                if (p.x > 9 && p.z < 0 && !t.GetComponentInChildren<VenusFortressChest>(true)) t.gameObject.SetActive(false);
            }
            var wall = all.First(t => t.name == "Wall_Chiseled - Gridness" && Mathf.Abs(t.position.z - 1) < .2f);
            var closure = new GameObject("Fechamento da ala inicial direita Final22").transform;
            SceneManager.MoveGameObjectToScene(closure.gameObject, scene);
            for (int z = -15; z <= -3; z += 4)
            {
                var copy = UnityEngine.Object.Instantiate(wall.gameObject, closure);
                copy.name = "Cantaria - ala removida"; copy.SetActive(true);
                copy.transform.SetPositionAndRotation(new Vector3(9, 0, z), Quaternion.Euler(0, 90, 0));
            }
        }
        var trap = All<VenusMechanicalTrap>(scene).Where(t => t.gameObject.activeInHierarchy && t.kind == VenusMechanicalTrap.Kind.Arrows).OrderBy(t => (t.transform.position - new Vector3(30, 0, 39)).sqrMagnitude).First();
        if (trap.moving.Length < 7)
        {
            var arrows = trap.moving.ToList(); var source = trap.moving[0];
            for (int i = 3; i < 7; i++) { var copy = UnityEngine.Object.Instantiate(source, source.parent); copy.name = "Flecha adicional Final22 " + i; var p = source.localPosition; p.z += (i - 2) * .65f; p.y = i % 2 == 0 ? 1.35f : .75f; copy.localPosition = p; arrows.Add(copy); }
            trap.moving = arrows.ToArray(); trap.arrowCooldown = 1.25f; trap.arrowWarning = .6f; EditorUtility.SetDirty(trap);
        }
    }
    static void Boundaries(Scene scene)
    {
        if (All<Transform>(scene).Any(t => t.name == "Limites invisiveis Final22")) return;
        var group = new GameObject("Limites invisiveis Final22").transform; SceneManager.MoveGameObjectToScene(group.gameObject, scene);
        Bounds bounds = new Bounds(Vector3.zero, Vector3.zero); bool first = true;
        foreach (var c in All<Collider>(scene).Where(c => c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy && !c.GetComponentInParent<StarterAssets.ThirdPersonController>() && c.bounds.size.x < 400 && c.bounds.size.z < 400))
        { if (first) { bounds = c.bounds; first = false; } else bounds.Encapsulate(c.bounds); }
        if (scene.name == "FaseVenus") bounds = new Bounds(new Vector3(0, 10, -5), new Vector3(160, 40, 165));
        if (first && scene.name != "FaseVenus") throw new Exception("Sem geometria para limites: " + scene.name);
        float low = bounds.min.y - 10, high = Mathf.Max(bounds.max.y + 12, 35); float mid = (low + high) * .5f, height = high - low;
        Vector3 min = bounds.min - Vector3.one * .4f, max = bounds.max + Vector3.one * .4f;
        Box(scene, group, "Limite oeste", new Vector3(min.x, mid, bounds.center.z), new Vector3(.6f, height, bounds.size.z + 2), null);
        Box(scene, group, "Limite leste", new Vector3(max.x, mid, bounds.center.z), new Vector3(.6f, height, bounds.size.z + 2), null);
        Box(scene, group, "Limite sul", new Vector3(bounds.center.x, mid, min.z), new Vector3(bounds.size.x + 2, height, .6f), null);
        Box(scene, group, "Limite norte", new Vector3(bounds.center.x, mid, max.z), new Vector3(bounds.size.x + 2, height, .6f), null);
        Box(scene, group, "Limite superior", new Vector3(bounds.center.x, high, bounds.center.z), new Vector3(bounds.size.x + 2, .6f, bounds.size.z + 2), null);
    }
    [MenuItem("Tools/Finalizacao/2 - Salvar checkpoint e melhorar visual")]
    public static void Visual()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Encerre Play.");
        if (!File.Exists(Backup + "gameplay.done")) throw new Exception("Aplique primeiro gameplay.");
        if (File.Exists(Backup + "visual.done")) { Debug.Log("Visual Final22 ja aplicado."); return; }
        EditorSceneManager.SaveOpenScenes(); AssetDatabase.SaveAssets();
        foreach (string n in Names) CopyOnce(PathOf(n), Backup + "AntesDoVisual/" + n + ".unity");
        Directory.CreateDirectory(Output); AssetDatabase.Refresh();
        var setup = EditorSceneManager.GetSceneManagerSetup();
        var materials = new Dictionary<Material, Material>();
        var report = new System.Text.StringBuilder("Checkpoint: " + Path.GetFullPath(Backup + "AntesDoVisual") + Environment.NewLine);
        try
        {
            foreach (string n in Names)
            {
                var s = EditorSceneManager.OpenScene(PathOf(n)); bool hub = n == "FaseVenus", lab = n == "Venus_Laboratorio", castle = n == "Venus_Fortaleza", mine = n == "Venus_Mina";
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = hub ? new Color(.40f, .34f, .29f) : lab ? new Color(.24f, .31f, .35f) : castle ? new Color(.13f, .15f, .19f) : new Color(.17f, .16f, .14f);
                RenderSettings.ambientEquatorColor = RenderSettings.ambientSkyColor * .65f;
                RenderSettings.ambientGroundColor = RenderSettings.ambientSkyColor * .3f;
                foreach (var l in All<Light>(s).Where(l => l.gameObject.activeInHierarchy))
                {
                    if (l.type == LightType.Directional) { l.intensity = hub ? 1.15f : lab ? .15f : castle ? .065f : mine ? .075f : .16f; l.color = hub ? new Color(1, .85f, .67f) : new Color(.78f, .85f, 1); l.shadows = LightShadows.Soft; l.shadowStrength = .8f; l.shadowNormalBias = .25f; }
                    else if (l.type == LightType.Point && l.intensity > 0) { l.intensity = Mathf.Clamp(l.intensity, castle ? .65f : .4f, 5); l.shadows = LightShadows.None; }
                    EditorUtility.SetDirty(l);
                }
                int count = 0;
                foreach (var r in All<MeshRenderer>(s).Where(r => r.gameObject.activeInHierarchy && !r.GetComponentInParent<StarterAssets.ThirdPersonController>()))
                {
                    var mapped = r.sharedMaterials.Select(m => {
                        if (!m || m.shader.name != "Universal Render Pipeline/Lit") return m;
                        if (materials.TryGetValue(m, out var cached)) return cached;
                        var clone = new Material(m) { name = m.name + " - Final22" }; clone.enableInstancing = true;
                        string tag = m.name.ToLowerInvariant(); bool metal = tag.Contains("metal") || tag.Contains("ferro") || tag.Contains("cobre"), glass = tag.Contains("vidro"), stone = tag.Contains("pedra") || tag.Contains("rocha") || tag.Contains("concreto") || tag.Contains("piso") || tag.Contains("parede");
                        if (!glass && clone.HasProperty("_Smoothness")) clone.SetFloat("_Smoothness", metal ? .34f : stone ? .1f : .18f);
                        if (metal && clone.HasProperty("_Metallic")) clone.SetFloat("_Metallic", .55f);
                        string path = AssetDatabase.GenerateUniqueAssetPath(Output + "/Material_" + materials.Count + ".mat"); AssetDatabase.CreateAsset(clone, path); materials[m] = clone; return clone;
                    }).ToArray();
                    r.sharedMaterials = mapped; r.allowOcclusionWhenDynamic = true; EditorUtility.SetDirty(r); count++;
                }
                var volumes = All<Volume>(s).Where(v => v.isGlobal).ToArray();
                Volume volume = volumes.FirstOrDefault(); if (!volume) { var g = new GameObject("Atmosfera Final22"); volume = g.AddComponent<Volume>(); volume.isGlobal = true; }
                var profile = volume.sharedProfile ? UnityEngine.Object.Instantiate(volume.sharedProfile) : ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, Output + "/Atmosfera_" + n + ".asset"); volume.sharedProfile = profile;
                if (!profile.TryGet<ColorAdjustments>(out var color)) color = profile.Add<ColorAdjustments>(true);
                color.postExposure.Override(hub ? .1f : lab ? .2f : .3f); color.contrast.Override(10); color.saturation.Override(7);
                if (!profile.TryGet<Bloom>(out var bloom)) bloom = profile.Add<Bloom>(true); bloom.intensity.Override(.12f); bloom.threshold.Override(1.3f);
                foreach (var settings in profile.components) if (!AssetDatabase.Contains(settings)) AssetDatabase.AddObjectToAsset(settings, profile);
                EditorUtility.SetDirty(profile); EditorUtility.SetDirty(volume);
                foreach (var camera in All<Camera>(s)) { var data = camera.GetComponent<UniversalAdditionalCameraData>(); if (data) { data.renderPostProcessing = true; EditorUtility.SetDirty(data); } }
                report.AppendLine(n + ": " + count + " renderers; materiais compartilhados e instancing; iluminacao e perfil proprios.");
                EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s);
            }
            AssetDatabase.SaveAssets(); File.WriteAllText(Backup + "visual.done", report.ToString()); Debug.Log("FINAL22 VISUAL OK. Checkpoint separado salvo; restauracao em Tools/Finalizacao/3.");
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }
    [MenuItem("Tools/Finalizacao/3 - Voltar apenas visual e otimizacao")]
    public static void RestoreVisual()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Encerre Play.");
        if (!File.Exists(Backup + "visual.done")) throw new Exception("Nao ha visual aplicado para restaurar.");
        EditorSceneManager.SaveOpenScenes();
        foreach (string n in Names) File.Copy(Backup + "AntesDoVisual/" + n + ".unity", PathOf(n), true);
        AssetDatabase.Refresh(); EditorSceneManager.OpenScene(PathOf("FaseVenus"));
        File.Move(Backup + "visual.done", Backup + "visual-restaurado-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt");
        Debug.Log("Visual e otimizacao restaurados; gameplay Final22 preservado.");
    }
}
