using UnityEngine;
/// <summary>Shared matte presentation for encounter UI; never modifies the global skin.</summary>
public static class GuardianPresentation {
 public static readonly Color Paper=new Color32(238,230,210,255),Ink=new Color32(47,43,39,255),Muted=new Color32(111,99,83,255),Rust=new Color32(161,71,42,255),Red=new Color32(163,48,37,255),Teal=new Color32(22,110,112,255);
 static Font body,strong;
 public static void Prepare(float scale){}
 public static GUIStyle Heading(int size,Color color,TextAnchor anchor=TextAnchor.MiddleLeft){
  var s=Text(size,color,false,anchor);s.font=GuardianUIFonts.Title;return s;
 }
 public static void GlowingTitle(Rect r,string text,int size){
  var shadow=Heading(size,new Color(0,0,0,.9f));GUI.Label(new Rect(r.x+1.5f,r.y+2,r.width,r.height),text,shadow);
  var style=Heading(size,new Color32(254,200,151,65));
  foreach(var offset in new[]{new Vector2(-1.5f,0),new Vector2(1.5f,0),new Vector2(0,-1.5f),new Vector2(0,1.5f)})GUI.Label(new Rect(r.position+offset,r.size),text,style);
  style.normal.textColor=style.hover.textColor=style.active.textColor=style.focused.textColor=Color.white;GUI.Label(r,text,style);
 }
 public static GUIStyle Text(int size,Color color,bool bold=false,TextAnchor anchor=TextAnchor.UpperLeft){
  if(body==null)body=GuardianUIFonts.BodyStrong;
  if(strong==null)strong=GuardianUIFonts.BodyStrong;
  var font=bold?strong:body;
  if(font==null)font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
  var s=new GUIStyle(GUI.skin.label){font=font,fontSize=Mathf.Max(10,size),fontStyle=FontStyle.Normal,alignment=anchor,wordWrap=true,padding=new RectOffset(0,0,0,0)};
  s.normal.textColor=s.hover.textColor=s.active.textColor=s.focused.textColor=s.onNormal.textColor=s.onHover.textColor=color;return s;
 } public static void Fill(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
}