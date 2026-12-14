using UnityEngine;

/// <summary>Applies the dash effect to the animated player model.</summary>
[DisallowMultipleComponent]
public sealed class SolAnimeDash : MonoBehaviour
{
    [Header("Entrada e saida visiveis")]
    [Min(0)] public float entrySeconds=.09f, exitSeconds=.08f;
    public bool IsPlaying {get;private set;}
    Renderer[] sources;
    Transform visualRoot;
    bool[] visibleBeforeDash, updateSkinBeforeDash;
    Animator dashAnimator;
    AnimatorCullingMode originalCulling;
    bool silhouetteActive;
    Material[][] originalMaterials;
    Material liveMaterial;

    float hideAt, revealAt;
    static readonly int ColorId=Shader.PropertyToID("_Color");
    public void Begin(float seconds=.32f)
    {
        if(!isActiveAndEnabled||IsPlaying)return;
        if(liveMaterial==null){
            var shader=Resources.Load<Shader>("AnimeDashSilhouette");
            if(shader==null){Debug.LogWarning("Dash: shader AnimeDashSilhouette ausente.",this);return;}

            liveMaterial = new Material(shader) { name = "Silhueta animada da esquiva" };
            liveMaterial.SetColor(ColorId, new Color(1f, .94f, .59f, .84f));
        }
        visualRoot = transform.Find("Sol_Modelagem");
        sources = GetComponentsInChildren<Renderer>(false);
        visibleBeforeDash = new bool[sources.Length];
        updateSkinBeforeDash = new bool[sources.Length];
        originalMaterials = new Material[sources.Length][];
        dashAnimator = GetComponent<Animator>();
        if (dashAnimator)
        {
            originalCulling = dashAnimator.cullingMode;
            dashAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }
        for (int i = 0; i < sources.Length; i++)
        {
            visibleBeforeDash[i] = sources[i].enabled && !sources[i].forceRenderingOff;
            if (sources[i] is SkinnedMeshRenderer skin)
            {
                updateSkinBeforeDash[i] = skin.updateWhenOffscreen;
                if (visibleBeforeDash[i]) skin.updateWhenOffscreen = true;
            }
        }

        // Let the anticipation and recovery poses show instead of hiding the full animation.
        float startedAt=Time.time;hideAt=startedAt+Mathf.Min(entrySeconds,seconds*.3f);
        revealAt=startedAt+Mathf.Max(seconds*.6f,seconds-exitSeconds);
        IsPlaying=true;
    }
    public void End()
    {
        if (!IsPlaying) return;
        IsPlaying = false;
        if (dashAnimator) dashAnimator.cullingMode = originalCulling;
        for (int i = 0; i < sources.Length; i++)
        {
            if (!sources[i] || !visibleBeforeDash[i]) continue;
            if (originalMaterials[i] != null) sources[i].sharedMaterials = originalMaterials[i];
            if (sources[i] is SkinnedMeshRenderer skin)
                skin.updateWhenOffscreen = updateSkinBeforeDash[i];
        }
        silhouetteActive = false;
    }
    void LateUpdate()
    {
        if (IsPlaying)
        {
            if (Time.time >= revealAt) End();
            else if (Time.time >= hideAt)
            {
                if (!silhouetteActive) ApplyLiveSilhouette();
            }
        }
    }

    void ApplyLiveSilhouette()
    {
        silhouetteActive = true;
        for (int i = 0; i < sources.Length; i++)
        {
            var source = sources[i];
            if (!source || !visibleBeforeDash[i] || (visualRoot && !source.transform.IsChildOf(visualRoot)))
                continue;
            originalMaterials[i] = source.sharedMaterials;
            var silhouette = new Material[originalMaterials[i].Length];
            for (int slot = 0; slot < silhouette.Length; slot++) silhouette[slot] = liveMaterial;
            source.sharedMaterials = silhouette;
        }
    }

    void OnDisable() => End();
    void OnDestroy() { if (liveMaterial) Destroy(liveMaterial); }
}



