using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public sealed class PortalAccessibility : MonoBehaviour
{
    public Transform target;
    public TextMeshPro label;
    public string destination;
    public Color portalColor;
    Material cardMaterial, accentMaterial, textMaterial;
    public static void AddMarkers(Scene scene)
    {
        if (scene.name == "FaseVenus" || scene.name.StartsWith("Venus_", System.StringComparison.Ordinal)) return;
        foreach(var root in scene.GetRootGameObjects()) if(root.GetComponent<PortalAccessibility>()!=null) return;
        CreateMarkers(scene,Resources.Load<TMP_FontAsset>("Fonts/Romanus SDF"));
    }
    public static void CreateMarkers(Scene scene,TMP_FontAsset font)
    {
        if(font==null) { Debug.LogWarning("Fonte Romanus dos portais não está disponível."); return; }
        var destinations=new HashSet<string>();
        foreach(var root in scene.GetRootGameObjects()) foreach(var portal in root.GetComponentsInChildren<Portal>(true))
        {
            if(portal.ocultarNomeAcima) continue;
            string name=portal.nomeDaCena?.Replace("Cena","").Replace("Fase","");
            if(string.IsNullOrWhiteSpace(name) || destinations.Contains(name)) continue;
            var renderer=portal.GetComponent<Renderer>() ?? portal.GetComponentInChildren<Renderer>();
            if(renderer==null) continue;
            destinations.Add(name);
            var go=new GameObject("Seletor do portal / "+name); SceneManager.MoveGameObjectToScene(go,scene);
            go.transform.position=renderer.bounds.center+Vector3.up*(renderer.bounds.extents.y+.85f);
            var marker=go.AddComponent<PortalAccessibility>(); marker.target=portal.transform; marker.destination=name; marker.portalColor=PortalColor(name);
            marker.Build(font,destinations.Count); marker.Reposition();
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null && player.scene == scene) marker.FaceApproach(player.transform.position);
        }
    }
    static Color PortalColor(string name)
    {
        switch(name.ToLowerInvariant())
        {
            case "terra": return new Color(.45f,.90f,1f);
            case "venus": return new Color(1f,.78f,.35f);
            case "marte": return new Color(1f,.56f,.39f);
            case "jupiter": return new Color(1f,.86f,.60f);
            case "urano": return new Color(.66f,.83f,1f);
            case "boss": return new Color(.87f,.68f,1f);
            default: return new Color(.77f,.83f,1f);
        }
    }
    void Build(TMP_FontAsset font,int index)
    {
        cardMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit")); cardMaterial.color=new Color(.015f,.018f,.04f);
        accentMaterial=new Material(cardMaterial); accentMaterial.color=portalColor;
        Quad("Caixa de contraste",new Vector3(0,0,.04f),new Vector2(4.8f,1.05f),cardMaterial);
        Quad("Borda superior",new Vector3(0,.525f,0),new Vector2(4.8f,.024f),accentMaterial);
        Quad("Borda inferior",new Vector3(0,-.525f,0),new Vector2(4.8f,.024f),accentMaterial);
        Quad("Borda esquerda",new Vector3(-2.4f,0,0),new Vector2(.024f,1.05f),accentMaterial);
        Quad("Borda direita",new Vector3(2.4f,0,0),new Vector2(.024f,1.05f),accentMaterial);
        textMaterial=new Material(font.material);
        textMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth,.12f); textMaterial.SetColor(ShaderUtilities.ID_OutlineColor,Color.black);
        label=Text("Destino",font,"["+index.ToString("D2")+"] "+destination.ToUpperInvariant(),new Vector3(.32f,.13f,-.01f),new Vector2(3.8f,.55f),3f,portalColor);
        Text("Legenda",font,"PORTAL / ACESSO",new Vector3(.35f,-.27f,-.01f),new Vector2(3.7f,.28f),1.2f,new Color(.87f,.90f,.97f));
        var icon=new GameObject("Símbolo do destino",typeof(LineRenderer)); icon.transform.SetParent(transform,false);
        var line=icon.GetComponent<LineRenderer>(); line.useWorldSpace=false; line.loop=true; line.sharedMaterial=accentMaterial; line.startWidth=.045f; line.endWidth=.045f;
        int sides=3+(index-1)%6; line.positionCount=sides;
        for(int i=0;i<sides;i++)
        {
            float a=2*Mathf.PI*i/sides+Mathf.PI*.5f;
            line.SetPosition(i,new Vector3(-1.90f+Mathf.Cos(a)*.30f,Mathf.Sin(a)*.30f,-.02f));
        }
    }
    TextMeshPro Text(string name,TMP_FontAsset font,string value,Vector3 position,Vector2 size,float pointSize,Color color)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshPro)); go.transform.SetParent(transform,false); go.transform.localPosition=position;
        var text=go.GetComponent<TextMeshPro>(); text.font=name=="Legenda" ? Resources.Load<TMP_FontAsset>("Fonts/Basic SDF") : font; if(text.font==null) text.font=font; text.fontSharedMaterial=name=="Legenda" ? text.font.material : textMaterial; text.text=value; text.fontSize=pointSize; text.color=color;
        text.alignment=TextAlignmentOptions.Center; text.textWrappingMode=TextWrappingModes.NoWrap; text.rectTransform.sizeDelta=size;
        return text;
    }
    void Quad(string name,Vector3 position,Vector2 size,Material material)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Quad); go.name=name; go.transform.SetParent(transform,false); go.transform.localPosition=position; go.transform.localScale=new Vector3(size.x,size.y,1);
        go.GetComponent<Renderer>().sharedMaterial=material;
        if(Application.isPlaying) Destroy(go.GetComponent<Collider>()); else DestroyImmediate(go.GetComponent<Collider>());
    }
    public void Reposition()
    {
        if(target==null) return;
        var surface=target.GetComponent<Renderer>() ?? target.GetComponentInChildren<Renderer>();
        if(surface==null) return;
        Bounds bounds=surface.bounds;
        float radius=Mathf.Max(bounds.extents.x,bounds.extents.z,1f)*2.5f;
        foreach(var root in gameObject.scene.GetRootGameObjects())
            foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if(renderer.transform.IsChildOf(transform)) continue;
                bool portal=false;
                for(var t=renderer.transform;t!=null;t=t.parent)
                    if(t.name.IndexOf("portal",System.StringComparison.OrdinalIgnoreCase)>=0) { portal=true; break; }
                var offset=renderer.bounds.center-surface.bounds.center; offset.y=0;
                if(portal && offset.magnitude<radius && renderer.bounds.size.magnitude<30f) bounds.Encapsulate(renderer.bounds);
            }
        transform.position=new Vector3(surface.bounds.center.x,bounds.max.y+1.2f,surface.bounds.center.z);
        transform.localScale=Vector3.one*.65f;
    }
    public void FaceApproach(Vector3 approach)
    {
        Vector3 forward = Vector3.ProjectOnPlane(transform.position - approach, Vector3.up);
        if (forward.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(forward);
    }
    void LateUpdate()
    {
        if(target==null) { Destroy(gameObject); return; }
        var camera=Camera.main; if(camera==null) return;
        float distance=Vector3.Distance(camera.transform.position,transform.position);
        foreach(Transform child in transform) child.gameObject.SetActive(distance<70);
    }
    void OnDestroy()
    {
        if(!Application.isPlaying) return;
        if(cardMaterial!=null) Destroy(cardMaterial);
        if(accentMaterial!=null) Destroy(accentMaterial);
        if(textMaterial!=null) Destroy(textMaterial);
    }
}
