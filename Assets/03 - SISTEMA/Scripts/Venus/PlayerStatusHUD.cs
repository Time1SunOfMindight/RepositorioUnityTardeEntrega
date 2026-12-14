using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
public sealed class PlayerStatusHUD : MonoBehaviour {
 public static PlayerStatusHUD Instance {get;private set;}
 public float MaxHealth=100,MaxPatience=100;
 public float Health {get;private set;}=100;
 public float Patience {get;private set;}=100;
 Image life,patience;RectTransform lifeEdge,patienceEdge;Text lifeValue,patienceValue;GameObject canvasRoot;Terra2Combat combat;float next;Sprite redSprite,goldSprite;Texture2D redTexture,goldTexture;
 static Sprite sunSprite;
 internal static Sprite SunIcon => sunSprite ? sunSprite : (sunSprite = CreateSunSprite());
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Create(){var g=new GameObject("Vida e paciencia do jogador");DontDestroyOnLoad(g);g.AddComponent<PlayerStatusHUD>();}
 PlayerDamageFeedback damageFeedback;
 RectTransform barRoot;

 void Awake()
 {
     Instance = this;
     Build();
     damageFeedback = gameObject.AddComponent<PlayerDamageFeedback>();
     damageFeedback.Build(canvasRoot.transform);
     PlayerStatusSignals.Hit += PulseDamage;
 }
 public void TakeDamage(float amount)
 {
     float previousHealth = Health;
     Health = Mathf.Clamp(Health - Mathf.Max(0, amount), 0, MaxHealth);
     if (Health < previousHealth) PulseDamage();
 }

 public void PulseDamage() => damageFeedback.Pulse();
 public void Heal(float amount){Health=Mathf.Clamp(Health+Mathf.Max(0,amount),0,MaxHealth);}
 public void SpendPatience(float amount){Patience=Mathf.Clamp(Patience-Mathf.Max(0,amount),0,MaxPatience);}
 public void RestorePatience(float amount){Patience=Mathf.Clamp(Patience+Mathf.Max(0,amount),0,MaxPatience);}
 public void ResetValues(){Health=MaxHealth;Patience=MaxPatience;damageFeedback.ResetFeedback();}
 void Update()
 {
     Scene scene = SceneManager.GetActiveScene();
     var finale = scene.name == "Level Boss" ? FinalEclipse.Current : null;
     bool show = scene.IsValid() && (scene.name != "Level Boss" || (finale && finale.CanRead)) && scene.name != "Loading" && !CampaignProgress26.IsLobby(scene.name)
         && !string.Equals(scene.name, "menu", System.StringComparison.OrdinalIgnoreCase);
     canvasRoot.SetActive(show);
     bool jupiter = scene.name is "FaseJupiter" or "Jupiter_Arena";
     // GuardianEncounterVitality draws the live player health in the Mars arena.
     barRoot.gameObject.SetActive(scene.name != "FaseMarte" && (!jupiter || !CampaignFlow26.DialogueOpen));
     var bounds = ((RectTransform)canvasRoot.transform).rect;
     barRoot.anchoredPosition = jupiter ? new Vector2(bounds.width * .06f, -bounds.height * .06f) : Vector2.zero;
     if (!show)
     {
         damageFeedback.ResetFeedback();
         return;
     }

     if (Time.unscaledTime >= next || (combat && combat.gameObject.scene != scene))
     {
         next = Time.unscaledTime + .5f;
         combat = Object.FindAnyObjectByType<Terra2Combat>();
     }

     float hp = finale ? finale.HealthFraction : combat && combat.gameObject.scene == scene ? Mathf.Clamp01(combat.health / 3f) : Mathf.Clamp01(Health / MaxHealth);
     SetBar(life, lifeEdge, lifeValue, hp);
     if(patience) SetBar(patience, patienceEdge, patienceValue, Mathf.Clamp01(Patience / MaxPatience));
     damageFeedback.ShowHealth(hp, !finale && combat && combat.gameObject.scene == scene);
 }
 static void SetBar(Image image,RectTransform edge,Text value,float fill){image.fillAmount=fill;edge.anchoredPosition=new Vector2(3+fill*330,0);edge.gameObject.SetActive(fill>.01f);value.text=Mathf.RoundToInt(fill*100)+"%";}
 GameObject UI(string name,Transform parent){var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);return g;}
 RectTransform Rect(GameObject g,Vector2 pos,Vector2 size){var r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=pos;r.sizeDelta=size;return r;}
 Image Image(string name,Transform parent,Vector2 pos,Vector2 size,Color color){var g=UI(name,parent);Rect(g,pos,size);var image=g.AddComponent<Image>();image.color=color;image.raycastTarget=false;return image;}
 Text Label(string text,Transform parent,Vector2 pos,Vector2 size){var g=UI(text,parent);Rect(g,pos,size);var t=g.AddComponent<Text>();t.font=GameTypography.Subtitle ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.text=text;t.color=new Color(.94f,.93f,.87f);t.fontSize=15;t.raycastTarget=false;var s=g.AddComponent<Shadow>();s.effectColor=new Color(0,0,0,.9f);s.effectDistance=new Vector2(1,-1);return t;}
 Sprite Gradient(bool gold){var t=new Texture2D(8,32,TextureFormat.RGBA32,false);t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Bilinear;for(int y=0;y<32;y++){float n=y/31f;Color baseColor=gold?new Color(.78f,.75f,.12f):new Color(.98f,.72f,.035f);Color c=Color.Lerp(baseColor*.55f,baseColor,n);if(n>.67f)c=Color.Lerp(c,gold?new Color(1,1,.62f):new Color(1,.97f,.5f),(n-.67f)*1.4f);for(int x=0;x<8;x++)t.SetPixel(x,y,c);}t.Apply();var sprite=Sprite.Create(t,new UnityEngine.Rect(0,0,8,32),new Vector2(.5f,.5f),100);if(gold)goldTexture=t;else redTexture=t;return sprite;}
 static Sprite CreateSunSprite(){var sunTexture=new Texture2D(128,128,TextureFormat.RGBA32,false);sunTexture.filterMode=FilterMode.Bilinear;for(int y=0;y<128;y++)for(int x=0;x<128;x++){Vector2 p=new Vector2((x-63.5f)/128f,(y-63.5f)/128f);float r=p.magnitude,a=Mathf.Atan2(p.y,p.x);float sector=Mathf.PI/4;int index=Mathf.RoundToInt(a/sector);float difference=Mathf.Abs(Mathf.DeltaAngle(a*Mathf.Rad2Deg,index*45))*Mathf.Deg2Rad;float ray=Mathf.Lerp(.245f,index%2==0?.49f:.39f,Mathf.Clamp01(1-difference/.18f));Color c=Color.clear;if(r<ray){float shade=(p.y+.5f);c=Color.Lerp(new Color(.75f,.39f,.005f),new Color(1,.94f,.38f),shade);if(r<.24f){c=r>.215f?new Color(.8f,.5f,.02f):Color.Lerp(new Color(.98f,.58f,.005f),new Color(1,.86f,.12f),shade);if(Vector2.Distance(p,new Vector2(-.065f,.075f))<.033f)c=new Color(1,1,.7f);}}sunTexture.SetPixel(x,y,c);}sunTexture.Apply();return Sprite.Create(sunTexture,new UnityEngine.Rect(0,0,128,128),new Vector2(.5f,.5f),100);}
 void Build(){canvasRoot=UI("Barras - vida e paciencia",transform);var canvas=canvasRoot.AddComponent<Canvas>();canvas.pixelPerfect=true;canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=45;var scaler=canvasRoot.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;barRoot=(RectTransform)UI("Indicadores do jogador",canvasRoot.transform).transform;barRoot.anchorMin=Vector2.zero;barRoot.anchorMax=Vector2.one;barRoot.offsetMin=barRoot.offsetMax=Vector2.zero;redSprite=Gradient(false);goldSprite=Gradient(true);Bar("VIDA",new Vector2(65,-30),false,out life,out lifeEdge,out lifeValue);var sun=UI("Sol dourado - paciencia",barRoot);Rect(sun,new Vector2(17,-9),new Vector2(60,60));var sunImage=sun.AddComponent<Image>();sunImage.sprite=SunIcon;sunImage.raycastTarget=false;}
 void Bar(string title,Vector2 pos,bool gold,out Image fill,out RectTransform edge,out Text value){var outer=Image(title+" - moldura",barRoot,pos+new Vector2(-3,3),new Vector2(342,25),gold?new Color(.8f,.62f,.025f):new Color(.36f,.23f,.018f));Image("Fundo escuro",outer.transform,new Vector2(3,-3),new Vector2(336,19),new Color(.012f,.012f,.013f));fill=Image("Preenchimento",outer.transform,new Vector2(5,-5),new Vector2(332,15),Color.white);fill.sprite=gold?goldSprite:redSprite;fill.type=UnityEngine.UI.Image.Type.Filled;fill.fillMethod=UnityEngine.UI.Image.FillMethod.Horizontal;fill.fillOrigin=0;fill.fillAmount=1;var tip=Image("Brilho de nivel",outer.transform,new Vector2(333,-5),new Vector2(2,15),gold?new Color(1,1,.7f,.7f):new Color(1,.96f,.45f,.8f));edge=tip.rectTransform;edge.pivot=new Vector2(0,.5f);edge.anchorMin=edge.anchorMax=new Vector2(0,.5f);Label(title,barRoot,pos+new Vector2(0,27),new Vector2(220,20));value=Label("100%",barRoot,pos+new Vector2(264,27),new Vector2(72,20));value.alignment=TextAnchor.UpperRight;}
 static void Dispose(UnityEngine.Object obj){if(!obj)return;if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);} void OnDestroy(){PlayerStatusSignals.Hit -= PulseDamage;if(Instance==this)Instance=null;Dispose(redSprite);Dispose(goldSprite);Dispose(redTexture);Dispose(goldTexture);}
}







