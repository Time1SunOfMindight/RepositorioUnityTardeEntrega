using UnityEngine;
/// <summary>Reference-inspired red guardian and solar yellow player bars, rendered from live values.</summary>
public static class GuardianHealthBars {
 static Texture2D red,gold,halo,sun;
 public static float Scale=>Mathf.Min(Screen.width/1280f,Screen.height/760f);
 public static Rect BossRect=>new Rect((Screen.width-650*Scale)*.5f,92*Scale,650*Scale,21*Scale);
 public static Rect PlayerRect=>new Rect(65*Scale,34*Scale,278*Scale,20*Scale);
 static Texture2D Texture(int w,int h,string name){return new Texture2D(w,h,TextureFormat.RGBA32,false){name=name,hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp};}
 static void Ensure(){
  if(red!=null)return;
  red=Texture(1,32,"Guardian ruby fill");gold=Texture(1,32,"Solar gold fill");
  for(int y=0;y<32;y++){
   float v=y/31f,edge=Mathf.Pow(Mathf.Abs(v-.5f)*2,2);
   Color r=Color.Lerp(new Color(.76f,.015f,.018f),new Color(.27f,.002f,.005f),edge);
   Color g=Color.Lerp(new Color(.86f,.85f,.16f),new Color(.52f,.43f,.015f),edge*.55f);
   if(y>26){r=Color.Lerp(r,new Color(1,.38f,.3f),.5f);g=Color.Lerp(g,new Color(1,.97f,.62f),.6f);}
   red.SetPixel(0,y,r);gold.SetPixel(0,y,g);
  }red.Apply();gold.Apply();
  halo=Texture(64,64,"Soft UI halo");for(int y=0;y<64;y++)for(int x=0;x<64;x++){float dx=(x-31.5f)/31.5f,dy=(y-31.5f)/31.5f;halo.SetPixel(x,y,new Color(1,1,1,Mathf.Exp(-(dx*dx+dy*dy)*5)*.8f));}halo.Apply();
  sun=Texture(128,192,"Solar player emblem");
  for(int y=0;y<192;y++)for(int x=0;x<128;x++){
   Vector2 p=new Vector2(x-64,y-96);float r=p.magnitude,a=Mathf.Atan2(p.y,p.x);int ray=Mathf.RoundToInt(a/(Mathf.PI/4));float diff=Mathf.Abs(Mathf.DeltaAngle(a*Mathf.Rad2Deg,ray*45))*Mathf.Deg2Rad;
   int direction=(ray%8+8)%8;float outer=direction==2||direction==6?90:direction==0||direction==4?61:54;
   float limit=29+(outer-29)*Mathf.Clamp01(1-diff/.2f),alpha=Mathf.Clamp01(limit-r+1);
   Color c=Color.Lerp(new Color(.73f,.43f,.035f),new Color(1,.81f,.23f),Mathf.Clamp01((limit-r)/3));
   if(r<29){float light=Mathf.Clamp01(.65f-p.x*.009f+p.y*.007f);c=Color.Lerp(new Color(.95f,.58f,.015f),new Color(1,.84f,.3f),light);if(r>26)c=new Color(.68f,.42f,.04f);}
   if(alpha<.01f){c=new Color(1,.83f,.24f);alpha=Mathf.Exp(-Mathf.Pow(Mathf.Max(0,r-limit)/12,2))*.16f;}
   if(Vector2.Distance(new Vector2(p.x*.9f,p.y*1.3f),new Vector2(-11,14))<4.5f)c=new Color(1,.98f,.69f);
   c.a=alpha;sun.SetPixel(x,y,c);
  }sun.Apply();
 }
 static void Tint(Rect r,Texture t,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,t);GUI.color=old;}
 public static void Draw(Rect frame,float value,bool player,float trail=-1){
  Ensure();value=Mathf.Clamp01(value);float scale=Scale,border=3*scale;
  Color rim=player?new Color(.79f,.65f,.015f):new Color(.36f,.12f,.115f);
  Tint(new Rect(frame.x-11*scale,frame.y-13*scale,frame.width+22*scale,frame.height+26*scale),halo,new Color(rim.r,rim.g,rim.b,.48f));
  GuardianPresentation.Fill(frame,rim);
  Rect inside=new Rect(frame.x+border,frame.y+border,frame.width-border*2,frame.height-border*2);GuardianPresentation.Fill(inside,new Color(.012f,.009f,.008f,.98f));
  if(trail>value)Tint(new Rect(inside.x,inside.y,inside.width*Mathf.Clamp01(trail),inside.height),player?gold:red,new Color(1,.64f,.3f,.32f));
  float pixels=inside.width*value;
  if(pixels>0){
   Tint(new Rect(inside.x,inside.y,pixels,inside.height),player?gold:red,Color.white);
   GuardianPresentation.Fill(new Rect(inside.x,inside.y,pixels,Mathf.Max(.7f,scale)),player?new Color(1,.97f,.55f,.6f):new Color(1,.6f,.52f,.4f));
   GUI.BeginGroup(inside);Tint(new Rect(pixels-16*scale,-5*scale,32*scale,inside.height+10*scale),halo,player?new Color(1,1,.7f,.85f):new Color(1,.7f,.61f,.63f));GUI.EndGroup();
  }
  if(!player)for(int i=1;i<3;i++)GuardianPresentation.Fill(new Rect(inside.x+inside.width*i/3f,inside.y,scale,inside.height),new Color(.15f,.025f,.02f,.6f));
 }
 public static void DrawPlayer(float value){Ensure();Draw(PlayerRect,value,true);Tint(new Rect(30*Scale,3*Scale,48*Scale,72*Scale),sun,Color.white);}
}