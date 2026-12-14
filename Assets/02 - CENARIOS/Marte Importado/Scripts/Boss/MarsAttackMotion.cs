using UnityEngine;

// Samples the authored attacks and retargets them to the guardian's visible rig.
public sealed class MarsAttackMotion : MonoBehaviour
{
    [System.Serializable] class Frame { public Vector3[] points; }
    [System.Serializable] class Take { public Frame[] frames; public float stride; }
    Take charge, slam, walking;
    ArenaBossEmergence boss;
    Transform leftElbow, rightElbow, leftKnee, rightKnee, grip;
    MarsModelRig modelRig;
    Vector3 restPosition;
    Quaternion restRotation;
    readonly Vector3[] joints = new Vector3[14];
    int sampledFrame = -1;

    public void Initialize(ArenaBossEmergence guardian)
    {
        boss = guardian;
        restPosition = boss.visual.localPosition;
        restRotation = boss.visual.localRotation;
        charge = Load("Charge");
        slam = Load("Slam");
        walking = Load("Walking");

        if (boss.rightArm.IsChildOf(boss.visual))
        {
            rightElbow = AddJoint(boss.rightArm, "Cotovelo", "Antebraco", "Punho", -2f);
            leftElbow = AddJoint(boss.leftArm, "Cotovelo", "Antebraco", "Punho", -2f);
            rightKnee = AddJoint(boss.rightLeg, "Joelho", "Canela", "Pe", -1.7f);
            leftKnee = AddJoint(boss.leftLeg, "Joelho", "Canela", "Pe", -1.7f);
        }
        else
        {
            modelRig = new MarsModelRig(boss);
            rightElbow = modelRig.RightElbow;
            leftElbow = modelRig.LeftElbow;
            rightKnee = modelRig.RightKnee;
            leftKnee = modelRig.LeftKnee;
        }

        var fist = modelRig != null ? modelRig.RightHand : rightElbow.Find("Punho");
        var model = Resources.Load<GameObject>("MarsCombat/MarsAxe");
        if (fist && model)
        {
            grip = new GameObject("Empunhadura").transform;
            grip.SetParent(fist, false);
            if (modelRig != null) grip.localPosition = new Vector3(0f, -.15f, .045f);
            var axe = Instantiate(model, grip, false);
            axe.transform.localRotation = Quaternion.Euler(65f, 0f, 0f);
            if (modelRig != null) axe.transform.localScale *= .72f;
        }
    }

    public bool HasModelRig => modelRig != null;

    public bool EntranceWalk(float distance, float pace)
    {
        if (modelRig == null || walking == null || walking.frames.Length < 2 || walking.stride <= 0f)
            return false;
        boss.visual.localRotation = restRotation;
        float phase = Mathf.Repeat(distance / (walking.stride * modelRig.WalkScale), 1f);
        float frame = phase * (walking.frames.Length - 1);
        int index = Mathf.Min(Mathf.FloorToInt(frame), walking.frames.Length - 2);
        var a = walking.frames[index].points;
        var b = walking.frames[index + 1].points;
        Vector3 rightFoot = Vector3.Lerp(a[2], b[2], frame - index);
        Vector3 leftFoot = Vector3.Lerp(a[5], b[5], frame - index);
        modelRig.EntranceWalk(phase, pace, rightFoot, leftFoot);
        if (grip)
            grip.rotation = boss.visual.rotation * Quaternion.Euler(-55f, 29f, 0f) * Quaternion.Euler(-65f, 0f, 0f);
        sampledFrame = Time.frameCount;
        return true;
    }

    public void Walk(float phase, float strength)
    {
        if (modelRig == null) return;
        RelaxGrip();
        modelRig.Walk(phase, strength, 1f - Mathf.Exp(-22f * Time.deltaTime));
        sampledFrame = Time.frameCount;
    }

    static Take Load(string name)
    {
        var data = Resources.Load<TextAsset>("MarsCombat/" + name);
        return data ? JsonUtility.FromJson<Take>(data.text) : null;
    }

    static Transform AddJoint(Transform limb, string name, string lower, string end, float height)
    {
        var pivot = new GameObject(name).transform;
        pivot.SetParent(limb, false);
        pivot.localPosition = Vector3.up * height;
        foreach (var part in new[] { lower, end })
        {
            var stone = limb.Find(part);
            if (stone) stone.SetParent(pivot, true);
        }
        return pivot;
    }

    struct AttackStance
    {
        public readonly Vector3 right, left, body;
        public readonly float rightElbow, leftElbow, stride;
        public AttackStance(Vector3 right, Vector3 left, float rightElbow, float leftElbow, Vector3 body, float stride)
        {
            this.right = right; this.left = left; this.rightElbow = rightElbow; this.leftElbow = leftElbow;
            this.body = body; this.stride = stride;
        }
    }

    static readonly AttackStance Guard = new AttackStance(
        new Vector3(-10, 0, -16), new Vector3(4, 0, 14), -12, -8, Vector3.zero, 0);

    static readonly (AttackStance windup, AttackStance strike)[] ModelAttacks =
    {
        // Sweep, slam, charge, spin and cleave, in AttackKind order.
        (new AttackStance(new Vector3(19,0,-44),new Vector3(-19,0,23),-39,-15,new Vector3(3,-34,-3),-15),
         new AttackStance(new Vector3(-42,0,-9),new Vector3(13,0,28),-22,-12,new Vector3(9,37,2),15)),
        (new AttackStance(new Vector3(-112,0,-24),new Vector3(-37,0,20),-37,-20,new Vector3(-8,-12,-2),-9),
         new AttackStance(new Vector3(-39,0,-9),new Vector3(-17,0,23),-16,-13,new Vector3(17,9,2),17)),
        (new AttackStance(new Vector3(-24,0,-28),new Vector3(-12,0,22),-44,-18,new Vector3(9,-12,0),-13),
         new AttackStance(new Vector3(-66,0,-13),new Vector3(22,0,22),-21,-12,new Vector3(20,12,1),18)),
        (new AttackStance(new Vector3(-22,0,-49),new Vector3(-21,0,42),-24,-17,new Vector3(3,-48,-4),-17),
         new AttackStance(new Vector3(-35,0,-38),new Vector3(8,0,39),-14,-12,new Vector3(6,54,4),16)),
        (new AttackStance(new Vector3(-103,0,-32),new Vector3(-31,0,29),-32,-18,new Vector3(-7,-23,-2),-15),
         new AttackStance(new Vector3(-43,0,-12),new Vector3(-12,0,23),-16,-12,new Vector3(15,18,2),18))
    };

    public bool ModelAttack(ArenaBossEmergence.AttackKind kind, float progress, bool striking, bool recovering = false)
    {
        if (modelRig == null) return false;
        var poses = ModelAttacks[(int)kind];
        var from = recovering ? poses.strike : striking ? poses.windup : Guard;
        var to = recovering ? Guard : striking ? poses.strike : poses.windup;
        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress));
        float blend = 1f - Mathf.Exp(-22f * Time.deltaTime);
        void Drive(Transform joint, Vector3 start, Vector3 end) =>
            joint.localRotation = BlendArm(joint.localRotation, Quaternion.Euler(Vector3.Lerp(start, end, t)), blend);

        RelaxGrip();
        Drive(boss.rightArm, from.right, to.right);
        Drive(boss.leftArm, from.left, to.left);
        Drive(rightElbow, Vector3.right * from.rightElbow, Vector3.right * to.rightElbow);
        Drive(leftElbow, Vector3.right * from.leftElbow, Vector3.right * to.leftElbow);
        float stride = Mathf.Lerp(from.stride, to.stride, t);
        Drive(boss.rightLeg, Vector3.right * stride, Vector3.right * stride);
        Drive(boss.leftLeg, Vector3.left * stride, Vector3.left * stride);
        Drive(rightKnee, Vector3.right * 13f, Vector3.right * 13f);
        Drive(leftKnee, Vector3.right * 13f, Vector3.right * 13f);
        boss.visual.localRotation = Quaternion.Slerp(boss.visual.localRotation,
            restRotation * Quaternion.Euler(Vector3.Lerp(from.body, to.body, t)), blend);
        // Keep the strike grounded so the skirt and legs stay aligned.
        modelRig.GroundFeet(0f, blend);
        sampledFrame = Time.frameCount;
        return true;
    }

    public bool Sample(ArenaBossEmergence.AttackKind kind, float time, float blend)
    {
        var take = kind == ArenaBossEmergence.AttackKind.Charge ? charge : slam;
        if (take == null || take.frames.Length < 2) return false;
        float frame = Mathf.Clamp01(time) * (take.frames.Length - 1);
        int a = Mathf.FloorToInt(frame), b = Mathf.Min(a + 1, take.frames.Length - 1);
        for (int i = 0; i < joints.Length; i++)
            joints[i] = Vector3.Lerp(take.frames[a].points[i], take.frames[b].points[i], frame - a);
        var first = take.frames[0].points;
        Vector3 shoulders = joints[2] - joints[5];
        Vector3 initial = first[2] - first[5];
        float yaw = Vector3.SignedAngle(Vector3.ProjectOnPlane(initial, Vector3.up),
            Vector3.ProjectOnPlane(shoulders, Vector3.up), Vector3.up);
        float scale = 8f / Mathf.Max(1f, first[1].y - Mathf.Min(first[10].y, first[13].y));
        float lift = (joints[0].y - first[0].y) * scale;
        if (modelRig != null) lift = 0f;
        var previousBody = boss.visual.localRotation;
        boss.visual.localPosition = Vector3.Lerp(boss.visual.localPosition,
            restPosition + Vector3.up * lift, blend);
        if (modelRig != null)
        {
            Vector3 sourceRight = Vector3.ProjectOnPlane(initial, Vector3.up).normalized;
            Vector3 sourceForward = Vector3.Cross(sourceRight, Vector3.up);
            Vector3 Map(Vector3 vector) => new Vector3(-Vector3.Dot(vector, sourceRight),
                vector.y, Vector3.Dot(vector, sourceForward));

            // The clip's right goes toward the actor's left X axis, but its forward stays forward.
            // A yaw rotation alone reversed the direction of the attack.
            var mappedShoulders = Vector3.ProjectOnPlane(Map(shoulders), Vector3.up);
            yaw = Mathf.Clamp(Vector3.SignedAngle(Vector3.left, mappedShoulders, Vector3.up), -26f, 26f);
            float poseBlend = Mathf.Min(blend, 1f - Mathf.Exp(-24f * Time.deltaTime));
            RelaxGrip();
            boss.visual.localRotation = Quaternion.Slerp(previousBody,
                restRotation * Quaternion.AngleAxis(yaw, Vector3.up), poseBlend);
            Vector3 Direction(int start, int end) => transform.TransformDirection(Map(joints[end] - joints[start]));
            PoseArm(boss.rightArm, rightElbow, Direction(2, 3), Direction(3, 4), poseBlend);
            PoseArm(boss.leftArm, leftElbow, Direction(5, 6), Direction(6, 7), poseBlend);
            PoseChain(boss.rightLeg, rightKnee, Direction(8, 9), Direction(9, 10), poseBlend);
            PoseChain(boss.leftLeg, leftKnee, Direction(11, 12), Direction(12, 13), poseBlend);
            float feet = Mathf.Min(joints[10].y, joints[13].y) - Mathf.Min(first[10].y, first[13].y);
            float jump = kind == ArenaBossEmergence.AttackKind.Slam ? Mathf.Clamp(feet * .0055f, 0f, 2.4f) * blend : 0f;
            modelRig.GroundFeet(jump, blend);
        }
        else
        {
            boss.visual.localRotation = Quaternion.Slerp(previousBody,
                restRotation * Quaternion.AngleAxis(yaw, Vector3.up), blend);
            Aim(boss.rightArm, 2, 3, blend); Aim(rightElbow, 3, 4, blend);
            Aim(boss.leftArm, 5, 6, blend); Aim(leftElbow, 6, 7, blend);
            Aim(boss.rightLeg, 8, 9, blend); Aim(rightKnee, 9, 10, blend);
            Aim(boss.leftLeg, 11, 12, blend); Aim(leftKnee, 12, 13, blend);
        }
        sampledFrame = Time.frameCount;
        return true;
    }

    void Aim(Transform pivot, int start, int end, float blend)
    {
        Vector3 direction = transform.TransformDirection(joints[end] - joints[start]);
        Vector3 local = pivot.parent.InverseTransformDirection(direction);
        pivot.localRotation = Quaternion.Slerp(pivot.localRotation,
            Quaternion.FromToRotation(Vector3.down, local), blend);
    }

    void PoseArm(Transform shoulder, Transform elbow, Vector3 upper, Vector3 lower, float blend)
    {
        // Reconstruct swing without deriving shoulder twist from the changing elbow plane.
        Vector3 direction = boss.visual.InverseTransformDirection(upper).normalized;
        float pitch = Mathf.Atan2(-direction.z, -direction.y) * Mathf.Rad2Deg;
        float spread = Mathf.Asin(Mathf.Clamp(direction.x, -1f, 1f)) * Mathf.Rad2Deg;
        var aim = Quaternion.Euler(Mathf.Clamp(pitch, -153f, 54f), 0f, Mathf.Clamp(spread, -55f, 55f));
        float bend = -Mathf.Clamp(Vector3.Angle(upper, lower), 8f, 108f);
        shoulder.localRotation = BlendArm(shoulder.localRotation, aim, blend);
        elbow.localRotation = BlendArm(elbow.localRotation, Quaternion.Euler(bend, 0f, 0f), blend);
    }

    static Quaternion BlendArm(Quaternion current, Quaternion target, float blend) =>
        Quaternion.RotateTowards(current, Quaternion.Slerp(current, target, blend), 470f * Time.deltaTime);

    void PoseChain(Transform upper, Transform hinge, Vector3 upperDirection, Vector3 lowerDirection, float blend)
    {
        var actor = boss.visual;
        var direction = actor.InverseTransformDirection(upperDirection).normalized;
        direction = new Vector3(Mathf.Clamp(direction.x, -.16f, .16f),
            Mathf.Min(direction.y, -.55f), Mathf.Clamp(direction.z, -.64f, .64f)).normalized;
        Vector3 down = actor.TransformDirection(direction);
        Vector3 plane = Vector3.ProjectOnPlane(actor.right, down).normalized;
        var rotation = Quaternion.LookRotation(Vector3.Cross(plane, -down), -down);
        upper.rotation = Quaternion.Slerp(upper.rotation, rotation, blend);
        float angle = Mathf.Clamp(Vector3.Angle(upperDirection, lowerDirection), 0f, 78f);
        hinge.localRotation = Quaternion.Slerp(hinge.localRotation, Quaternion.Euler(angle, 0f, 0f), blend);
    }

    void LateUpdate()
    {
        if (sampledFrame == Time.frameCount || !rightElbow) return;
        float t = 1f - Mathf.Exp(-14f * Time.deltaTime);
        RelaxGrip();
        var armRest = modelRig != null ? Quaternion.Euler(-18f, 0f, 0f) : Quaternion.identity;
        rightElbow.localRotation = Quaternion.Slerp(rightElbow.localRotation, armRest, t);
        leftElbow.localRotation = Quaternion.Slerp(leftElbow.localRotation, armRest, t);
        rightKnee.localRotation = Quaternion.Slerp(rightKnee.localRotation, Quaternion.identity, t);
        leftKnee.localRotation = Quaternion.Slerp(leftKnee.localRotation, Quaternion.identity, t);
        modelRig?.GroundFeet(0f, t);
    }

    void RelaxGrip()
    {
        if (grip && modelRig != null)
            grip.localRotation = Quaternion.Slerp(grip.localRotation, Quaternion.identity,
                1f - Mathf.Exp(-16f * Time.deltaTime));
        if (modelRig != null)
            modelRig.RightHand.localRotation = Quaternion.Slerp(modelRig.RightHand.localRotation,
                Quaternion.identity, 1f - Mathf.Exp(-16f * Time.deltaTime));
    }

    void OnDestroy() => modelRig?.Dispose();
}
