using UnityEngine;
using UnityEngine.UI;

public sealed class GlassButtonImage : Image
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear(); var r = rectTransform.rect;
        Ring(vh, Expand(r,6), Expand(r,2), 24, new Color(.66f,.48f,1,.07f));
        Ring(vh, Expand(r,3), r, 21, new Color(.72f,.58f,1,.14f));
        Fill(vh,r,18);
        Ring(vh,r,Expand(r,-1.5f),18,new Color(.74f,.64f,1,.75f));
        Ring(vh,Expand(r,-2),Expand(r,-3),16,new Color(.90f,.85f,1,.12f));
    }
    Rect Expand(Rect r,float d) { return new Rect(r.x-d,r.y-d,r.width+d*2,r.height+d*2); }
    Vector2 Point(Rect r,float radius,int i)
    {
        radius=Mathf.Min(radius,Mathf.Min(r.width,r.height)/2);
        int corner=i/9; float angle=(-90+corner*90+(i%9)*90f/8)*Mathf.Deg2Rad;
        Vector2 center=corner==0?new Vector2(r.xMax-radius,r.yMin+radius):corner==1?new Vector2(r.xMax-radius,r.yMax-radius):corner==2?new Vector2(r.xMin+radius,r.yMax-radius):new Vector2(r.xMin+radius,r.yMin+radius);
        return center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
    }
    void Fill(VertexHelper vh,Rect r,float radius)
    {
        int start=vh.currentVertCount;
        Vertex(vh,r.center,Shade(r,r.center));
        for(int i=0;i<36;i++) { var p=Point(r,radius,i); Vertex(vh,p,Shade(r,p)); }
        for(int i=0;i<36;i++) vh.AddTriangle(start,start+1+i,start+1+(i+1)%36);
    }
    Color Shade(Rect r,Vector2 p) { return Color.Lerp(new Color(.055f,.055f,.13f,.78f),new Color(.32f,.30f,.48f,.80f),Mathf.InverseLerp(r.yMin,r.yMax,p.y)); }
    void Ring(VertexHelper vh,Rect outer,Rect inner,float radius,Color tint)
    {
        int start=vh.currentVertCount;
        for(int i=0;i<36;i++) { Vertex(vh,Point(outer,radius,i),tint); Vertex(vh,Point(inner,Mathf.Max(0,radius-(outer.width-inner.width)/2),i),tint); }
        for(int i=0;i<36;i++) { int a=start+i*2,b=start+((i+1)%36)*2; vh.AddTriangle(a,b,a+1); vh.AddTriangle(b,b+1,a+1); }
    }
    void Vertex(VertexHelper vh,Vector2 p,Color tint) { var v=UIVertex.simpleVert; v.position=p; v.color=tint*color; vh.AddVert(v); }
}
