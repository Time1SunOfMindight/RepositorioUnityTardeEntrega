using UnityEngine;
using UnityEngine.UI;
public sealed class SunStatusBadge : MaskableGraphic {
 protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();Vector2 c=rectTransform.rect.center;float scale=Mathf.Min(rectTransform.rect.width,rectTransform.rect.height)/60f;for(int i=0;i<8;i++){float a=i*Mathf.PI/4;float tip=i%2==0?29:23;Tri(vh,c+Polar(a-.18f,12)*scale,c+Polar(a,tip)*scale,c+Polar(a+.18f,12)*scale,new Color(.9f,.63f,.04f),new Color(1,.94f,.35f));}Disc(vh,c,14*scale,new Color(.64f,.39f,.015f),new Color(1,.82f,.08f));Disc(vh,c,12.3f*scale,new Color(1,.72f,.015f),new Color(1,.86f,.12f));Disc(vh,c+new Vector2(-4,4)*scale,2.3f*scale,new Color(1,1,.72f,.8f),new Color(1,1,.8f,.25f));}
 static Vector2 Polar(float a,float r)=>new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
 static void Tri(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Color edge,Color tip){int n=v.currentVertCount;v.AddVert(a,edge,Vector2.zero);v.AddVert(b,tip,Vector2.zero);v.AddVert(c,edge,Vector2.zero);v.AddTriangle(n,n+1,n+2);}
 static void Disc(VertexHelper v,Vector2 c,float radius,Color center,Color edge){int n=v.currentVertCount;v.AddVert(c,center,Vector2.zero);for(int j=0;j<=40;j++)v.AddVert(c+Polar(j*Mathf.PI*2/40,radius),edge,Vector2.zero);for(int j=0;j<40;j++)v.AddTriangle(n,n+j+1,n+j+2);}
}
