using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using StarterAssets;

public sealed class Terra2Purifier : MonoBehaviour
{
    public Terra2InfectedZone zone;
    public Light indicator;
    public GameObject exitBarrier;
    public bool IsRunning { get; private set; }
    public bool IsComplete { get; private set; }
    public float Progress { get; private set; }
    public float duration = 3.5f;
    Text prompt;
    Image progressFill;
    GameObject canvas, progressPanel, effects;
    ThirdPersonController player;
    Transform scan;
    readonly List<Transform> molecules = new List<Transform>();
    Material energyMaterial;
    Mesh moleculeMesh;
    Vector3 chamberCenter, chamberSize;
    float animationTime;
    Color idleColor;
    float idleIntensity;

    void Start()
    {
        player = FindAnyObjectByType<ThirdPersonController>();
        if (indicator != null) { idleColor = indicator.color; idleIntensity = indicator.intensity; }
        canvas = new GameObject("Purificador / instruções",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.GetComponent<Canvas>().sortingOrder = 55;
        var scale = canvas.GetComponent<CanvasScaler>(); scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution = new Vector2(1600,900); scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var g = new GameObject("Ativar",typeof(RectTransform),typeof(Text)); g.transform.SetParent(canvas.transform,false);
        var r = g.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = new Vector2(.5f,0); r.pivot = new Vector2(.5f,0);
        r.anchoredPosition = new Vector2(0,28); r.sizeDelta = new Vector2(1300,75);
        prompt = g.GetComponent<Text>(); prompt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        prompt.fontSize = 24; prompt.alignment = TextAnchor.MiddleCenter; prompt.color = Color.white; prompt.raycastTarget = false;
        var shadow = g.AddComponent<Shadow>(); shadow.effectColor = Color.black; shadow.effectDistance = new Vector2(2,-2);
        progressPanel = new GameObject("Verificação / progresso",typeof(RectTransform),typeof(Image));
        progressPanel.transform.SetParent(canvas.transform,false);
        var panelRect = progressPanel.GetComponent<RectTransform>(); panelRect.anchorMin = panelRect.anchorMax = new Vector2(.5f,0);
        panelRect.anchoredPosition = new Vector2(0,114); panelRect.sizeDelta = new Vector2(460,12);
        var background = progressPanel.GetComponent<Image>(); background.color = new Color(.025f,.055f,.09f,.9f); background.raycastTarget = false;
        var fill = new GameObject("Progresso",typeof(RectTransform),typeof(Image)); fill.transform.SetParent(progressPanel.transform,false);
        var fr = fill.GetComponent<RectTransform>(); fr.anchorMin = Vector2.zero; fr.anchorMax = new Vector2(0,1); fr.offsetMin = new Vector2(2,2); fr.offsetMax = new Vector2(-2,-2);
        progressFill = fill.GetComponent<Image>(); progressFill.color = new Color(.25f,.85f,1); progressFill.raycastTarget = false;
        progressPanel.SetActive(false); BuildEffects();
    }
    void BuildEffects()
    {
        // Use the imported glass chamber bounds, preserving the original model and materials.
        Renderer chamber = null;
        foreach (var r in GetComponentsInChildren<Renderer>()) if (r.name == "pCylinder3") { chamber = r; break; }
        if (chamber != null)
        {
            chamberCenter = transform.InverseTransformPoint(chamber.bounds.center);
            Vector3 size = chamber.bounds.size;
            chamberSize = new Vector3(size.x / Mathf.Abs(transform.lossyScale.x),size.y / Mathf.Abs(transform.lossyScale.y),size.z / Mathf.Abs(transform.lossyScale.z));
        }
        else { chamberCenter = new Vector3(0,2,0); chamberSize = new Vector3(1.2f,1.5f,1.2f); }
        effects = new GameObject("Purificador / varredura molecular"); effects.transform.SetParent(transform,false);
        var shader = Shader.Find("Universal Render Pipeline/Unlit"); if (shader == null) shader = Shader.Find("Unlit/Color");
        energyMaterial = new Material(shader); energyMaterial.color = new Color(.2f,.88f,1);
        scan = new GameObject("Anel de verificação",typeof(LineRenderer)).transform; scan.SetParent(effects.transform,false);
        var ring = scan.GetComponent<LineRenderer>(); ring.useWorldSpace = false; ring.loop = true; ring.positionCount = 24;
        ring.widthMultiplier = .035f; ring.sharedMaterial = energyMaterial;
        float radius = Mathf.Min(chamberSize.x,chamberSize.z)*.43f;
        for (int i=0;i<24;i++) { float a=i*Mathf.PI*2/24; ring.SetPosition(i,new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius)); }
        moleculeMesh = new Mesh { name = "Molécula / octaedro low poly" };
        moleculeMesh.vertices = new[] { Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back };
        moleculeMesh.triangles = new[] { 0,4,3,0,3,5,0,5,2,0,2,4,1,3,4,1,5,3,1,2,5,1,4,2 }; moleculeMesh.RecalculateNormals();
        for (int i=0;i<8;i++)
        {
            var atom = new GameObject("Molécula preservada "+(i+1),typeof(MeshFilter),typeof(MeshRenderer));
            atom.transform.SetParent(effects.transform,false); atom.GetComponent<MeshFilter>().sharedMesh = moleculeMesh;
            atom.GetComponent<MeshRenderer>().sharedMaterial = energyMaterial;
            atom.transform.localScale = Vector3.one*Mathf.Min(radius*.16f,.12f); molecules.Add(atom.transform);
        }
        effects.SetActive(false);
    }
    void Update()
    {
        if (prompt != null && player != null)
        {
            bool near = Vector3.Distance(player.transform.position,transform.position)<3.8f;
            prompt.text = Time.timeScale==0 ? "" : IsRunning ? "VERIFICANDO MOLÉCULAS · "+Mathf.FloorToInt(Progress*100)+"%" : !near ? "" : IsComplete ? "PURIFICAÇÃO CONCLUÍDA · Passagem liberada." : zone==null || !zone.Cleared ? "Neutralize os inimigos da zona 2 antes de ativar o purificador." : "E · Ativar purificador e verificar moléculas";
            progressPanel.SetActive(IsRunning && Time.timeScale>0);
            if (near && Time.timeScale>0 && Keyboard.current!=null && Keyboard.current.eKey.wasPressedThisFrame) TryActivate();
        }

    }
    public bool TryActivate()
    {
        if (!isActiveAndEnabled || effects==null || Time.timeScale==0 || zone==null || !zone.Cleared || IsRunning || IsComplete) return false;
        StartCoroutine(Run()); return true;
    }
    IEnumerator Run()
    {
        IsRunning = true; Progress = 0; animationTime = 0; effects.SetActive(true);
        float total = Mathf.Max(.1f,duration);
        while (animationTime<total)
        {
            animationTime += Time.deltaTime; Progress = Mathf.Clamp01(animationTime/total); AnimateProcessing(); yield return null;
        }
        Progress = 1; IsRunning = false; IsComplete = true; effects.SetActive(false); progressPanel.SetActive(false);
        Terra2GateDisintegration.Open(exitBarrier);
        if (indicator!=null) { indicator.color = new Color(.25f,1,.6f); indicator.intensity = 3; }
    }
    void AnimateProcessing()
    {
        float height = Mathf.Max(.1f,chamberSize.y*.7f), radius = Mathf.Min(chamberSize.x,chamberSize.z)*.3f;
        scan.localPosition = chamberCenter+Vector3.up*((Mathf.PingPong(animationTime*.7f,1)-.5f)*height);
        for (int i=0;i<molecules.Count;i++)
        {
            float a = animationTime*(1.6f+Progress)+i*Mathf.PI*2/molecules.Count;
            molecules[i].localPosition = chamberCenter+new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a*1.5f+i)*height*.36f,Mathf.Sin(a)*radius);
            molecules[i].localRotation = Quaternion.Euler(animationTime*45+i*30,animationTime*80,0);
        }
        var color = Color.Lerp(new Color(.2f,.82f,1),new Color(.25f,1,.6f),Progress);
        energyMaterial.color = color;
        if (indicator!=null) { indicator.color=color; indicator.intensity=2+Mathf.Sin(animationTime*8)*.6f; }
        var rect = progressFill.rectTransform; rect.anchorMax = new Vector2(Progress,1); progressFill.color=color;
    }
    void OnDisable()
    {
        StopAllCoroutines(); IsRunning=false;
        if (!IsComplete) { Progress=0; if (indicator!=null) { indicator.color=idleColor; indicator.intensity=idleIntensity; } }
        if (effects!=null) effects.SetActive(false);
        if (canvas!=null) canvas.SetActive(false);
    }
    void OnEnable() { if (canvas!=null) canvas.SetActive(true); }
    void OnDestroy()
    {
        if (canvas!=null) Destroy(canvas);
        if (energyMaterial!=null) Destroy(energyMaterial);
        if (moleculeMesh!=null) Destroy(moleculeMesh);
    }
}
