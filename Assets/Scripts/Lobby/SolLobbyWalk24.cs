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

public static class SolLobbyWalk24
{
    public static float Support(Vector3 point, Transform player, float fallback, float maximum) { float result = fallback; var origin = new Vector3(point.x, maximum + 3, point.z); foreach (var h in Physics.RaycastAll(origin, Vector3.down, 8, ~0, QueryTriggerInteraction.Ignore)) { if (h.collider.gameObject.scene != player.gameObject.scene || h.transform.IsChildOf(player) || h.normal.y < .72f || h.point.y > maximum + .65f) continue; if (h.point.y > result) result = h.point.y; } return result; }
}
