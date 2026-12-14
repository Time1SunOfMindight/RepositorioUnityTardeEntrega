using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public sealed class BackgroundMusic : MonoBehaviour
{
    private static BackgroundMusic instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInstance() { instance = null; }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        var source = GetComponent<AudioSource>();
        MarteAudio.Route(source, true);
        source.loop = true;
        source.spatialBlend = 0f;
        if (source.clip != null && !source.isPlaying) source.Play();
    }

    private void OnDestroy() { if (instance == this) instance = null; }
}

internal static class MarteAudio
{
    static UnityEngine.Audio.AudioMixer mixer;

    internal static void Route(AudioSource source, bool soundtrack)
    {
        if (source.outputAudioMixerGroup) return;
        if (!mixer) mixer = Resources.Load<UnityEngine.Audio.AudioMixer>("GameAudio");
        if (!mixer) return;

        string groupName = soundtrack ? "Music" : "Effects";
        source.outputAudioMixerGroup = System.Array.Find(mixer.FindMatchingGroups(groupName),
            group => group.name == groupName);
    }
}
