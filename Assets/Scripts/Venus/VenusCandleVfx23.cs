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

public static class VenusCandleVfx23 { public static void Tick(VenusSecretPassage puzzle) { if (puzzle.burning == null) return; for (int i = 0; i < puzzle.burning.Length; i++) { var g = puzzle.burning[i]; if (!g || !g.activeSelf) continue; var light = g.GetComponentInChildren<Light>(); if (light) light.intensity = 1.2f + Mathf.PerlinNoise(Time.time * 7, i * 7) * .5f; } } }
