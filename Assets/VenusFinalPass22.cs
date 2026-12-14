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
public sealed class VenusFinalPass22 : MonoBehaviour
{
    public static bool Busy { get; private set; }
    VenusLabRiddle puzzle;
    StarterAssets.ThirdPersonController mover;
    Animator rig;
    Transform upper, lower, hand;
    Vector3 handTarget;
    float handWeight;
    Action restore;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() { Busy = false; }
    public static void BeginKey(VenusLabRiddle p, StarterAssets.ThirdPersonController player)
    {
        if (!p || !player || Busy) return;
        var runner = new GameObject("Cutscene - chave branca").AddComponent<VenusFinalPass22>();
        runner.puzzle = p; runner.mover = player;
        runner.StartCoroutine(runner.InsertKey());
    }
    IEnumerator InsertKey()
    {
        Busy = true;
        var input = mover.GetComponent<PlayerInput>();
        var cc = mover.GetComponent<CharacterController>();
        var camera = Camera.main;
        var follow = camera ? camera.GetComponent<SimpleFollowCamera>() : null;
        bool me = mover.enabled, ie = input && input.enabled, ce = cc && cc.enabled, fe = follow && follow.enabled;
        bool torch = VenusJourneyState.TorchEquipped;
        Vector3 cp = camera ? camera.transform.position : Vector3.zero;
        Quaternion cr = camera ? camera.transform.rotation : Quaternion.identity;
        rig = mover.GetComponentInChildren<Animator>();
        if (rig && rig.isHuman)
        {
            upper = rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
            lower = rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
            hand = rig.GetBoneTransform(HumanBodyBones.RightHand);
        }
        restore = () => {
            if (mover) { mover.ResetInteractionLocomotion(); mover.enabled = me; }
            if (cc) cc.enabled = ce;
            if (input) input.enabled = ie;
            if (camera) camera.transform.SetPositionAndRotation(cp, cr);
            if (follow) follow.enabled = fe;
            VenusJourneyState.EquipTorch(torch);
            Busy = false;
        };
        try
        {
            mover.ResetInteractionLocomotion(); mover.enabled = false;
            if (input) input.enabled = false;
            if (cc) cc.enabled = false;
            if (follow) follow.enabled = false;
            VenusJourneyState.EquipTorch(false);
            Vector3 approach = puzzle.keySocket.position - puzzle.keySocket.forward * .58f - puzzle.keySocket.right * .22f;
            approach.y = mover.transform.position.y;
            mover.transform.position = approach;
            Vector3 face = puzzle.keySocket.position - mover.transform.position;
            face.y = 0;
            if (face.sqrMagnitude > .001f) mover.transform.rotation = Quaternion.LookRotation(face);
            if (rig) { rig.SetFloat("Speed", 0); rig.SetFloat("MotionSpeed", 1); rig.SetBool("Grounded", true); rig.SetBool("Jump", false); rig.SetBool("FreeFall", false); }
            Vector3 socket = puzzle.keySocket.position;
            Vector3 forward = mover.transform.forward;
            Vector3 right = mover.transform.right;
            if (camera)
            {
                Vector3 eye = mover.transform.position - forward * 1.35f + right * .85f + Vector3.up * 1.75f;
                if (!Physics.Linecast(socket - forward * .25f, eye, out var hit, ~0, QueryTriggerInteraction.Ignore)) camera.transform.position = eye;
                else camera.transform.position = hit.point + hit.normal * .15f;
                camera.transform.LookAt(socket - forward * .25f);
            }
            Quaternion keyRest = puzzle.insertedKeyVisual ? puzzle.insertedKeyVisual.transform.rotation : Quaternion.identity;
            Vector3 begin = hand ? hand.position + forward * .10f : socket - puzzle.keySocket.forward * .6f;
            for (float t = 0; t < 2.4f; t += Time.deltaTime)
            {
                if (!puzzle || !mover) yield break;
                float reach = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .75f));
                float insert = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - .8f) / .75f));
                Vector3 key = Vector3.Lerp(begin, socket - puzzle.keySocket.forward * .30f, reach);
                key = Vector3.Lerp(key, socket, insert);
                float turn = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 1.6f) / .35f));
                if (puzzle.insertedKeyVisual)
                    puzzle.insertedKeyVisual.transform.SetPositionAndRotation(key, Quaternion.AngleAxis(turn * 65, puzzle.keySocket.forward) * keyRest);
                handTarget = key - forward * .32f;
                handWeight = t < 1.95f ? reach : Mathf.SmoothStep(1, 0, (t - 1.95f) / .45f);
                yield return null;
            }
            if (puzzle && puzzle.insertedKeyVisual) puzzle.insertedKeyVisual.transform.position = puzzle.keySocket.position;
        }
        finally { Release(); if (this) Destroy(gameObject); }
    }
    void LateUpdate()
    {
        if (!upper || !lower || !hand || handWeight <= 0 || !mover) return;
        Solve(upper, lower, hand, Vector3.Lerp(hand.position, handTarget, handWeight), mover.transform);
        OrientHand(rig, mover.transform, handWeight);
    }
    public static void Solve(Transform upper, Transform lower, Transform hand, Vector3 target, Transform body)
    {
        Vector3 shoulder = upper.position;
        float a = Vector3.Distance(shoulder, lower.position), b = Vector3.Distance(lower.position, hand.position);
        Vector3 delta = target - shoulder;
        if (delta.sqrMagnitude < .00001f || a < .001f || b < .001f) return;
        float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + .002f, a + b - .002f);
        Vector3 dir = delta.normalized;
        Vector3 pole = Vector3.ProjectOnPlane(body.right + Vector3.down * .65f - body.forward * .1f, dir).normalized;
        float along = (a * a - b * b + distance * distance) / (2 * distance);
        Vector3 elbow = shoulder + dir * along + pole * Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
        upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation;
        lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, shoulder + dir * distance - lower.position) * lower.rotation;
    }
    public static void OrientHand(Animator rig, Transform body, float weight = 1)
    {
        if (!rig || !rig.isHuman) return;
        var h = rig.GetBoneTransform(HumanBodyBones.RightHand);
        var index = rig.GetBoneTransform(HumanBodyBones.RightIndexProximal);
        var little = rig.GetBoneTransform(HumanBodyBones.RightLittleProximal);
        if (!h || !index || !little) return;
        Vector3 fingers = h.InverseTransformDirection((index.position + little.position) * .5f - h.position);
        Vector3 across = h.InverseTransformDirection(index.position - little.position);
        if (Vector3.Cross(fingers, across).sqrMagnitude < .000001f) return;
        Quaternion wanted = Quaternion.LookRotation(body.forward, body.right) * Quaternion.Inverse(Quaternion.LookRotation(fingers, across));
        h.rotation = Quaternion.Slerp(h.rotation, wanted, weight);
    }
    void Release() { var action = restore; restore = null; action?.Invoke(); }
    void OnDisable() { Release(); }
    void OnGUI()
    {
        if (!Busy || !puzzle) return;
        var old = GUI.color; GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height * .075f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0, Screen.height * .925f, Screen.width, Screen.height * .075f), Texture2D.whiteTexture);
        GUI.color = old;
    }
}
