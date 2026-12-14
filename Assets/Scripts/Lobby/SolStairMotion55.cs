using UnityEngine;

// Compatibility for existing movement and lobby paths. No animation or bone manipulation.
public sealed class SolStairMotion55 : MonoBehaviour
{
    public float LastFactor => 1f;
    public int Direction => 0;
    public float MaxLift => 0f;

    public static float SpeedMultiplier(Transform actor, Vector2 input) => 1f;

    public static bool Ground(Vector3 point, Transform actor, out RaycastHit result)
    {
        result = default;
        float distance = float.PositiveInfinity;
        foreach (var hit in Physics.RaycastAll(point + Vector3.up * .75f, Vector3.down, 1.9f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(actor) || hit.normal.y < .55f || hit.collider.gameObject.scene != actor.gameObject.scene) continue;
            if (hit.distance >= distance) continue;
            distance = hit.distance;
            result = hit;
        }
        return distance < float.PositiveInfinity;
    }

    public static float[] WalkProfile(Vector3 entry, Vector3 end, Terrain terrain, Transform actor)
    {
        var weights = new float[65];
        for (int i = 1; i <= 64; i++) weights[i] = i;
        return weights;
    }

    public static float WalkProgress(float[] weights, float progress) => Mathf.Clamp01(progress);
}
