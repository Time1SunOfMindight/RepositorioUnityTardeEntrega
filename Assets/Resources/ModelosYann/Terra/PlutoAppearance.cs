using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlutoAppearance : MonoBehaviour
{
    readonly Dictionary<Color32, Material> colors = new();
    Mesh restingArms;

    public void Apply(Renderer[] renderers, Transform facing)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) return;

        foreach (var renderer in renderers)
        {
            Color32 color;
            switch (renderer.name)
            {
                case "polySurface19":
                case "polySurface15":
                case "pSphere1":
                    color = new Color32(179, 134, 94, 255);
                    break;
                case "polySurface14":
                    color = new Color32(226, 224, 217, 255);
                    break;
                case "polySurface10":
                case "polySurface11":
                case "pasted__polySurface10":
                    color = new Color32(186, 96, 31, 255);
                    break;
                case "LP":
                    color = new Color32(44, 35, 28, 255);
                    break;
                case "polySurface539":
                    color = new Color32(31, 15, 12, 255);
                    break;
                default:
                    continue;
            }
            if (!colors.TryGetValue(color, out var material))
            {
                material = new Material(shader) { color = color };
                material.SetFloat("_Smoothness", .16f);
                colors.Add(color, material);
            }
            var slots = renderer.sharedMaterials;
            for (int slot = 0; slot < slots.Length; slot++) slots[slot] = material;
            renderer.sharedMaterials = slots;

            if (renderer.name == "polySurface19" && renderer.TryGetComponent<MeshFilter>(out var filter))
                LowerArms(filter, facing);
        }
    }

    void LowerArms(MeshFilter filter, Transform facing)
    {
        var source = filter.sharedMesh;
        if (!source || !source.isReadable || restingArms) return;
        var bounds = filter.GetComponent<Renderer>().bounds;
        var lateral = facing.right;
        var points = source.vertices;
        var normals = source.normals;
        float height = bounds.size.y;
        if (height <= .001f) return;

        for (int i = 0; i < points.Length; i++)
        {
            var point = filter.transform.TransformPoint(points[i]);
            float distance = Vector3.Dot(point - bounds.center, lateral);
            float reach = Mathf.Abs(distance) / height;
            float weight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.19f, .37f, reach));
            if (weight <= 0f) continue;

            float side = Mathf.Sign(distance);
            var shoulder = bounds.center + lateral * (side * .14f * height);
            shoulder.y = bounds.min.y + height * .69f;
            var axis = Vector3.Cross(lateral * side, Vector3.down);
            var rotation = Quaternion.AngleAxis(24f * weight, axis);
            points[i] = filter.transform.InverseTransformPoint(shoulder + rotation * (point - shoulder));
            if (i < normals.Length)
                normals[i] = filter.transform.InverseTransformDirection(rotation * filter.transform.TransformDirection(normals[i]));
        }

        restingArms = Instantiate(source);
        restingArms.name = "Plutão / braços relaxados";
        restingArms.vertices = points;
        if (normals.Length == points.Length) restingArms.normals = normals;
        restingArms.RecalculateBounds();
        filter.sharedMesh = restingArms;
    }

    void OnDestroy()
    {
        foreach (var material in colors.Values) Destroy(material);
        if (restingArms) Destroy(restingArms);
    }
}
