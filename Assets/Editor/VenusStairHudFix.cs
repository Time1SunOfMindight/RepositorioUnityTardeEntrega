using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class VenusStairHudFix
{
    static VenusStairHudFix() { EditorApplication.delayCall += Auto; }
    static void Auto() { if (!EditorApplication.isPlayingOrWillChangePlaymode && !SessionState.GetBool("TowerStairFixedV2", false)) Apply(); }
    [MenuItem("Tools/Venus/Reconstruir escada da torre")]
    static void Apply()
    {
        var scene = SceneManager.GetActiveScene(); if (scene.name != "FaseVenus") return;
        var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        var root = all.Single(t => t.name == "Escada de acesso - torre central");
        if (root.Find("Escada reta definitiva")) { SessionState.SetBool("TowerStairFixedV2", true); return; }
        var old = root.GetComponentsInChildren<Renderer>().Where(r => r.gameObject.activeInHierarchy).ToArray();
        var landing = root.Find("Piso do acesso").GetComponent<Renderer>();
        var lowest = old.OrderBy(r => r.bounds.max.y).First().bounds;
        float high = landing.bounds.max.y, end = landing.bounds.min.z;
        float x = landing.bounds.center.x, width = landing.bounds.size.x;
        Physics.SyncTransforms();
        var hits = Physics.RaycastAll(new Vector3(x, lowest.max.y + .2f, lowest.min.z + .1f), Vector3.down, 30, ~0, QueryTriggerInteraction.Ignore)
        .Where(h => !h.collider.transform.IsChildOf(root) && h.collider.gameObject.scene == scene && h.normal.y > .8f && h.point.y < lowest.max.y + .05f).OrderByDescending(h => h.point.y).ToArray();
        if (hits.Length == 0) throw new Exception("Piso na base da escada nao encontrado");
        float low = hits[0].point.y;
        float length = Mathf.Max(end - lowest.min.z, (high - low) / Mathf.Tan(28 * Mathf.Deg2Rad));
        float start = end - length;
        int count = Mathf.CeilToInt((high - low) / .18f);
        if (count < 2) throw new Exception("Altura invalida");
        float rise = (high - low) / count, run = length / count, left = x - width * .5f, right = x + width * .5f, bottom = low - .12f;
        Undo.RegisterFullObjectHierarchyUndo(root.gameObject, "Reconstruir escada da torre");
        foreach (var r in old) if (r != landing) r.gameObject.SetActive(false);
        var group = new GameObject("Escada reta definitiva").transform; group.SetParent(root, true); group.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var v = new List<Vector3>(); var tri = new List<int>();
        Action<Vector3, Vector3, Vector3, Vector3> quad = (a, b, c, d) => { int n = v.Count; v.AddRange(new[] { a, b, c, d }); tri.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 }); };
        for (int i = 0; i < count; i++)
        {
            float a = start + i * run, b = start + (i + 1) * run, y = low + (i + 1) * rise, prev = low + i * rise;
            quad(new Vector3(left, y, a), new Vector3(left, y, b), new Vector3(right, y, b), new Vector3(right, y, a));
            quad(new Vector3(left, prev, a), new Vector3(left, y, a), new Vector3(right, y, a), new Vector3(right, prev, a));
            quad(new Vector3(left, bottom, a), new Vector3(left, bottom, b), new Vector3(left, y, b), new Vector3(left, y, a));
            quad(new Vector3(right, bottom, b), new Vector3(right, bottom, a), new Vector3(right, y, a), new Vector3(right, y, b));
        }
        quad(new Vector3(left, bottom, end), new Vector3(right, bottom, end), new Vector3(right, high, end), new Vector3(left, high, end));
        var mesh = new Mesh(); mesh.name = "EscadaTorreUniforme"; mesh.SetVertices(v); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        Save(mesh, "Assets/VenusEscadaTorreUniforme.asset");
        var visual = new GameObject("Degraus e base alinhados", typeof(MeshFilter), typeof(MeshRenderer)); visual.transform.SetParent(group, true);
        visual.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/VenusEscadaTorreUniforme.asset"); visual.GetComponent<Renderer>().sharedMaterial = landing.sharedMaterial;
        var ramp = new Mesh(); ramp.name = "ColisaoEscadaTorre"; ramp.vertices = new[] { new Vector3(left, low, start), new Vector3(left, high, end), new Vector3(right, high, end), new Vector3(right, low, start) }; ramp.triangles = new[] { 0, 1, 2, 0, 2, 3 }; ramp.RecalculateNormals(); ramp.RecalculateBounds(); Save(ramp, "Assets/VenusEscadaTorreColisao.asset");
        var col = new GameObject("Colisao lisa da subida", typeof(MeshCollider)); col.transform.SetParent(group, true); var mc = col.GetComponent<MeshCollider>(); mc.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/VenusEscadaTorreColisao.asset");
        Physics.SyncTransforms(); int points = 0;
        foreach (float lane in new[] { -.4f, 0, .4f }) for (int i = 0; i <= 60; i++)
        {
            float t = Mathf.Lerp(.001f, .999f, i / 60f); var p = new Vector3(x + width * lane, Mathf.Lerp(low, high, t) + 1, Mathf.Lerp(start, end, t));
            if (!mc.Raycast(new Ray(p, Vector3.down), out var hit, 2) || Mathf.Abs(hit.point.y - Mathf.Lerp(low, high, t)) > .005f) throw new Exception("Falha na superficie de subida"); points++;
        }
        SessionState.SetBool("TowerStairFixedV2", true); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = visual; if (SceneView.lastActiveSceneView) { SceneView.lastActiveSceneView.LookAt(new Vector3(x, (low + high) * .5f, (start + end) * .5f), Quaternion.Euler(22, 40, 0), length * .85f, false, true); }
        Debug.Log("TORRE ESCADA V2 OK: " + count + " degraus, altura=" + rise + ", piso=" + run + ", largura=" + width + ", base=" + low + ", topo=" + high + ", inicio=" + start + ", fim=" + end + ", verificacoes=" + points + "/183; blocos antigos desativados=" + (old.Length - 1));
        SceneView.RepaintAll();
    }
    static void Save(Mesh mesh, string path) { var old = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (old) EditorUtility.CopySerialized(mesh, old); else AssetDatabase.CreateAsset(mesh, path); }
}
