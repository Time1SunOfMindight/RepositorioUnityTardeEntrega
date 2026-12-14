using System;
using System.Linq;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class ApplyFortalezaVenus
{
    private const string FortressPath = "Assets/Scenes/VenusInteriores/Venus_Fortaleza.unity";
    private const string LabPath = "Assets/Scenes/VenusInteriores/Venus_Laboratorio.unity";
    private const string ExteriorPath = "Assets/Scenes/FaseVenus.unity";

    [MenuItem("Tools/Venus/Aplicar ajustes da Fortaleza e de Vênus")]
    private static void ApplyFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Run();
    }

    public static void Run()
    {
        var previous = EditorSceneManager.GetSceneManagerSetup();
        var backup = Path.Combine("VenusPolishBackups", "Fortaleza-Venus-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(backup);
        foreach (string path in new[] { FortressPath, ExteriorPath })
            File.Copy(path, Path.Combine(backup, Path.GetFileName(path)));
        bool saving = false;
        try
        {
            var lab = EditorSceneManager.OpenScene(LabPath);
            var note = Components<VenusLabRiddle>(lab).Single().note;
            var mesh = note.GetComponent<MeshFilter>().sharedMesh;
            var materials = note.GetComponent<MeshRenderer>().sharedMaterials;
            Vector3 dimensions = note.lossyScale;
            var fortress = EditorSceneManager.OpenScene(FortressPath);
            var exterior = EditorSceneManager.OpenScene(ExteriorPath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(exterior);
            FixFortress(fortress);
            FixExterior(exterior, mesh, materials, dimensions);
            saving = true;
            Save(fortress);
            Save(exterior);
            Debug.Log("FORTALEZA_VENUS_VALIDATED");
        }
        catch
        {
            if (saving)
            {
                foreach (string path in new[] { FortressPath, ExteriorPath })
                    File.Copy(Path.Combine(backup, Path.GetFileName(path)), path, true);
                AssetDatabase.Refresh();
            }
            EditorSceneManager.OpenScene(LabPath);
            throw;
        }
        finally
        {
            if (previous.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(previous);
        }
    }

    private static void FixFortress(Scene scene)
    {
        var transforms = Components<Transform>(scene);
        var key = Components<VenusFortressChest>(scene).Single(t => t.gameObject.activeInHierarchy);
        if (key.directLaboratoryKey) return;
        int labels = 0;
        foreach (var label in transforms.Where(t => t.name == "Numero da vela" && t.gameObject.activeSelf))
        {
            label.gameObject.SetActive(false);
            labels++;
        }
        if (labels != 6) throw new InvalidOperationException("Esperados seis números nas velas, encontrados " + labels);

        if (!key.keyVisual || !key.laboratoryKeyVisual || !key.lidHinge)
            throw new InvalidOperationException("Referências da chave da Fortaleza incompletas.");
        key.directLaboratoryKey = true;
        key.keyVisual.name = "Chave do Laboratório • percurso da Fortaleza";
        var whiteKeyMaterial = key.laboratoryKeyVisual.GetComponentInChildren<Renderer>(true).sharedMaterial;
        foreach (var renderer in key.keyVisual.GetComponentsInChildren<Renderer>(true))
            renderer.sharedMaterial = whiteKeyMaterial;
        key.laboratoryKeyVisual.SetActive(false);
        key.lidHinge.gameObject.SetActive(false);
        if (key.lockVisual) key.lockVisual.SetActive(false);
        transforms.Single(t => t.name == "SquareChest_Bottom - Gridness").gameObject.SetActive(false);
        key.name = "Fortaleza • chave do Laboratório";
        EditorUtility.SetDirty(key);

        var floors = Components<MeshRenderer>(scene)
            .Where(r => r.enabled && r.gameObject.activeInHierarchy && FloorPriority(r.name) > 0)
            .OrderByDescending(r => FloorPriority(r.name)).ToArray();
        var placed = new System.Collections.Generic.List<MeshRenderer>();
        int adjusted = 0;
        foreach (var floor in floors)
        {
            Bounds current = floor.bounds;
            var overlaps = placed.Where(other => IntersectsSurface(current, other.bounds)).ToArray();
            if (overlaps.Length > 0)
            {
                var covering = overlaps.FirstOrDefault(other => Covers(other.bounds, current));
                if (covering)
                {
                    floor.enabled = false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(floor);
                }
                else
                {
                    float delta = overlaps.Min(other => other.bounds.max.y) - current.max.y - .045f;
                    var children = floor.transform.Cast<Transform>().ToArray();
                    var positions = children.Select(child => child.position).ToArray();
                    floor.transform.position += Vector3.up * delta;
                    for (int i = 0; i < children.Length; i++)
                        children[i].position = positions[i];
                    PrefabUtility.RecordPrefabInstancePropertyModifications(floor.transform);
                    foreach (var child in children) PrefabUtility.RecordPrefabInstancePropertyModifications(child);
                    placed.Add(floor);
                }
                adjusted++;
            }
            else
            {
                placed.Add(floor);
            }
        }
        if (adjusted == 0) throw new InvalidOperationException("Nenhuma superfície de piso sobreposta encontrada.");
        if (placed.SelectMany((floor, i) => placed.Skip(i + 1).Select(other => (floor, other)))
            .Any(pair => IntersectsSurface(pair.floor.bounds, pair.other.bounds)))
            throw new InvalidOperationException("Restou piso coplanar sobreposto.");
        Debug.Log($"Fortaleza: {adjusted} superfícies ajustadas, {labels} números removidos e chave direta ativa.");
    }

    private static int FloorPriority(string name)
    {
        if (name == "Laje da galeria") return 3;
        if (name == "Piso da ala leste") return 2;
        return name.StartsWith("Floor_Flat", StringComparison.Ordinal) ? 1 : 0;
    }

    private static bool IntersectsSurface(Bounds a, Bounds b) =>
        Mathf.Abs(a.max.y - b.max.y) < .028f
        && Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x) > .035f
        && Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z) > .035f;

    private static bool Covers(Bounds outer, Bounds inner) =>
        outer.min.x <= inner.min.x + .015f && outer.max.x >= inner.max.x - .015f
        && outer.min.z <= inner.min.z + .015f && outer.max.z >= inner.max.z - .015f;

    private static void FixExterior(Scene scene, Mesh mesh, Material[] materials, Vector3 dimensions)
    {
        var transforms = Components<Transform>(scene);
        if (transforms.Any(t => t.name == "Vênus • placas de rota")) return;
        var root = new GameObject("Vênus • placas de rota").transform;
        foreach (var name in new[] { "Mina", "Usina", "Laboratorio", "Fortaleza" })
        {
            var bridge = transforms.Single(t => t.name == "Ponte - " + name && t.gameObject.activeInHierarchy);
            var plank = bridge.Find("Passagem 8m");
            if (!plank) throw new InvalidOperationException("Tablado da ponte não encontrado: " + name);
            float edge = Mathf.Abs(plank.localScale.z) * .5f;
            Vector3 approach = bridge.TransformPoint(new Vector3(2.7f, .1f, -edge - .64f));
            Sign(root, name == "Laboratorio" ? "LABORATÓRIO" : name.ToUpperInvariant(), approach, bridge.forward, BridgeMaterial(bridge));
        }

        var stairs = transforms.Single(t => t.name == "Escadaria - Inicio para Torre" && t.gameObject.activeInHierarchy);
        var firstStep = stairs.Find("Degrau 1");
        var stepRenderer = firstStep.GetComponent<Renderer>();
        var towerApproach = stepRenderer.bounds.center;
        towerApproach.x += 3.4f;
        towerApproach.z = stepRenderer.bounds.min.z - .75f;
        towerApproach.y = 2f;
        Sign(root, "TORRE CENTRAL", towerApproach, Vector3.forward, stepRenderer.sharedMaterial);

        Physics.SyncTransforms();
        var marker = transforms.Single(t => t.name == "Campanha26_Carta");
        var hits = Physics.RaycastAll(marker.position + Vector3.up * .35f, Vector3.down, 1.8f, ~0, QueryTriggerInteraction.Ignore);
        var floor = hits.Where(h => h.collider.gameObject.scene == scene && h.normal.y > .8f).OrderBy(h => h.distance).FirstOrDefault();
        if (!floor.collider) throw new InvalidOperationException("Piso da carta não encontrado.");
        var letter = new GameObject("Carta dos refugiados de Urano", typeof(MeshFilter), typeof(MeshRenderer));
        letter.transform.SetParent(marker, true);
        letter.transform.SetPositionAndRotation(floor.point + Vector3.up * (Mathf.Abs(dimensions.y) * .5f + .014f), Quaternion.Euler(0, -16, 0));
        letter.transform.localScale = dimensions;
        letter.GetComponent<MeshFilter>().sharedMesh = mesh;
        letter.GetComponent<MeshRenderer>().sharedMaterials = materials;
        if (root.childCount != 5 || !mesh || materials.Length == 0)
            throw new InvalidOperationException("Placas ou visual da carta incompletos.");
        Debug.Log("Vênus: cinco placas de rota e carta posicionada no piso com a malha e material do Laboratório.");
    }

    private static Material BridgeMaterial(Transform bridge)
    {
        var rail = bridge.Find("Borda de seguranca");
        return (rail ? rail : bridge.Find("Passagem 8m")).GetComponent<Renderer>().sharedMaterial;
    }

    private static void Sign(Transform parent, string label, Vector3 position, Vector3 route, Material material)
    {
        var sign = new GameObject("Placa da rota • " + label).transform;
        sign.SetParent(parent, false);
        sign.SetPositionAndRotation(position, Quaternion.LookRotation(Vector3.ProjectOnPlane(route, Vector3.up)));
        Cube(sign, "Poste", new Vector3(0f, .72f, 0f), new Vector3(.13f, 1.44f, .15f), material);
        Cube(sign, "Placa", new Vector3(0f, 1.4f, 0f), new Vector3(2.72f, .56f, .16f), material);
        var text = new GameObject("Nome da estrutura", typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        text.transform.SetParent(sign, false);
        text.transform.localPosition = new Vector3(0f, 1.4f, -.095f);
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = 3.6f;
        text.enableAutoSizing = true;
        text.fontSizeMin = 2.4f;
        text.fontSizeMax = 3.6f;
        text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta = new Vector2(2.6f, .53f);
        text.color = new Color(1f, .91f, .65f);
        text.text = label;
    }

    private static void Cube(Transform parent, string name, Vector3 pos, Vector3 scale, Material material)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = pos;
        cube.transform.localScale = scale;
        cube.GetComponent<MeshRenderer>().sharedMaterial = material;
        Object.DestroyImmediate(cube.GetComponent<Collider>());
    }

    private static T[] Components<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

    private static void Save(Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Erro ao salvar " + scene.path);
    }
}



