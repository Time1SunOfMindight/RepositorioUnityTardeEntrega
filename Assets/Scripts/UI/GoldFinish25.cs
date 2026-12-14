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

[DefaultExecutionOrder(10000)] public sealed class GoldFinish25 : MonoBehaviour { [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Boot() { var g = new GameObject("Acabamento dos botoes"); DontDestroyOnLoad(g); g.AddComponent<GoldFinish25>(); } void LateUpdate() { foreach (var f in UnityEngine.Object.FindObjectsByType<SettingsGoldFrame>(FindObjectsInactive.Include)) { if (f.name != "Ouro lapidado 25") continue; var b = f.GetComponentInParent<UnityEngine.UI.Button>(true); if (!b || WorldMenuStyle24.HasArtworkHitArea(b)) continue; f.enabled = true; foreach (var other in b.GetComponentsInChildren<SettingsGoldFrame>(true)) if (other != f) other.enabled = false; var bg = b.transform.Find("Superficie preta 25"); if (bg) bg.GetComponent<UnityEngine.UI.Image>().enabled = true; f.transform.SetAsLastSibling(); b.targetGraphic = f; } } }
