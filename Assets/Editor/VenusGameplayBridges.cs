using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class VenusGameplayBridges
{
    [MenuItem("Tools/Venus/Criar pontes de gameplay")]
    public static void Build()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.name != "FaseVenus") throw new InvalidOperationException("Abra FaseVenus antes de criar as pontes.");
        if (scene.GetRootGameObjects().Any(g => g.name == "Pontes - Gameplay Venus")) throw new InvalidOperationException("As pontes ja existem.");
        var renderers = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>()).ToArray();
        var hub = renderers.Single(r => r.name.StartsWith("BLOC", StringComparison.Ordinal));
        var targets = renderers.Where(r => r.transform.parent == hub.transform.parent).Where(r => r.name.StartsWith("bloquinhos_legais", StringComparison.Ordinal) || r.name == "pCube1" || r.name == "pCube2" || r.name == "pCube3").ToArray();
        if (targets.Length != 5) throw new InvalidOperationException("Esperadas cinco plataformas de destino; encontradas: " + targets.Length);
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Criar pontes de Venus");
        var root = new GameObject("Pontes - Gameplay Venus");
        Undo.RegisterCreatedObjectUndo(root, "Criar pontes de Venus");
        int count = 0;
        foreach (var target in targets)
        {
            Bounds a = hub.bounds, b = target.bounds;
            Vector3 direction = b.center - a.center;
            direction.y = 0;
            if (direction.sqrMagnitude < .01f) continue;
            direction.Normalize();
            float width = Mathf.Clamp(Mathf.Min(a.size.x, a.size.z, b.size.x, b.size.z) * .28f, 3f, 8f);
            Vector3 from = Edge(a, direction, width * .2f);
            Vector3 to = Edge(b, -direction, width * .2f);
            Vector3 delta = to - from;
            if (Vector3.Dot(delta, direction) <= 0) continue;
            var bridge = new GameObject("Ponte " + (++count) + " - " + target.name);
            bridge.transform.SetParent(root.transform, false);
            bridge.transform.position = (from + to) * .5f;
            bridge.transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
            float length = delta.magnitude;
            float thickness = .4f;
            Part(bridge.transform, "Piso - colisao", new Vector3(0, -thickness * .5f, 0), new Vector3(width, thickness, length), hub.sharedMaterial);
            float railWidth = .16f, railHeight = .9f;
            Part(bridge.transform, "Guarda-corpo esquerdo", new Vector3(-width * .5f + railWidth * .5f, railHeight * .5f, 0), new Vector3(railWidth, railHeight, length), hub.sharedMaterial);
            Part(bridge.transform, "Guarda-corpo direito", new Vector3(width * .5f - railWidth * .5f, railHeight * .5f, 0), new Vector3(railWidth, railHeight, length), hub.sharedMaterial);
        }
        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = root;
        SceneView.lastActiveSceneView?.FrameSelected();
        Debug.Log("Pontes Venus: " + count + " travessias criadas com piso, guarda-corpos e BoxColliders.");
    }
    static Vector3 Edge(Bounds bounds, Vector3 direction, float overlap)
    {
        float tx = Mathf.Abs(direction.x) > .0001f ? bounds.extents.x / Mathf.Abs(direction.x) : float.PositiveInfinity;
        float tz = Mathf.Abs(direction.z) > .0001f ? bounds.extents.z / Mathf.Abs(direction.z) : float.PositiveInfinity;
        Vector3 point = bounds.center + direction * Mathf.Max(0, Mathf.Min(tx, tz) - overlap);
        point.y = bounds.max.y + .025f;
        return point;
    }
    static void Part(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<MeshRenderer>().sharedMaterial = material;
        part.isStatic = true;
    }
}

