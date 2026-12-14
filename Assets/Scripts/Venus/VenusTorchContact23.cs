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

public static class VenusTorchContact23
{
    public static Vector3 GripLocal(GameObject torch) { var wood = torch.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name.Contains("WoodenTorch")); if (!wood) return Vector3.up * .14f; var mesh = wood.GetComponent<MeshFilter>(); if (!mesh || !mesh.sharedMesh) return Vector3.up * .14f; var b = mesh.sharedMesh.bounds; var point = new Vector3(b.center.x, Mathf.Lerp(b.min.y, b.max.y, .27f), b.center.z); return torch.transform.InverseTransformPoint(wood.transform.TransformPoint(point)); }
    public static Vector3 Palm(Transform hand, Animator rig) { var a = rig.GetBoneTransform(HumanBodyBones.RightIndexProximal); var b = rig.GetBoneTransform(HumanBodyBones.RightLittleProximal); return a && b ? Vector3.Lerp(hand.position, (a.position + b.position) * .5f, .72f) : hand.position; }
    public static void Align(GameObject torch, Transform hand, Animator rig) { torch.transform.position += Palm(hand, rig) - torch.transform.TransformPoint(GripLocal(torch)); }
    public static Vector3 Reach(Transform target, GameObject torch, Transform hand, Animator rig, Transform body) { float height = .4f; if (torch) { var flame = torch.transform.Find("Fogo - chamas"); if (flame) height = flame.localPosition.y - GripLocal(torch).y; } return target.position - Vector3.up * height - (Palm(hand, rig) - hand.position); }
}
