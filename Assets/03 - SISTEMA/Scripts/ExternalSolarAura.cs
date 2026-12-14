using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;

public sealed class ExternalSolarAura : MonoBehaviour
{
    public Transform halo;
    public Material outlineMaterial;
    public Renderer[] sources;
    public Renderer[] outlines;
    public void RebuildOutline()
    {
        if(halo)halo.gameObject.SetActive(false);
        if(!outlineMaterial)return;
        var original=GetComponentsInChildren<Renderer>(true);
        var src=new List<Renderer>();var dst=new List<Renderer>();
        foreach(var renderer in original){
            if(!renderer.enabled||!renderer.gameObject.activeInHierarchy||renderer is ParticleSystemRenderer||renderer is LineRenderer||renderer.name.Contains("Contorno")||renderer.name.Contains("Aura"))continue;
            Renderer copy=null;int slots=1;
            var go=new GameObject("Contorno / "+renderer.name);go.transform.SetParent(renderer.transform,false);
            if(renderer is SkinnedMeshRenderer skin&&skin.sharedMesh){var clone=go.AddComponent<SkinnedMeshRenderer>();clone.sharedMesh=skin.sharedMesh;clone.bones=skin.bones;clone.rootBone=skin.rootBone;clone.localBounds=skin.localBounds;clone.updateWhenOffscreen=skin.updateWhenOffscreen;clone.quality=skin.quality;slots=skin.sharedMesh.subMeshCount;copy=clone;}
            else if(renderer is MeshRenderer&&renderer.TryGetComponent<MeshFilter>(out var filter)&&filter.sharedMesh){go.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;copy=go.AddComponent<MeshRenderer>();slots=filter.sharedMesh.subMeshCount;}
            else{DestroyImmediate(go);continue;}
            var materials=new Material[slots];for(int n=0;n<slots;n++)materials[n]=outlineMaterial;copy.sharedMaterials=materials;copy.shadowCastingMode=ShadowCastingMode.Off;copy.receiveShadows=false;copy.lightProbeUsage=LightProbeUsage.Off;copy.reflectionProbeUsage=ReflectionProbeUsage.Off;src.Add(renderer);dst.Add(copy);
        }
        sources=src.ToArray();outlines=dst.ToArray();
    }
    void LateUpdate()
    {
        if(halo&&halo.gameObject.activeSelf)halo.gameObject.SetActive(false);
        if(sources==null||outlines==null)return;
        for(int n=0;n<Mathf.Min(sources.Length,outlines.Length);n++){
            var source=sources[n];var outline=outlines[n];if(!outline)continue;outline.enabled=source&&source.enabled;
            if(source is SkinnedMeshRenderer skin&&outline is SkinnedMeshRenderer copy)for(int b=0;b<skin.sharedMesh.blendShapeCount;b++)copy.SetBlendShapeWeight(b,skin.GetBlendShapeWeight(b));
        }
    }
    void OnDisable(){if(outlines!=null)foreach(var outline in outlines)if(outline)outline.enabled=false;}
}
