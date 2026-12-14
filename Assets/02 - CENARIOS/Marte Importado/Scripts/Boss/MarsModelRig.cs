using System.Collections.Generic;
using UnityEngine;

// Runtime skin for the imported Mars model, which has no arm or leg bones.
internal sealed class MarsModelRig
{
    private const int Body = 0, RightArm = 1, LeftArm = 4, RightLeg = 7, LeftLeg = 10;
    private readonly Transform[] bones = new Transform[13];
    private readonly List<Mesh> meshes = new List<Mesh>();
    private readonly Transform visual;
    private readonly Vector3 rest;

    public MarsModelRig(ArenaBossEmergence boss)
    {
        visual = boss.visual;
        rest = visual.localPosition;
        bones[Body] = visual;

        AddArm(RightArm, -1f);
        AddArm(LeftArm, 1f);
        AddLeg(RightLeg, -1f);
        AddLeg(LeftLeg, 1f);
        foreach (var filter in visual.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.name == "polySurface674" || filter.name == "pCylinder1" ||
                filter.name.EndsWith("polySurface672") || filter.name.EndsWith("polySurface673") ||
                filter.name.EndsWith("pDisc1"))
                Skin(filter);
        }

        boss.rightArm = bones[RightArm];
        boss.leftArm = bones[LeftArm];
        boss.rightLeg = bones[RightLeg];
        boss.leftLeg = bones[LeftLeg];
        for (int i = 1; i < bones.Length; i++)
            bones[i].localRotation = Quaternion.identity;
        GroundFeet(0f, 0f);
    }

    public Transform RightElbow => bones[RightArm + 1];
    public Transform LeftElbow => bones[LeftArm + 1];
    public Transform RightKnee => bones[RightLeg + 1];
    public Transform LeftKnee => bones[LeftLeg + 1];
    public Transform RightHand => bones[RightArm + 2];

    private void AddArm(int index, float side)
    {
        var shoulder = new Vector3(side * .49f, 3.28f, -.04f);
        var elbow = new Vector3(side * .91f, 2.77f, -.06f);
        var wrist = new Vector3(side * 1.25f, 2.17f, .01f);
        Create(index, Body, "Ombro", shoulder, elbow - shoulder);
        Create(index + 1, index, "Cotovelo", elbow, wrist - elbow);
        Create(index + 2, index + 1, "Mao", wrist, wrist - elbow);
    }

    private void AddLeg(int index, float side)
    {
        var hip = new Vector3(side * .32f, 2.12f, -.14f);
        var knee = new Vector3(side * .49f, 1.12f, -.10f);
        var ankle = new Vector3(side * .59f, .27f, -.17f);
        Create(index, Body, "Quadril", hip, knee - hip);
        Create(index + 1, index, "Joelho", knee, ankle - knee);
        Create(index + 2, index + 1, "Pe", ankle, Vector3.down);
    }

    private void Create(int index, int parent, string name, Vector3 origin, Vector3 direction)
    {
        var joint = new GameObject(name).transform;
        joint.SetParent(bones[parent], false);
        joint.SetPositionAndRotation(visual.TransformPoint(origin),
            visual.rotation * Quaternion.FromToRotation(Vector3.down, direction.normalized));
        bones[index] = joint;
    }

    private void Skin(MeshFilter source)
    {
        var original = source.sharedMesh;
        var renderer = source.GetComponent<MeshRenderer>();
        if (!original || !original.isReadable || !renderer) return;

        var mesh = Object.Instantiate(original);
        var matrix = source.transform.localToWorldMatrix;
        var toActor = visual.worldToLocalMatrix * matrix;
        var vertices = mesh.vertices;
        var weights = new BoneWeight[vertices.Length];
        var bindPoses = new Matrix4x4[bones.Length];
        bool skirt = source.name == "pCylinder1";
        var fromActor = toActor.inverse;
        bool body = source.name == "polySurface674";
        for (int i = 0; i < vertices.Length; i++)
        {
            var point = toActor.MultiplyPoint3x4(vertices[i]);
            weights[i] = Weight(point, skirt);
            if (skirt)
            {
                float hem = Fade(2.24f, 1.32f, point.y);
                point.x *= 1f + .12f * hem;
                point.z = -.10f + (point.z + .10f) * (1f + .28f * hem);
            }
            else if (body && Mathf.Abs(point.x) < .70f)
            {
                // Taper the concealed thigh geometry without altering the visible knees.
                float coverage = Fade(1.23f, 1.55f, point.y) * Fade(2.22f, 2.02f, point.y);
                float lane = Mathf.Sign(point.x) * .35f;
                point.x = Mathf.Lerp(point.x, lane, coverage * .55f);
                point.z = Mathf.Lerp(point.z, -.14f, coverage * .60f);
            }
            vertices[i] = fromActor.MultiplyPoint3x4(point);
        }
        mesh.vertices = vertices;
        mesh.RecalculateBounds();
        for (int i = 0; i < bones.Length; i++)
            bindPoses[i] = bones[i].worldToLocalMatrix * matrix;
        mesh.bindposes = bindPoses;
        mesh.boneWeights = weights;

        var deformingMesh = new GameObject(source.name + " - deformacao");
        deformingMesh.layer = source.gameObject.layer;
        deformingMesh.transform.SetParent(source.transform, false);
        var skin = deformingMesh.AddComponent<SkinnedMeshRenderer>();
        skin.sharedMesh = mesh;
        skin.bones = bones;
        skin.rootBone = visual;
        skin.quality = SkinQuality.Bone4;
        skin.sharedMaterials = renderer.sharedMaterials;
        skin.shadowCastingMode = renderer.shadowCastingMode;
        skin.receiveShadows = renderer.receiveShadows;
        skin.updateWhenOffscreen = true;
        renderer.enabled = false;
        meshes.Add(mesh);
    }

    private static BoneWeight Weight(Vector3 point, bool skirt)
    {
        if (skirt)
        {
            float follow = .72f * Fade(2.24f, 1.33f, point.y);
            float side = Fade(-.26f, .26f, point.x);
            return Weights(Body, 1f - follow, RightLeg, follow * (1f - side), LeftLeg, follow * side);
        }
        if (point.y < 2.13f && Mathf.Abs(point.x) < .88f)
        {
            int leg = point.x < 0f ? RightLeg : LeftLeg;
            if (point.y < .49f) return Between(leg + 1, leg + 2, Fade(.49f, .22f, point.y));
            if (point.y < 1.47f) return Between(leg, leg + 1, Fade(1.42f, .92f, point.y));
            return Between(leg, Body, Fade(1.72f, 2.17f, point.y));
        }

        float x = Mathf.Abs(point.x);
        int arm = point.x < 0f ? RightArm : LeftArm;
        if (point.y > 3.51f || x < .43f) return Between(Body, Body, 0f);
        if (x > 1.08f) return Between(arm + 1, arm + 2, Fade(1.19f, 1.33f, x));
        float edge = Mathf.Lerp(.68f, .47f, Mathf.InverseLerp(2.65f, 3.30f, point.y));
        float limb = Fade(edge, edge + .2f, x);
        float forearm = Fade(.72f, 1.08f, x);
        return Weights(Body, 1f - limb, arm, limb * (1f - forearm), arm + 1, limb * forearm);
    }

    private static float Fade(float start, float end, float value) =>
        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, value));

    private static BoneWeight Between(int a, int b, float fraction) =>
        Weights(a, 1f - fraction, b, fraction, 0, 0f);

    private static BoneWeight Weights(int a, float wa, int b, float wb, int c, float wc)
    {
        if (wa < wb) (a, wa, b, wb) = (b, wb, a, wa);
        if (wb < wc) (b, wb, c, wc) = (c, wc, b, wb);
        if (wa < wb) (a, wa, b, wb) = (b, wb, a, wa);
        return new BoneWeight { boneIndex0 = a, weight0 = wa, boneIndex1 = b, weight1 = wb, boneIndex2 = c, weight2 = wc };
    }

    public float WalkScale => 1.36f * visual.localScale.y;

    public void EntranceWalk(float phase, float pace, Vector3 rightFoot, Vector3 leftFoot)
    {
        float level = Mathf.Min(rightFoot.y, leftFoot.y);
        visual.localPosition = rest + Vector3.up * visual.localScale.y * -.17f;
        Step(RightLeg, rightFoot.z * 1.36f * pace, (rightFoot.y - level) * 1.35f * pace);
        Step(LeftLeg, leftFoot.z * 1.36f * pace, (leftFoot.y - level) * 1.35f * pace);

        float swing = Mathf.Sin(phase * 2f * Mathf.PI) * pace;
        bones[LeftArm].localRotation = Quaternion.Euler(9f * swing, 0f, 15f);
        bones[LeftArm + 1].localRotation = Quaternion.Euler(-6f, 0f, 0f);
        bones[RightArm].localRotation = Quaternion.Euler(-8f + 3f * swing, 0f, -23f);
        bones[RightArm + 1].localRotation = Quaternion.Euler(-9f, 0f, 0f);
        RightHand.localRotation = Quaternion.identity;
    }

    private void Step(int leg, float forward, float lift)
    {
        var hip = bones[leg];
        var knee = bones[leg + 1];
        var ankle = bones[leg + 2];
        float thigh = knee.localPosition.magnitude;
        float shin = ankle.localPosition.magnitude;
        float floor = (rest.y - visual.localPosition.y) / visual.localScale.y;
        var target = new Vector3(hip.localPosition.x, floor + .28f + lift, -.13f + forward);
        Vector3 line = target - hip.localPosition;
        float length = Mathf.Clamp(line.magnitude, .15f, thigh + shin - .008f);
        Vector3 axis = line.normalized;
        float along = (thigh * thigh - shin * shin + length * length) / (2f * length);
        Vector3 bend = Vector3.ProjectOnPlane(Vector3.forward, axis).normalized;
        Vector3 towardKnee = (axis * along + bend * Mathf.Sqrt(Mathf.Max(0f, thigh * thigh - along * along))).normalized;
        hip.localRotation = Quaternion.LookRotation(Vector3.Cross(Vector3.right, -towardKnee), -towardKnee);
        float flex = Mathf.Acos(Mathf.Clamp((length * length - thigh * thigh - shin * shin) / (2f * thigh * shin), -1f, 1f));
        knee.localRotation = Quaternion.Euler(flex * Mathf.Rad2Deg, 0f, 0f);
        ankle.rotation = visual.rotation;
    }

    public void Walk(float phase, float strength, float responsiveness)
    {
        float rightSwing = Mathf.Sin(phase);
        float leftSwing = -rightSwing;
        Bend(RightLeg + 1, Mathf.Max(0f, rightSwing) * strength * 36f, responsiveness);
        Bend(LeftLeg + 1, Mathf.Max(0f, leftSwing) * strength * 36f, responsiveness);
        Bend(RightArm + 1, -22f - rightSwing * strength * 9f, responsiveness);
        Bend(LeftArm + 1, -19f - leftSwing * strength * 13f, responsiveness);
        GroundFeet(Mathf.Abs(Mathf.Cos(phase)) * strength * .035f, responsiveness);
    }

    private void Bend(int index, float angle, float blend)
    {
        bones[index].localRotation = Quaternion.Slerp(bones[index].localRotation,
            Quaternion.Euler(angle, 0f, 0f), blend);
    }

    public void GroundFeet(float airborneHeight, float blend)
    {
        // Keep the soles level while the legs articulate, then place the lowest sole on the floor.
        var level = Quaternion.LookRotation(Vector3.ProjectOnPlane(visual.forward, Vector3.up), Vector3.up);
        bones[RightLeg + 2].rotation = level;
        bones[LeftLeg + 2].rotation = level;
        float lowest = Mathf.Min(visual.parent.InverseTransformPoint(bones[RightLeg + 2].position).y,
                                 visual.parent.InverseTransformPoint(bones[LeftLeg + 2].position).y);
        float soleHeight = .28f * visual.localScale.y;
        var position = visual.localPosition;
        float target = position.y + rest.y + soleHeight + airborneHeight - lowest;
        position.y = Mathf.Lerp(position.y, target, blend);
        visual.localPosition = position;
    }

    public void Dispose()
    {
        foreach (var mesh in meshes) Object.Destroy(mesh);
    }
}

