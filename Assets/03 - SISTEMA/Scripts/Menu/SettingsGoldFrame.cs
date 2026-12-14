using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
internal sealed class SettingsGoldFrame : MaskableGraphic
{
    internal float Thickness = 2;
    static readonly Color32 Dark = new Color32(43, 25, 10, 225);
    static readonly Color32 Light = new Color32(239, 207, 148, 255);
    static readonly Color32 Bronze = new Color32(151, 103, 49, 255);
    static readonly Color32 Gleam = new Color32(255, 235, 198, 255);

    protected override void OnEnable(){if(!GetComponent<CanvasRenderer>())gameObject.AddComponent<CanvasRenderer>();base.OnEnable();}

    protected override void OnPopulateMesh(VertexHelper vertices)
    {
        vertices.Clear();
        var rect = GetPixelAdjustedRect();
        var expanded = Rect.MinMaxRect(rect.xMin - 1, rect.yMin - 1, rect.xMax + 1, rect.yMax + 1);
        DrawFrame(vertices, expanded, Thickness + 2, Dark, Dark, Dark);
        DrawFrame(vertices, rect, Thickness, Light, Bronze, Gleam);
    }

    static void DrawFrame(VertexHelper mesh, Rect rect, float width, Color32 left, Color32 middle, Color32 right)
    {
        float transition = Mathf.Lerp(rect.xMin, rect.xMax, .86f);
        foreach (float y in new[] { rect.yMin, rect.yMax - width })
        {
            Quad(mesh, rect.xMin, y, transition, y + width, left, middle);
            Quad(mesh, transition, y, rect.xMax, y + width, middle, right);
        }
        Quad(mesh, rect.xMin, rect.yMin + width, rect.xMin + width, rect.yMax - width, left, left);
        Quad(mesh, rect.xMax - width, rect.yMin + width, rect.xMax, rect.yMax - width, middle, right);
    }

    static void Quad(VertexHelper mesh, float xMin, float yMin, float xMax, float yMax, Color32 left, Color32 right)
    {
        int index = mesh.currentVertCount;
        mesh.AddVert(new Vector3(xMin, yMin), left, Vector2.zero);
        mesh.AddVert(new Vector3(xMin, yMax), left, Vector2.zero);
        mesh.AddVert(new Vector3(xMax, yMax), right, Vector2.zero);
        mesh.AddVert(new Vector3(xMax, yMin), right, Vector2.zero);
        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index, index + 2, index + 3);
    }
}
