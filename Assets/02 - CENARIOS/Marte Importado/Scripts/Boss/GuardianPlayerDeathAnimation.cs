using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>Retargeted Quaternius CC0 death clip, held until the respawn fade.</summary>
[DisallowMultipleComponent]
public sealed class GuardianPlayerDeathAnimation : MonoBehaviour
{
    [Min(.1f)] public float playbackSpeed = 1.08f;
    [Min(0f)] public float blendSeconds = .12f;
    public bool IsPlaying { get; private set; }
    public bool IsSettled => IsPlaying && elapsed >= clip.length / playbackSpeed;
    public float Progress => IsPlaying ? Mathf.Clamp01(elapsed * playbackSpeed / clip.length) : 0f;
    public bool UsesRetargetedClip => clip != null && clip.humanMotion;

    Animator animator;
    AnimationClip clip;
    PlayableGraph graph;
    AnimationClipPlayable playable;
    bool animatorEnabled, rootMotion;
    AnimatorCullingMode culling;
    Transform deathCamera, hips;
    Vector3 cameraStart, hipsStart;
    Quaternion cameraRotation;
    float elapsed;
    Vector3 rootPosition;
    Quaternion rootRotation;
    readonly List<Transform> bones = new List<Transform>();
    readonly List<Vector3> positions = new List<Vector3>();
    readonly List<Quaternion> rotations = new List<Quaternion>();

    public bool Begin()
    {
        if (IsPlaying) return false;
        animator = GetComponent<Animator>();
        clip = Resources.Load<AnimationClip>("GuardianPlayerDeath");
        if (animator == null || !animator.isHuman || animator.avatar == null || !animator.avatar.isValid || clip == null || !clip.humanMotion)
        {
            Debug.LogError("Player death requires a valid humanoid rig and GuardianPlayerDeath clip.", this);
            return false;
        }
        bones.Clear(); positions.Clear(); rotations.Clear();
        foreach (var bone in animator.GetComponentsInChildren<Transform>(true))
        {
            if (bone == transform) continue;
            bones.Add(bone); positions.Add(bone.localPosition); rotations.Add(bone.localRotation);
        }
        rootPosition = transform.position; rootRotation = transform.rotation;
        hips = animator.GetBoneTransform(HumanBodyBones.Hips); hipsStart = hips.position;
        deathCamera = Camera.main != null ? Camera.main.transform : null;
        if (deathCamera != null) { cameraStart = deathCamera.position; cameraRotation = deathCamera.rotation; }
        animatorEnabled = animator.enabled; rootMotion = animator.applyRootMotion; culling = animator.cullingMode;
        animator.enabled = true; animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        graph = PlayableGraph.Create("Sol • death");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        playable = AnimationClipPlayable.Create(graph, clip);
        playable.SetApplyFootIK(false); playable.SetApplyPlayableIK(false); playable.SetSpeed(0);
        var output = AnimationPlayableOutput.Create(graph, "Death", animator);
        output.SetSourcePlayable(playable);
        elapsed = 0; IsPlaying = true; graph.Play();
        return true;
    }

    void LateUpdate()
    {
        if (!IsPlaying) return;
        elapsed += Time.unscaledDeltaTime;
        playable.SetTime(Mathf.Min(elapsed * playbackSpeed, Mathf.Max(0, clip.length - .001f)));
        graph.Evaluate(0);
        float blend = blendSeconds <= 0 ? 1 : Mathf.SmoothStep(0, 1, elapsed / blendSeconds);
        if (blend < 1)
            for (int i = 0; i < bones.Count; i++)
                if (bones[i] != null)
                {
                    bones[i].localPosition = Vector3.Lerp(positions[i], bones[i].localPosition, blend);
                    bones[i].localRotation = Quaternion.Slerp(rotations[i], bones[i].localRotation, blend);
                }
        // Baked pose displacement stays on the humanoid; the controller never teleports.
        transform.SetPositionAndRotation(rootPosition, rootRotation);
        if (deathCamera != null && hips != null)
        {
            float framing = Mathf.SmoothStep(0, 1, elapsed / .65f);
            Vector3 drift = hips.position - hipsStart; drift.y = 0;
            Vector3 destination = cameraStart + drift - (cameraRotation * Vector3.forward) * 1.3f + Vector3.up * .35f;
            deathCamera.position = Vector3.Lerp(cameraStart, destination, framing);
            Quaternion look = Quaternion.LookRotation(hips.position + Vector3.up * .35f - deathCamera.position);
            deathCamera.rotation = Quaternion.Slerp(cameraRotation, look, framing);
        }
    }

    public void Restore()
    {
        if (!IsPlaying) return;
        IsPlaying = false;
        if (graph.IsValid()) graph.Destroy();
        if (deathCamera != null) deathCamera.SetPositionAndRotation(cameraStart, cameraRotation);
        for (int i = 0; i < bones.Count; i++)
            if (bones[i] != null) { bones[i].localPosition = positions[i]; bones[i].localRotation = rotations[i]; }
        if (animator != null)
        {
            animator.applyRootMotion = rootMotion; animator.cullingMode = culling; animator.enabled = animatorEnabled;
            if (animatorEnabled)
            {
                animator.SetFloat("Speed", 0); animator.SetFloat("MotionSpeed", 1);
                animator.SetBool("Jump", false); animator.SetBool("FreeFall", false);
                int idle = Animator.StringToHash("Base Layer.Idle Walk Run Blend");
                if (animator.HasState(0, idle)) animator.Play(idle, 0, 0);
                animator.Update(0);
            }
        }
    }
    void OnDisable() => Restore();
    void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }
}
