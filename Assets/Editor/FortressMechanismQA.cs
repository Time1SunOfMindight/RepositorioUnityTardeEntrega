using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class FortressMechanismQA
{
    const string Workspace = "C:/Users/49958944898/Documents/Codex/2026-11-16/referenced-chatgpt-conversation-this-is-an/";
    static FortressMechanismQA() => EditorApplication.update += Tick;

    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Workspace + "work/fort-mechanism-qa.request")) return;
        File.Delete(Workspace + "work/fort-mechanism-qa.request");
        EditorSceneManager.OpenScene("Assets/Scenes/VenusInteriores/Venus_Fortaleza.unity");
        try
        {
            var secrets = UnityEngine.Object.FindObjectsByType<VenusSecretPassage>(FindObjectsInactive.Include);
            var traps = UnityEngine.Object.FindObjectsByType<VenusMechanicalTrap>(FindObjectsInactive.Include);
            if (secrets.Length < 3) throw new Exception("Expected three sealed walls.");
            if (traps.Count(t => t.kind == VenusMechanicalTrap.Kind.Arrows) < 3) throw new Exception("Expected strategic arrow lanes.");
            if (traps.Any(t => t.kind == VenusMechanicalTrap.Kind.Arrows && (t.arrowWarning > .6f || t.arrowTravel > .14f || t.arrowCooldown > 1.8f))) throw new Exception("Arrow timings are not hard mode.");
            if (traps.Any(t => t.kind == VenusMechanicalTrap.Kind.Spikes && t.period > 1.9f)) throw new Exception("Spike timing is not hard mode.");
            foreach (var secret in secrets)
            {
                if (!secret.panel || !secret.panel.gameObject.activeSelf) throw new Exception("A sealed wall is already absent.");
                var solid = secret.panel.GetComponent<Collider>();
                if (!solid || !solid.enabled || solid.isTrigger) throw new Exception("A sealed wall is passable before solving it.");
                if (secret.heatSeals == null || secret.heatSeals.Length != 3 || secret.burning == null || secret.burning.Length != 3) throw new Exception("Wall mechanism incomplete.");
                if (secret.order.Distinct().Count() != 3) throw new Exception("Fuse order is ambiguous.");
            }
            var gates = EditorSceneManager.OpenScene("Assets/Scenes/FaseVenus.unity").GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<VenusStructureDoor>(true)).Where(d => d.destinationScene == "Venus_Mina" || d.destinationScene == "Venus_Laboratorio").ToArray();
            if (gates.Length != 2 || gates.Any(g => !g.liftGate || g.gateTravel < 3)) throw new Exception("Mine or laboratory gate missing.");
            File.WriteAllText(Workspace + "outputs/fort-mechanism-qa.txt", "PASS: 3 sealed walls are physically blocking before their ordered torch animation; all have three visible fuse stages; arrows/spikes use hard timings; mine and laboratory both retain gated entrances.");
        }
        catch (Exception e) { File.WriteAllText(Workspace + "outputs/fort-mechanism-qa.txt", "FAIL: " + e); }
        finally { EditorSceneManager.OpenScene("Assets/Scenes/VenusInteriores/Venus_Fortaleza.unity"); }
    }
}
