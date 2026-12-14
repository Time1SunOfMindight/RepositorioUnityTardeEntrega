using UnityEngine;

[DefaultExecutionOrder(10010)]
public sealed class VenusLetterPose : MonoBehaviour
{
    private Animator animator;
    private Transform player, letter, hips, spine, head;
    private Leg left, right;
    private float blend;
    private bool standing;

    private struct Leg
    {
        public Transform thigh, shin, foot;
        public Vector3 planted;
    }

    public void Begin(Animator rig, Transform actor, Transform page)
    {
        animator = rig;
        player = actor;
        letter = page;
        hips = rig.GetBoneTransform(HumanBodyBones.Hips);
        spine = rig.GetBoneTransform(HumanBodyBones.Spine);
        head = rig.GetBoneTransform(HumanBodyBones.Head);
        left = BindLeg(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
        right = BindLeg(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
    }

    public void Stand() => standing = true;

    private Leg BindLeg(HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones ankle)
    {
        var foot = animator.GetBoneTransform(ankle);
        return new Leg
        {
            thigh = animator.GetBoneTransform(upper),
            shin = animator.GetBoneTransform(lower),
            foot = foot,
            planted = foot ? player.InverseTransformPoint(foot.position) : Vector3.zero
        };
    }

    private void LateUpdate()
    {
        if (!player || !hips || !letter) { Destroy(this); return; }
        blend = Mathf.MoveTowards(blend, standing ? 0f : 1f, Time.unscaledDeltaTime / (standing ? .33f : .6f));
        if (standing && blend <= 0f) { Destroy(this); return; }

        float weight = Mathf.SmoothStep(0f, 1f, blend);
        float drop = Mathf.Clamp(Vector3.Dot(hips.position - player.position, Vector3.up) * .36f, .2f, .46f);
        hips.position -= (Vector3.up * drop + player.forward * drop * .28f) * weight;
        BendLeg(left, -1);
        BendLeg(right, 1);
        if (spine) spine.rotation = Quaternion.AngleAxis(25f * weight, player.right) * spine.rotation;
        if (head) head.rotation = Quaternion.AngleAxis(22f * weight, player.right) * head.rotation;
    }

    private void BendLeg(Leg leg, int side)
    {
        if (!leg.thigh || !leg.shin || !leg.foot) return;
        Vector3 heel = player.TransformPoint(leg.planted);
        Vector3 root = leg.thigh.position;
        Vector3 direction = (heel - root).normalized;
        if (direction.sqrMagnitude < .001f) return;
        float upper = Vector3.Distance(leg.thigh.position, leg.shin.position);
        float lower = Vector3.Distance(leg.shin.position, leg.foot.position);
        float distance = Mathf.Clamp(Vector3.Distance(root, heel), Mathf.Abs(upper - lower) + .002f, upper + lower - .002f);
        float axial = (upper * upper - lower * lower + distance * distance) / (2f * distance);
        float lateral = Mathf.Sqrt(Mathf.Max(0f, upper * upper - axial * axial));
        Vector3 bend = Vector3.ProjectOnPlane(player.forward + player.right * side * .17f, direction).normalized;
        Vector3 knee = root + direction * axial + bend * lateral;
        Quaternion footRotation = leg.foot.rotation;
        leg.thigh.rotation = Quaternion.FromToRotation(leg.shin.position - root, knee - root) * leg.thigh.rotation;
        leg.shin.rotation = Quaternion.FromToRotation(leg.foot.position - leg.shin.position, heel - leg.shin.position) * leg.shin.rotation;
        leg.foot.rotation = footRotation;
    }
}
