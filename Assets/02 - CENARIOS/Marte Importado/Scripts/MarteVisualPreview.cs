using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Marte
{
    public sealed class MarteVisualPreview : MonoBehaviour
    {
        private const string ScenePath = "Assets/Scenes/FaseMarte.unity";
        private readonly List<(MeshRenderer renderer, Material[] original, Material[] illustrated)> surfaces = new();
        private readonly List<GameObject> outlines = new();
        private readonly Dictionary<Material, Material> replacements = new();
        private Material ink;
        private bool illustrated;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= AddPreview;
            SceneManager.sceneLoaded += AddPreview;
        }

        private static void AddPreview(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != ScenePath)
                return;

            var host = new GameObject("Prévia visual de Marte");
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<MarteVisualPreview>().Prepare(scene);
        }

        private void Prepare(Scene scene)
        {
            var surfaceShader = Resources.Load<Shader>("MarteIllustrated");
            var inkShader = Resources.Load<Shader>("MarteInk");
            if (!surfaceShader || !surfaceShader.isSupported)
                return;

            if (inkShader && inkShader.isSupported)
                ink = new Material(inkShader);

            foreach (var root in scene.GetRootGameObjects())
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.GetComponentInParent<Animator>() || renderer.HasPropertyBlock() ||
                    renderer.name.StartsWith("Solo_", System.StringComparison.Ordinal) ||
                    IsLandscapeRock(renderer.transform))
                    continue;
                var original = renderer.sharedMaterials;
                var materials = (Material[])original.Clone();
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    var source = original[i];
                    if (!source || !IsOpaqueSurface(source))
                        continue;
                    if (!replacements.TryGetValue(source, out var replacement))
                    {
                        replacement = new Material(surfaceShader);
                        replacement.SetColor("_BaseColor", source.GetColor("_BaseColor"));
                        replacement.SetFloat("_Cull", source.GetFloat("_Cull"));
                        if (source.HasProperty("_BaseMap") && source.GetTexture("_BaseMap"))
                        {
                            replacement.SetTexture("_BaseMap", source.GetTexture("_BaseMap"));
                            replacement.SetTextureScale("_BaseMap", source.GetTextureScale("_BaseMap"));
                            replacement.SetTextureOffset("_BaseMap", source.GetTextureOffset("_BaseMap"));
                        }
                        replacements.Add(source, replacement);
                    }

                    materials[i] = replacement;
                    changed = true;
                }

                if (!changed)
                    continue;

                surfaces.Add((renderer, original, materials));
                if (ink && original.Length == 1 && IsOpaqueSurface(original[0]) && IsEntranceDetail(renderer.transform))
                    AddOutline(renderer);
            }

            SetIllustrated(true);
        }

        private static bool IsOpaqueSurface(Material material)
        {
            if (material.renderQueue > (int)RenderQueue.GeometryLast || material.IsKeywordEnabled("_ALPHATEST_ON"))
                return false;

            if (material.IsKeywordEnabled("_EMISSION") ||
                (material.HasProperty("_EmissionColor") && material.GetColor("_EmissionColor").maxColorComponent > 0f))
                return false;

            var shader = material.shader.name;
            return shader == "Universal Render Pipeline/Lit" || shader == "Universal Render Pipeline/Simple Lit";
        }

        private static bool IsLandscapeRock(Transform part)
        {
            for (var ancestor = part; ancestor; ancestor = ancestor.parent)
            {
                var name = ancestor.name;
                if (name.StartsWith("Serra", System.StringComparison.Ordinal) ||
                    name.StartsWith("Montanha", System.StringComparison.Ordinal) ||
                    name.StartsWith("Terreno", System.StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        private static bool IsEntranceDetail(Transform part)
        {
            for (var parent = part.parent; parent; parent = parent.parent)
                if (parent.name == "Entrada da arena - Portao dos tres selos")
                    return true;
            return false;
        }

        private void AddOutline(MeshRenderer source)
        {
            var mesh = source.GetComponent<MeshFilter>();
            if (!mesh || !mesh.sharedMesh || mesh.sharedMesh.subMeshCount != 1)
                return;

            var outline = new GameObject("Traço da prévia") { layer = source.gameObject.layer };
            outline.SetActive(false);
            outline.transform.SetParent(source.transform, false);
            outline.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
            var renderer = outline.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ink;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            outlines.Add(outline);
        }

        private void Update()
        {
            if (Keyboard.current?.f8Key.wasPressedThisFrame == true)
                SetIllustrated(!illustrated);
        }

        public void SetIllustrated(bool value)
        {
            if (illustrated == value)
                return;

            illustrated = value;
            foreach (var surface in surfaces)
                if (surface.renderer)
                    surface.renderer.sharedMaterials = value ? surface.illustrated : surface.original;

            foreach (var outline in outlines)
                if (outline)
                    outline.SetActive(value);
        }

        private void OnDestroy()
        {
            SetIllustrated(false);
            foreach (var outline in outlines)
                if (outline)
                    Destroy(outline);
            foreach (var material in replacements.Values)
                Destroy(material);
            if (ink)
                Destroy(ink);
        }
    }
}
