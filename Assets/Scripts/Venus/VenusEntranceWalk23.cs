using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Unity.VisualScripting.Antlr3.Runtime;
using static UnityEngine.Audio.GeneratorInstance;
using static TMPro.SpriteAssetUtilities.TexturePacker_JsonArray;

using UnityEngine.Analytics;
using static Unity.Burst.Intrinsics.X86;
using Unity.VisualScripting;


using TMPro;


#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

public static class VenusEntranceWalk23
{
    public static IEnumerator Walk(Transform player, Animator animator, Transform gate, Transform target)
    {
        bool rootMotion = animator && animator.applyRootMotion; if (animator) animator.applyRootMotion = false;
        try
        {
            Vector3 end = target.position; end.y = player.position.y; var points = new List<Vector3>();
            if (gate) { Vector3 normal = Vector3.ProjectOnPlane(gate.forward, Vector3.up).normalized; Vector3 center = gate.position; center.y = player.position.y; float side = Mathf.Sign(Vector3.Dot(player.position - center, normal)); if (side == 0) side = 1; points.Add(center + normal * side * 1.4f); points.Add(center - normal * side * 2.6f); } else points.Add(end);
            foreach (var goal in points)
            {
                Vector3 delta = goal - player.position; delta.y = 0; if (delta.sqrMagnitude < .0025f) continue; Quaternion facing = Quaternion.LookRotation(delta); Quaternion startRotation = player.rotation; for (float t = 0; t < .3f; t += Time.unscaledDeltaTime) { player.rotation = Quaternion.Slerp(startRotation, facing, Mathf.SmoothStep(0, 1, t / .3f)); yield return null; }
                player.rotation = facing; Vector3 start = player.position; float duration = Vector3.Distance(start, goal) / 1.7f;
                if (animator) { animator.SetBool("Grounded", true); animator.SetBool("Jump", false); animator.SetBool("FreeFall", false); animator.SetFloat("MotionSpeed", 1); animator.SetFloat("Speed", 1.7f); }
                for (float t = 0; t < duration; t += Time.unscaledDeltaTime) { player.position = Vector3.Lerp(start, goal, Mathf.Clamp01(t / duration)); player.rotation = facing; yield return null; }
                player.position = goal;
            }
            if (animator) animator.SetFloat("Speed", 0);
        }
        finally { if (animator) animator.applyRootMotion = rootMotion; }

    }
}
