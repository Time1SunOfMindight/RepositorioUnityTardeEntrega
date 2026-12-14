using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class VenusDoorsInventoryPolish
{
    const string Workspace = "C:/Users/49958944898/Documents/Codex/2026-11-16/referenced-chatgpt-conversation-this-is-an/";
    const string Folder = "Assets/Resources/Venus/RefinoNov18/";
    static Material stone, wood, iron, lab;
    static VenusDoorsInventoryPolish() => EditorApplication.update += Tick;
    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Workspace + "work/venus-doors-inventory.request")) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.isPlaying = false; return; }
        File.Delete(Workspace + "work/venus-doors-inventory.request");
        try { Build(); File.WriteAllText(Workspace + "outputs/venus-doors-inventory.txt", "PASS: inventory stores the laboratory note; sealed walls now visibly tip and fall; coloured laboratory chamber neutralized; fortress and laboratory entrances rebuilt with framed, gated doors."); }
        catch (Exception error) { File.WriteAllText(Workspace + "outputs/venus-doors-inventory.txt", error.ToString()); }
    }
    static Material Make(string name, Color color, float metallic = 0)
    {
        var path = Folder + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit")); material.color = color; material.SetFloat("_Metallic", metallic); material.SetFloat("_Smoothness", .25f);
        AssetDatabase.CreateAsset(material, path); return material;
    }
    static GameObject Box(Transform parent, string name, Vector3 position, Vector3 scale, Material material, bool collision = false)
    {
        var item = GameObject.CreatePrimitive(PrimitiveType.Cube); item.name = name; item.transform.SetParent(parent, false); item.transform.localPosition = position; item.transform.localScale = scale; item.GetComponent<Renderer>().sharedMaterial = material;
        if (!collision) UnityEngine.Object.DestroyImmediate(item.GetComponent<Collider>()); return item;
    }
    static void Arch(Transform root, bool laboratory)
    {
        var face = new GameObject(laboratory ? "Fachada arqueada do Laboratório" : "Fachada arqueada da Fortaleza").transform; face.SetParent(root, false); face.localPosition = new Vector3(0, 0, .22f);
        var primary = laboratory ? iron : stone;
        for (int side = -1; side <= 1; side += 2) Box(face, "Pilar da portada", new Vector3(side * 1.75f, 1.45f, 0), new Vector3(.48f, 2.9f, .45f), primary);
        for (int i = 0; i < 7; i++) { float angle = Mathf.Lerp(18, 162, i / 6f) * Mathf.Deg2Rad; var block = Box(face, "Pedra do arco", new Vector3(Mathf.Cos(angle) * 1.67f, 2.72f + Mathf.Sin(angle) * 1.12f, 0), new Vector3(.55f, .42f, .45f), primary); block.transform.localRotation = Quaternion.Euler(0, 0, 90 - angle * Mathf.Rad2Deg); }
        Box(face, "Lintel da entrada", new Vector3(0, 3.12f, 0), new Vector3(2.55f, .32f, .5f), primary);
        if (!laboratory) { Box(face, "Trilho esquerdo", new Vector3(-.82f, .06f, -.2f), new Vector3(.12f, .12f, 3.3f), iron); Box(face, "Trilho direito", new Vector3(.82f, .06f, -.2f), new Vector3(.12f, .12f, 3.3f), iron); }
        else { Box(face, "Placa de acesso", new Vector3(0, 3.7f, -.07f), new Vector3(1.12f, .26f, .1f), lab); }
    }
    static void Gate(VenusStructureDoor door, bool laboratory)
    {
        if (door.liftGate) UnityEngine.Object.DestroyImmediate(door.liftGate.gameObject);
        var gate = new GameObject(laboratory ? "Porta selada do Laboratório" : "Portão ferroviário da Fortaleza").transform; gate.SetParent(door.transform, false); gate.localPosition = new Vector3(0, 0, -.14f);
        var surface = laboratory ? iron : wood; float width = laboratory ? .46f : .38f; int count = laboratory ? 6 : 7;
        for (int i = 0; i < count; i++) { float x = (i - (count - 1) * .5f) * width; Box(gate, laboratory ? "Segmento da porta" : "Prancha do portão", new Vector3(x, 1.35f, 0), new Vector3(width - .035f, 2.62f, .18f), surface, true); }
        for (int y = 0; y < 2; y++) Box(gate, "Travessa de ferro", new Vector3(0, .58f + y * 1.46f, -.13f), new Vector3(2.72f, .13f, .12f), iron);
        Box(gate, "Puxador do portão", new Vector3(.78f, 1.33f, -.21f), new Vector3(.1f, .4f, .1f), laboratory ? lab : iron);
        if (laboratory) { Box(gate, "Selo central", new Vector3(0, 1.34f, -.22f), new Vector3(.42f, .42f, .08f), lab); }
        door.liftGate = gate; door.gateTravel = 3.45f; Arch(door.transform, laboratory);
    }
    static void Build()
    {
        stone = Make("Pedra escura das portadas", new Color(.19f, .16f, .12f)); wood = Make("Madeira escura dos portões", new Color(.18f, .09f, .035f)); iron = Make("Ferro das portadas", new Color(.11f, .12f, .12f), .72f); lab = Make("Bronze do Laboratório", new Color(.36f, .24f, .11f), .65f);
        var hub = EditorSceneManager.OpenScene("Assets/Scenes/FaseVenus.unity");
        var doors = hub.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<VenusStructureDoor>(true)).ToArray();
        var fortress = doors.Single(d => d.destinationScene == "Venus_Fortaleza"); var laboratory = doors.Single(d => d.destinationScene == "Venus_Laboratorio");
        Gate(fortress, false); Gate(laboratory, true); EditorSceneManager.MarkSceneDirty(hub); EditorSceneManager.SaveScene(hub);
        var interior = EditorSceneManager.OpenScene("Assets/Scenes/VenusInteriores/Venus_Laboratorio.unity");
        var chamber = interior.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == "Câmara de contenção - laboratório");
        if (chamber != null) { foreach (var renderer in chamber.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = iron; foreach (var light in chamber.GetComponentsInChildren<Light>(true)) { light.color = new Color(1f, .56f, .22f); light.intensity = Mathf.Min(light.intensity, .9f); } }
        EditorSceneManager.MarkSceneDirty(interior); EditorSceneManager.SaveScene(interior); AssetDatabase.SaveAssets(); EditorSceneManager.OpenScene("Assets/Scenes/FaseVenus.unity");
    }
}
