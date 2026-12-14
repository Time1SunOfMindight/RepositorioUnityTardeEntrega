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

[DefaultExecutionOrder(12000)]
public sealed class VenusLetterPickup28 : MonoBehaviour
{
    Animator rig; Transform actor, page, hips, spine, head; Limb ll, rl, la, ra; Vector3 floor, scale; Quaternion rotation; float age, blend, end; bool standing;
    public bool HasPickedUp => age > 1.1f; struct Limb { public Transform a, b, c; public Vector3 planted; }
    public void Begin(Animator animator, Transform player, Transform letter) { rig = animator; actor = player; page = letter; floor = page.position; rotation = page.rotation; scale = page.localScale; hips = rig.GetBoneTransform(HumanBodyBones.Hips); spine = rig.GetBoneTransform(HumanBodyBones.Spine); head = rig.GetBoneTransform(HumanBodyBones.Head); ll = Bind(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot); rl = Bind(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot); la = Bind(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand); ra = Bind(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand); foreach (var c in page.GetComponentsInChildren<Collider>()) c.enabled = false; }
    Limb Bind(HumanBodyBones a, HumanBodyBones b, HumanBodyBones c) { var tip = rig.GetBoneTransform(c); return new Limb { a = rig.GetBoneTransform(a), b = rig.GetBoneTransform(b), c = tip, planted = tip ? actor.InverseTransformPoint(tip.position) : Vector3.zero }; }
    public void Stand() { standing = true; end = 0; }
    void LateUpdate() { if (!actor || !hips || !page) { Destroy(this); return; } age += Time.unscaledDeltaTime; if (standing) end += Time.unscaledDeltaTime; blend = Mathf.MoveTowards(blend, standing ? 0 : 1, Time.unscaledDeltaTime / (standing ? .8f : .7f)); float w = Mathf.SmoothStep(0, 1, blend); if (standing && blend <= 0) { page.SetPositionAndRotation(floor,rotation);page.localScale=scale;page.gameObject.SetActive(true); Destroy(this); return; } float drop = Mathf.Clamp((hips.position.y - actor.position.y) * .54f, .37f, .58f); hips.position -= (Vector3.up * drop + actor.forward * .09f) * w; Solve(ll, actor.TransformPoint(ll.planted), actor.forward - actor.right * .15f, w); Solve(rl, actor.TransformPoint(rl.planted), actor.forward + actor.right * .15f, w); if (spine) spine.rotation = Quaternion.AngleAxis(32 * w, actor.right) * spine.rotation; if (head) head.rotation = Quaternion.AngleAxis(17 * w, actor.right) * head.rotation; float lift = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.02f, 1.85f, age)); float reach = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, .9f, age)) * w; Vector3 center = actor.position + Vector3.up * (1.2f - drop) + actor.forward * .45f; Vector3 right = Vector3.Lerp(floor + Vector3.up * .035f + actor.right * .16f, center + actor.right * .16f, lift); Vector3 left = center - actor.right * .16f; if (standing) { right = Vector3.Lerp(right, actor.TransformPoint(new Vector3(.24f, .75f, .04f)), Mathf.SmoothStep(0, 1, end / .7f)); left = Vector3.Lerp(left, actor.TransformPoint(new Vector3(-.28f, .8f, .05f)), end / .7f); } Solve(ra, right, -actor.forward + actor.right * .75f, reach); Solve(la, left, -actor.forward - actor.right * .75f, lift * w); if (age >= .9f && ra.c) { float grasp = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.9f, 1.12f, age)); Vector3 held = ra.c.position - actor.right * .16f + actor.forward * .035f; Vector3 normal = (-actor.forward * .8f + Vector3.up * .6f).normalized; page.SetPositionAndRotation(Vector3.Lerp(floor, held, grasp), Quaternion.Slerp(rotation, Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.up, normal).normalized, normal), grasp)); page.localScale = scale * Mathf.Lerp(1, .72f, grasp); if (standing) page.localScale *= Mathf.Lerp(1, .02f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, .75f, end))); } }
    static void Solve(Limb l, Vector3 target, Vector3 hint, float w) { if (w <= 0 || !l.a || !l.b || !l.c) return; var root = l.a.position; float a = Vector3.Distance(root, l.b.position), b = Vector3.Distance(l.b.position, l.c.position); var delta = target - root; if (delta.sqrMagnitude < .00001f) return; var dir = delta.normalized; float d = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + .002f, a + b - .002f); float x = (a * a - b * b + d * d) / (2 * d), y = Mathf.Sqrt(Mathf.Max(0, a * a - x * x)); var knee = root + dir * x + Vector3.ProjectOnPlane(hint, dir).normalized * y; var tip = l.c.rotation; l.a.rotation = Quaternion.Slerp(l.a.rotation, Quaternion.FromToRotation(l.b.position - root, knee - root) * l.a.rotation, w); l.b.rotation = Quaternion.Slerp(l.b.rotation, Quaternion.FromToRotation(l.c.position - l.b.position, target - l.b.position) * l.b.rotation, w); l.c.rotation = tip; }
}
