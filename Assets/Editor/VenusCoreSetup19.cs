using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;


public static class VenusCoreSetup19
{
    const string W = "C:/Users/49958944898/Documents/Codex/2026-11-19/new-chat/work/";
    const string TowerPath = "Assets/Scenes/VenusInteriores/Venus_TorreCentral.unity";
    static VenusCoreSetup19() { EditorApplication.update += Tick; }
    static void Tick()
    {
        if (!File.Exists(W + "core-setup19.request") || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(W + "core-setup19.request");
        if (File.Exists(W + "core-setup19.done")) return;
        try { Install(); }
        catch (Exception e) { File.WriteAllText(W + "core-setup19.error", e.ToString()); Debug.LogException(e); }
    }
    static Material Mat(string name, Color color)
    {
        const string folder = "Assets/VenusCoreFinal19";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "VenusCoreFinal19");
        string path = folder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.color = color; m.SetFloat("_Smoothness", .25f); AssetDatabase.CreateAsset(m, path); }
        return m;
    }
    static Transform Part(Transform root, string name, Vector3 pos, Vector3 size, Material material, bool solid = false)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name;
        g.transform.SetParent(root, false); g.transform.localPosition = pos; g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid) UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
        return g.transform;
    }
    static void Install()
    {
        var original = SceneManager.GetActiveScene();
        var tower = SceneManager.GetSceneByPath(TowerPath); bool own = !tower.isLoaded;
        try
        {
            if (own) tower = EditorSceneManager.OpenScene(TowerPath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(tower);
            var all = tower.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            var core = all.Single(t => t.name == "Nucleo da torre" && t.gameObject.activeInHierarchy);
            if (all.Any(t => t.name == "Final de Venus - alavanca do nucleo")) throw new InvalidOperationException("A alavanca final jÃ¡ existe; nada foi duplicado.");
            string backup = W + "Venus_TorreCentral-before-core19.unity";
            if (!File.Exists(backup)) File.Copy(TowerPath, backup);
            var metal = Mat("Metal da alavanca", new Color(.1f, .12f, .14f));
            var copper = Mat("Cobre da alavanca", new Color(.55f, .27f, .1f));
            var handle = Mat("Empunhadura", new Color(.18f, .4f, .42f));
            var root = new GameObject("Final de Venus - alavanca do nucleo").transform;
            root.position = new Vector3(core.position.x, 0, core.position.z - 6.5f);
            Physics.SyncTransforms();
            var groundHits = Physics.RaycastAll(root.position + Vector3.up * 2, Vector3.down, 5, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => h.collider.gameObject.scene == tower && h.normal.y > .7f && !h.collider.GetComponentInParent<StarterAssets.ThirdPersonController>()).OrderBy(h => h.distance).ToArray();
            if (groundHits.Length > 0) root.position = new Vector3(root.position.x, groundHits[0].point.y, root.position.z);
            Part(root, "Base firme", new Vector3(0, .12f, 0), new Vector3(.75f, .24f, .65f), metal, true);
            Part(root, "Coluna de cobre", new Vector3(0, .65f, 0), new Vector3(.36f, 1.05f, .4f), copper, true);
            var pivot = new GameObject("Pivo da alavanca").transform; pivot.SetParent(root, false); pivot.localPosition = Vector3.up * 1.06f;
            Part(pivot, "Haste", new Vector3(0, .23f, 0), new Vector3(.09f, .46f, .09f), metal);
            var grip = Part(pivot, "Empunhadura - contato da mao direita", new Vector3(0, .47f, 0), new Vector3(.44f, .14f, .14f), handle);
            var contact = new GameObject("Contato da palma").transform; contact.SetParent(grip, false); contact.localPosition = Vector3.zero;
            var stand = new GameObject("Posicao do jogador").transform; stand.SetParent(root, false); stand.localPosition = new Vector3(-.25f, 0, -.55f);
            var sequence = root.gameObject.AddComponent<VenusCoreSequence19>();
            sequence.leverPivot = pivot; sequence.grip = contact; sequence.standPoint = stand; sequence.core = core;
            var labelObject = new GameObject("Identificacao da alavanca"); labelObject.transform.SetParent(root, false); labelObject.transform.localPosition = new Vector3(0, 1.93f, 0); labelObject.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var label = labelObject.AddComponent<TMPro.TextMeshPro>(); label.text = "ATIVAR NÃšCLEO"; label.font = TMPro.TMP_Settings.defaultFontAsset; label.fontSize = 1.8f; label.alignment = TMPro.TextAlignmentOptions.Center; label.rectTransform.sizeDelta = new Vector2(2.5f, .4f); label.color = new Color(.6f, 1, 1);
            EditorSceneManager.MarkSceneDirty(tower);
            if (!EditorSceneManager.SaveScene(tower)) throw new IOException("NÃ£o foi possÃ­vel salvar a alavanca.");
            AssetDatabase.SaveAssets();
            File.WriteAllText(W + "core-setup19.done", "Alavanca instalada em " + root.position + "; nÃºcleo=" + core.position + "; cena original preservada=" + original.path + "; backup=" + backup);
            Debug.Log("VENUS CORE19: alavanca instalada. Outras cenas preservadas.");
        }
        finally
        {
            if (own && tower.isLoaded) EditorSceneManager.CloseScene(tower, true);
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
        }
    }
}
