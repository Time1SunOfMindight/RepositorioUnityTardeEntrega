using System.Collections.Generic;
using UnityEngine;

public sealed class TerraCorrigidaLandscape : MonoBehaviour
{
    readonly List<Object> generated = new List<Object>();

    void Start()
    {
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            if (root.name != "Cenário Terra atualizado") continue;
            Decorate(root);
            break;
        }
    }

    void Decorate(GameObject model)
    {
        foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.name == "polySurface1854" || filter.name == "gelo_da_montanha" ||
                (filter.transform.parent && filter.transform.parent.name == "montanhas"))
                ShapeRidge(filter);
        }
    }

    void ShapeRidge(MeshFilter filter)
    {
        var original = filter.sharedMesh;
        if (!original || !original.isReadable) return;
        var mesh = Instantiate(original);
        var points = mesh.vertices;
        var matrix = filter.transform.localToWorldMatrix;
        var inverse = filter.transform.worldToLocalMatrix;
        for (int i = 0; i < points.Length; i++)
        {
            Vector3 p = matrix.MultiplyPoint3x4(points[i]);
            float angle = Mathf.Atan2(p.z, p.x);
            float aboveBase = Mathf.Max(0, p.y + 90);
            float strength = Mathf.SmoothStep(0, 1, Mathf.Clamp01(aboveBase / 480f));
            float height = .95f + .24f * Mathf.Sin(5 * angle + .4f) + .17f * Mathf.Sin(11 * angle);
            p.y = -90 + aboveBase * Mathf.Lerp(1, height, strength);
            p.x += strength * (76 * Mathf.Sin(angle * 9) + 30 * Mathf.Cos(angle * 17));
            p.z += strength * (72 * Mathf.Cos(angle * 7) + 28 * Mathf.Sin(angle * 16));
            points[i] = inverse.MultiplyPoint3x4(p);
        }
        mesh.vertices = points;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        filter.sharedMesh = mesh;
        generated.Add(mesh);
    }

    void OnDestroy()
    {
        foreach (var asset in generated)
            if (asset) Destroy(asset);
    }
}
