using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class VenusReplaceTowers
{
    [MenuItem("Tools/Venus/Aplicar novas torres")]
    public static void Replace()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.name != "FaseVenus") throw new InvalidOperationException("Abra FaseVenus.");
        if (scene.GetRootGameObjects().Any(g => g.name == "Torres atualizadas")) throw new InvalidOperationException("As novas torres ja foram aplicadas.");
        var centralModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/02 - CENARIOS/Venus/TorresAtualizadas/TorreCentral.fbx");
        var outerModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/02 - CENARIOS/Venus/TorresAtualizadas/TorreVenus.fbx");
        if (!centralModel || !outerModel) throw new InvalidOperationException("Modelos ainda nao importados.");
        var hub = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>()).Single(r => r.name.StartsWith("BLOC", StringComparison.Ordinal));
        var old = hub.transform.parent.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("Torre_", StringComparison.Ordinal)).ToArray();
        var central = old.Where(r => r.name.Contains("pCylinder2") || r.name.Contains("pSphere1")).ToArray();
        var outer = old.Except(central).ToArray();
        if (central.Length != 2 || outer.Length != 4) throw new InvalidOperationException("Conjunto original inesperado: " + string.Join(";", old.Select(r => r.name)));
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Substituir torres Venus");
        var root = new GameObject("Torres atualizadas");
        Undo.RegisterCreatedObjectUndo(root, "Substituir torres Venus");
        Place(centralModel, central, root.transform, "Torre central - novo modelo");
        for (int i = 0; i < outer.Length; i++) Place(outerModel, new[] { outer[i] }, root.transform, "Torre Venus " + (i + 1) + " - novo modelo");
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = root;
        SceneView.lastActiveSceneView?.FrameSelected();
        Debug.Log("Venus: torre central e quatro torres externas substituidas, com colisoes e dimensoes preservadas. Originais desativadas para recuperacao.");
    }
    static void Place(GameObject model, MeshRenderer[] originals, Transform parent, string name)
    {
        Bounds target = originals[0].bounds;
        foreach (var renderer in originals.Skip(1)) target.Encapsulate(renderer.bounds);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
        instance.name = name;
        Undo.RegisterCreatedObjectUndo(instance, "Adicionar torre");
        var renderers = instance.GetComponentsInChildren<MeshRenderer>();
        if (renderers.Length == 0) throw new InvalidOperationException("Modelo sem malha: " + name);
        Bounds source = Combined(renderers);
        if (source.size.y < .001f) throw new InvalidOperationException("Modelo sem altura.");
        instance.transform.localScale *= target.size.y / source.size.y;
        source = Combined(renderers);
        instance.transform.position += new Vector3(target.center.x - source.center.x, target.min.y - source.min.y, target.center.z - source.center.z);
        foreach (var filter in instance.GetComponentsInChildren<MeshFilter>())
        {
            if (!filter.sharedMesh) continue;
            var collider = filter.GetComponent<MeshCollider>();
            if (!collider) collider = Undo.AddComponent<MeshCollider>(filter.gameObject);
            collider.sharedMesh = filter.sharedMesh;
            filter.gameObject.isStatic = true;
        }
        foreach (var renderer in originals)
        {
            Undo.RecordObject(renderer.gameObject, "Desativar torre antiga");
            renderer.gameObject.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer.gameObject);
        }
        Debug.Log(name + " | bounds: " + Combined(renderers));
    }
    static Bounds Combined(MeshRenderer[] renderers)
    {
        Bounds result = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1)) result.Encapsulate(renderer.bounds);
        return result;
    }
}

