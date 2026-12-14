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

public static class VenusApply23
{
    const string B = "VenusPolishBackups/Revision23/", S = "Assets/03 - SISTEMA/Scripts/Venus/";
    static T[] All<T>(Scene s) where T : Component => s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();
    static void Backup(string p) { Directory.CreateDirectory(B); string d = B + Path.GetFileName(p); if (!File.Exists(d)) File.Copy(p, d); }
    static void Patch(string name, string old, string value) { string p = S + name + ".cs", text = File.ReadAllText(p); if (text.Contains(value)) return; if (!text.Contains(old)) throw new Exception("Trecho ausente: " + name + " " + old); Backup(p); File.WriteAllText(p, text.Replace(old, value)); }
    static void Region(string name, string begin, string end, string replacement) { string p = S + name + ".cs", text = File.ReadAllText(p); if (text.Contains(replacement)) return; int a = text.IndexOf(begin, StringComparison.Ordinal); if (a < 0) throw new Exception("Inicio ausente " + name); int b = text.IndexOf(end, a, StringComparison.Ordinal); if (b < a) throw new Exception("Fim ausente " + name); Backup(p); File.WriteAllText(p, text.Substring(0, a) + replacement + text.Substring(b)); }
    [MenuItem("Tools/Venus 23/Aplicar revisao")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Encerre Play"); EditorSceneManager.SaveOpenScenes();
        Patch("VenusJourneyState", "carried.transform.SetPositionAndRotation(position, rotation);", "carried.transform.SetPositionAndRotation(position, rotation); VenusTorchContact23.Align(carried,hand,animator);");
        Patch("VenusJourneyState", "target.position-Vector3.up*.48f-player.forward*.04f", "VenusTorchContact23.Reach(target,carried,hand,animator,player)");
        Region("VenusStructureDoor", "            if(walkingEntrance&&player){var end=", "            if(load)LoadDestination();", "            if(walkingEntrance&&player) yield return VenusEntranceWalk23.Walk(player,animator,liftGate,walkingEntrance);" + Environment.NewLine);
        Region("VenusSecretPassage", " IEnumerator Ignite(int index)", " public bool TryOpen()", @" IEnumerator Ignite(int index){
 busy=true;var mover=player.GetComponent<StarterAssets.ThirdPersonController>();var input=player.GetComponent<UnityEngine.InputSystem.PlayerInput>();var animator=player.GetComponentInChildren<Animator>();bool me=mover&&mover.enabled,ie=input&&input.enabled,contacted=false;
 try{if(mover){mover.ResetInteractionLocomotion();mover.enabled=false;}if(input)input.enabled=false;TorchTarget=heatSeals[index];var facing=Vector3.ProjectOnPlane(TorchTarget.position-player.position,Vector3.up);var rot=facing.sqrMagnitude>.001f?Quaternion.LookRotation(facing):player.rotation;if(animator)animator.SetFloat(""Speed"",0);
 for(float t=0;t<1.8f;t+=Time.deltaTime){TorchBlend=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.65f))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.25f,1.8f,t)));player.rotation=Quaternion.Slerp(player.rotation,rot,Time.deltaTime*9);
 if(!contacted&&t>=.85f){contacted=true;if(index!=order[progress]){progress=0;foreach(var b in burning)if(b)b.SetActive(false);}else{if(burning.Length>index&&burning[index])burning[index].SetActive(true);progress++;}}yield return null;}
 if(progress==order.Length)TryOpen();
 }finally{TorchBlend=0;TorchTarget=null;if(mover){mover.ResetInteractionLocomotion();mover.enabled=me;}if(input)input.enabled=ie;busy=false;}}
");
        Patch("VenusSecretPassage", "void Update(){if(!player)", "void Update(){VenusCandleVfx23.Tick(this);if(!player)");
        Patch("VenusSecretPassage", "if(opening>.18f){var wallCollider=panel.GetComponent<Collider>();if(wallCollider)wallCollider.enabled=false;}", "if(opening>.8f){foreach(var wallCollider in panel.GetComponentsInChildren<Collider>())wallCollider.enabled=false;}");
        Region("VenusSecretPassage", " void OnGUI()", "\n}", @" void OnGUI(){if(IsOpen||Nearby()<0||Time.timeScale<=0)return;var style=new GUIStyle(GUI.skin.box){font=GameTypography.Body,fontSize=18,alignment=TextAnchor.MiddleCenter};GUI.Box(new Rect(Screen.width/2-240,Screen.height-100,480,55),busy?""Acendendo a vela..."":""[E] Acender vela com a tocha"",style);}");
        Patch("PlayerStatusHUD", "SetBar(patience, patienceEdge, patienceValue, Mathf.Clamp01(Patience / MaxPatience));", "if(patience) SetBar(patience, patienceEdge, patienceValue, Mathf.Clamp01(Patience / MaxPatience));");
        Patch("PlayerStatusHUD", "new Color(.66f,.015f,.018f)", "new Color(.045f,.65f,.16f)");
        Patch("PlayerStatusHUD", "new Color(1,.43f,.3f)", "new Color(.45f,1,.56f)");
        Patch("PlayerStatusHUD", "new Color(.32f,.025f,.018f)", "new Color(.04f,.23f,.07f)");
        Patch("PlayerStatusHUD", @"Bar(""VIDA"",new Vector2(65,-82)", @"Bar(""VIDA"",new Vector2(65,-30)");
        string hp = S + "PlayerStatusHUD.cs", ht = File.ReadAllText(hp); int pi = ht.IndexOf(@"Bar(""PACI", StringComparison.Ordinal); if (pi >= 0) { int pe = ht.IndexOf(";", pi); ht = ht.Remove(pi, pe - pi + 1); File.WriteAllText(hp, ht); }
        var setup = EditorSceneManager.GetSceneManagerSetup(); try
        {
            var hub = EditorSceneManager.OpenScene("Assets/Scenes/FaseVenus.unity"); Backup(hub.path); var door = All<VenusStructureDoor>(hub).Single(d => d.destinationScene == "Venus_Usina"); Vector3 normal = Vector3.ProjectOnPlane(door.liftGate.forward, Vector3.up).normalized; float sign = Mathf.Sign(Vector3.Dot(door.transform.position - door.liftGate.position, normal)); Vector3 outside = normal * (sign == 0 ? 1 : sign); var end = door.liftGate.position - outside * 2.6f; end.y = 5; door.walkingEntrance.position = end; EditorUtility.SetDirty(door.walkingEntrance); EditorUtility.SetDirty(door); EditorSceneManager.MarkSceneDirty(hub); EditorSceneManager.SaveScene(hub);
            var s = EditorSceneManager.OpenScene("Assets/Scenes/VenusInteriores/Venus_Fortaleza.unity"); Backup(s.path); var all = All<Transform>(s); var secrets = All<VenusSecretPassage>(s).Where(p => p.gameObject.activeInHierarchy).OrderBy(p => p.transform.position.z).ToArray(); if (secrets.Length != 3 && secrets.Length != 2) throw new Exception("Quantidade inesperada de puzzles"); foreach (var extra in secrets.Skip(2)) extra.gameObject.SetActive(false);
            var wax = Mat("Cera marfim", new Color(.88f, .78f, .55f)); var metal = Mat("Bronze dos casticais", new Color(.24f, .14f, .055f)); var wick = Mat("Pavio carbonizado", new Color(.06f, .035f, .015f)); var fire = FlameMaterial();
            for (int k = 0; k < 2; k++)
            {
                var p = secrets[k]; p.order = k == 0 ? new[] { 1, 0, 2 } : new[] { 0, 2, 1 }; p.radius = 1.8f; p.slide = new Vector3(0, -7, 0); var flames = new List<GameObject>(); foreach (var c in p.panel.GetComponentsInChildren<Collider>(true)) { c.enabled = true; c.isTrigger = false; }
                for (int i = 0; i < 3; i++)
                {
                    var seal = p.heatSeals[i]; foreach (Transform child in seal) child.gameObject.SetActive(false);
                    Part(seal, "Placa do castical", new Vector3(0, -.18f, .1f), new Vector3(.24f, .48f, .08f), metal, PrimitiveType.Cube);
                    Part(seal, "Braco do castical", new Vector3(0, -.27f, -.13f), new Vector3(.08f, .07f, .44f), metal, PrimitiveType.Cube);
                    Part(seal, "Prato de bronze", new Vector3(0, -.23f, -.3f), new Vector3(.3f, .035f, .3f), metal, PrimitiveType.Cylinder);
                    Part(seal, "Vela de cera", new Vector3(0, -.08f, -.3f), new Vector3(.13f, .14f, .13f), wax, PrimitiveType.Cylinder);
                    Part(seal, "Pavio", new Vector3(0, .07f, -.3f), new Vector3(.018f, .025f, .018f), wick, PrimitiveType.Cylinder);
                    var target = new GameObject("Ponto do pavio").transform; target.SetParent(p.transform, false); target.SetPositionAndRotation(seal.TransformPoint(new Vector3(0, .10f, -.3f)), seal.rotation); var burning = new GameObject("Chama da vela " + (i + 1)); burning.transform.SetParent(target, false); MakeFlame(burning, fire); burning.SetActive(false); flames.Add(burning);
                    var label = new GameObject("Numero da vela").AddComponent<TextMesh>(); label.transform.SetParent(seal, false); label.transform.localPosition = new Vector3(0, -.44f, -.07f); label.characterSize = .07f; label.fontSize = 44; label.anchor = TextAnchor.MiddleCenter; label.text = (i + 1).ToString(); label.color = new Color(.95f, .8f, .4f); p.heatSeals[i] = target;
                }
                p.burning = flames.ToArray(); EditorUtility.SetDirty(p);
            }
            int walls = 0; foreach (var mf in all.Select(t => t.GetComponent<MeshFilter>()).Where(m => m && m.sharedMesh && m.gameObject.activeInHierarchy && (m.name.Contains("Wall") || m.name.Contains("Cantaria")))) { var c = mf.GetComponent<Collider>(); if (!c) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; walls++; } else { c.enabled = true; c.isTrigger = false; } }
            int floors = 0; foreach (var floor in all.Where(t => t.name == "Laje da galeria" && t.gameObject.activeInHierarchy)) { var pos = floor.position; pos.y = -.2f; floor.position = pos; floors++; }
            var floorsAll = all.Where(t => t.gameObject.activeInHierarchy && (t.name == "Laje da galeria" || t.name.StartsWith("Floor_Flat"))).Select(t => t.GetComponent<Renderer>()).Where(r => r && r.bounds.max.y < .2f).ToArray(); foreach (var cell in floorsAll.GroupBy(r => new Vector2(Mathf.Round(r.bounds.center.x * 10), Mathf.Round(r.bounds.center.z * 10)))) foreach (var duplicate in cell.OrderByDescending(r => r.name == "Laje da galeria").Skip(1)) duplicate.gameObject.SetActive(false);
            var traps = All<VenusMechanicalTrap>(s).Where(t => t.gameObject.activeInHierarchy).ToArray(); if (!all.Any(t => t.name == "Reforcos de armadilhas 23")) { var group = new GameObject("Reforcos de armadilhas 23").transform; SceneManager.MoveGameObjectToScene(group.gameObject, s); var axe = traps.First(t => t.kind == VenusMechanicalTrap.Kind.Pendulum); CloneTrap(axe, group, new Vector3(22, 0, 50), .75f); CloneTrap(axe, group, new Vector3(22, 0, 58), 1.5f); var arrows = traps.First(t => t.kind == VenusMechanicalTrap.Kind.Arrows); CloneTrap(arrows, group, new Vector3(-14, 0, 36), .6f); CloneTrap(arrows, group, new Vector3(-14, 0, 60), 1.1f); var spikes = traps.First(t => t.kind == VenusMechanicalTrap.Kind.Spikes); CloneTrap(spikes, group, new Vector3(22, 0, 30), .65f); CloneTrap(spikes, group, new Vector3(22, 0, 38), 1.3f); CloneTrap(spikes, group, new Vector3(-14, 0, 56), .9f); }
            foreach (var trap in All<VenusMechanicalTrap>(s).Where(t => t.gameObject.activeInHierarchy && t.kind == VenusMechanicalTrap.Kind.Arrows)) { var list = trap.moving.ToList(); for (int i = list.Count; i < 7; i++) { var copy = UnityEngine.Object.Instantiate(list[0], list[0].parent); copy.name = "Flecha adicional 23 " + i; var pos = list[0].localPosition; pos.z = -1.5f + i * .5f; pos.y = i % 2 == 0 ? 1.3f : .75f; copy.localPosition = pos; list.Add(copy); } trap.moving = list.ToArray(); trap.arrowCooldown = 1.45f; trap.arrowWarning = .6f; EditorUtility.SetDirty(trap); }
            Physics.SyncTransforms(); EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s); AssetDatabase.SaveAssets(); File.WriteAllText(B + "applied.txt", "Dois puzzles: 2-1-3 e 1-3-2; extra desativado. " + floors + " lajes niveladas; " + walls + " colliders adicionados. Machados +2; flechas +2 mecanismos, minimo 7 por mecanismo; espinhos +3 mecanismos. Garagem alinhada ao portao; tocha alinhada pela malha a palma; HUD unico verde."); Debug.Log("VENUS23 APLICADO");
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); AssetDatabase.Refresh(); }
    }
    static Material Mat(string name, Color c) { string path = "Assets/Resources/Venus/Final22/" + name + "23.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.color = c; AssetDatabase.CreateAsset(m, path); } return m; }
    static GameObject Part(Transform parent, string name, Vector3 p, Vector3 scale, Material mat, PrimitiveType kind) { var go = GameObject.CreatePrimitive(kind); go.name = name; go.transform.SetParent(parent, false); go.transform.localPosition = p; go.transform.localScale = scale; go.GetComponent<Renderer>().sharedMaterial = mat; UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>()); return go; }
    static void CloneTrap(VenusMechanicalTrap src, Transform parent, Vector3 p, float phase) { var g = UnityEngine.Object.Instantiate(src.gameObject, parent); g.name = src.kind + " adicional 23"; g.transform.position = p; g.GetComponent<VenusMechanicalTrap>().phaseOffset = phase; }
    static Material FlameMaterial() { string path = "Assets/Resources/Venus/Final22/ChamaVela23.mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(path); if (mat) return mat; var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false); texture.wrapMode = TextureWrapMode.Clamp; for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float h = y / 63f, u = (x / 63f - .5f) * 2, width = Mathf.Lerp(.8f, .02f, h); float a = Mathf.Clamp01((1 - Mathf.Abs(u) / width) * 4) * Mathf.Sin(h * Mathf.PI); texture.SetPixel(x, y, new Color(1, 1, 1, a)); } texture.Apply(); AssetDatabase.CreateAsset(texture, "Assets/Resources/Venus/Final22/ChamaVela23.asset"); mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); mat.SetTexture("_BaseMap", texture); mat.SetColor("_BaseColor", Color.white); mat.SetFloat("_Surface", 1); mat.SetFloat("_Blend", 0); mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); mat.SetFloat("_ZWrite", 0); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mat.renderQueue = 3000; AssetDatabase.CreateAsset(mat, path); return mat; }
    static void MakeFlame(GameObject root, Material material) { var ps = root.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var main = ps.main; main.loop = true; main.startLifetime = .4f; main.startSpeed = .17f; main.startSize = new ParticleSystem.MinMaxCurve(.10f, .16f); main.startColor = new Color(1, .63f, .13f, .9f); main.maxParticles = 24; main.simulationSpace = ParticleSystemSimulationSpace.Local; var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 3; shape.radius = .015f; shape.rotation = new Vector3(-90, 0, 0); var emission = ps.emission; emission.rateOverTime = 28; var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, .05f)); var color = ps.colorOverLifetime; color.enabled = true; var gradient = new Gradient(); gradient.SetKeys(new[] { new GradientColorKey(new Color(1, .92f, .44f), 0), new GradientColorKey(new Color(1, .22f, .015f), 1) }, new[] { new GradientAlphaKey(.9f, 0), new GradientAlphaKey(0, 1) }); color.color = gradient; root.GetComponent<ParticleSystemRenderer>().sharedMaterial = material; var light = new GameObject("Luz da vela").AddComponent<Light>(); light.transform.SetParent(root.transform, false); light.color = new Color(1, .61f, .25f); light.range = 3.2f; light.intensity = 1.4f; ps.Play(); }
}
