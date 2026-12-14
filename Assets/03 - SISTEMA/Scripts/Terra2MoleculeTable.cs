using UnityEngine;
using StarterAssets;

public sealed class Terra2MoleculeTable : MonoBehaviour
{
    public Transform[] molecules;
    public Light proximityLight;
    public float activationDistance = 7f;
    public float bobAmplitude = .035f;
    ThirdPersonController player;
    Vector3[] home;

    void Start()
    {
        player = FindAnyObjectByType<ThirdPersonController>();
        home = new Vector3[molecules == null ? 0 : molecules.Length];
        for (int i = 0; i < home.Length; i++) if (molecules[i]) home[i] = molecules[i].localPosition;
    }

    void Update()
    {
        if (player == null) player = FindAnyObjectByType<ThirdPersonController>();
        bool near = player != null && Vector3.Distance(player.transform.position, transform.position) <= activationDistance;
        if (proximityLight) proximityLight.intensity = Mathf.Lerp(proximityLight.intensity, near ? 3.2f : .15f, Time.unscaledDeltaTime * 3f);
        if (molecules == null) return;
        for (int i = 0; i < molecules.Length; i++)
        {
            Transform item = molecules[i];
            if (!item) continue;
            item.localPosition = home[i] + Vector3.up * (Mathf.Sin(Time.unscaledTime * 1.4f + i * 1.7f) * bobAmplitude);
            item.localRotation = Quaternion.Euler(0f, Time.unscaledDeltaTime * (18f + i * 7f), 0f) * item.localRotation;
        }
    }
}
