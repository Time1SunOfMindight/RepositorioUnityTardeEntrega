using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Scene-local finale. No campaign progress is written until the epilogue.
[DefaultExecutionOrder(16000)]
public sealed partial class FinalEclipse : MonoBehaviour
{
    enum Act { Arrival, Introduction, Instructions, Combat, Defeat, Charge, Collision, Accord, Epilogue, End }
    Act act;
    public static FinalEclipse Current {get;private set;}
    bool Interactive => act==Act.Arrival || (act==Act.Combat && revelation<=0);
    public bool CanRead => started && Interactive;
    internal float HealthFraction => Mathf.Clamp01(health/100f);
    bool panelOpen, advanceRequested;
    string displayedText;
    Vector2Int panelSize;
    void AdvancePanel(int option){
        if(!Paused)advanceRequested=true;
    }
    void ClosePanel(){
        if(!panelOpen)return;
        if(CampaignFlow26.Instance)CampaignFlow26.Instance.HideFinalPanel();
        panelOpen=false;
        advanceRequested=false;
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
    }
    void RefreshPanel(){
        var ui=CampaignFlow26.Instance;
        if(!ui)return;
        if(Paused || string.IsNullOrEmpty(subtitle)){
            if(panelOpen){ui.HideFinalPanel();panelOpen=false;advanceRequested=false;}
            return;
        }
        var size=new Vector2Int(Screen.width,Screen.height);
        if(panelOpen && displayedText==subtitle && panelSize==size)return;
        string action=act switch {
            Act.Instructions => "Começar  [Enter]",
            Act.Epilogue => "Concluir  [Enter]",
            Act.Charge => "",
            _ => "Avançar  [Enter]"
        };
        ui.ShowFinalPanel(speaker,subtitle,action,AdvancePanel);
        panelOpen=true;displayedText=subtitle;panelSize=size;
        Cursor.lockState=action.Length>0?CursorLockMode.None:CursorLockMode.Locked;
        Cursor.visible=action.Length>0;
    }
    const float EncounterDistance = 11f;
    StarterAssets.ThirdPersonController movement;
    SimpleFollowCamera follow;
    Terra2Dodge dodge;
    bool Paused => Time.timeScale<=0 || VenusKeyInventoryHUD.BlocksGameplay;
    const string Path = "FinalEclipse/";
    const float Radius=12f;
    static readonly Vector3 Up=Vector3.up, Front=Vector3.forward, Side=Vector3.right;
    static readonly Color Gold=new Color(1,.64f,.16f), Ice=new Color(.48f,.87f,1), Violet=new Color(.65f,.36f,1), Rose=new Color(1,.24f,.42f);
    Transform sol, voidLord, luna, corona, lunarHalo, stars, worlds;
    Transform leftOrb,rightOrb,heart;
    Animator anim;
    CharacterController motor;
    Camera view;
    Light sunLight, moonLight, eclipseLight, fill;
    Transform upper,forearm,hand,otherArm,otherForearm,otherHand;
    LineRenderer playerRing;
    LineRenderer drain, boundary, pulse, warning, wave, solarRay, shadowRay;
    [SerializeField] AudioClip epilogueMusic;
    AudioSource voice,music,sfx;
    AudioClip[] lines;
    AudioClip hit,dash,burst,boom;
    readonly List<UnityEngine.Object> owned=new();
    readonly List<LineRenderer> paths=new();
    readonly List<Transform> planets=new();
    readonly List<Transform> motes=new();
    readonly Dictionary<Color,Material> palette=new();
    readonly Dictionary<Color,Material> glowing=new();
    Shader lit, unlit;
    float clock,elapsed,health=100,power=100,moonEnergy=100,hitGrace,shotTimer,dashTimer,dashing,patternTime,patternLength,flash,hurt,voiceTime,voiceLength,volumeTarget;
    float revelation;
    float enemyScale=1;
    int turn=-1,pattern=-1,round,stage;
    bool struck,started,wasMoving;
    Vector3 aim,bossSpot,moonSpot,focus,eye,shotOrigin;
    string subtitle="",speaker="";
    readonly RaycastHit[] floorHits=new RaycastHit[36];
    float Floor(Vector3 p){
        float highest=-100;
        int count=Physics.RaycastNonAlloc(new Vector3(p.x,6.2f,p.z),Vector3.down,floorHits,8f,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++){
            var h=floorHits[i];
            if(h.collider is MeshCollider && h.normal.y>.55f && h.point.y<4.7f)highest=Mathf.Max(highest,h.point.y);
        }
        return highest < 1 ? 3.38f : highest;
    }
    Vector3 Ground(float x,float z){var p=new Vector3(x,0,z);p.y=Floor(p)+.06f;return p;}
    static float Horizontal(Vector3 a,Vector3 b){a.y=b.y=0;return Vector3.Distance(a,b);}
    static float Ease(float t)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(t));
    static Color Bright(Color c,float v)=>new Color(c.r*v,c.g*v,c.b*v,1);
    T Own<T>(T obj) where T:UnityEngine.Object {owned.Add(obj);return obj;}
    void OnDestroy(){
        if(Current==this){ClosePanel();Current=null;}
        foreach(var item in owned)if(item){if(Application.isPlaying)Destroy(item);else DestroyImmediate(item);}
    }
    void Start(){
        var player=GetComponentInChildren<StarterAssets.ThirdPersonController>();
        if(!player)player=FindAnyObjectByType<StarterAssets.ThirdPersonController>();
        view=Camera.main;
        if(!player||!view){Debug.LogError("Final: Sol ou câmera ausente.");enabled=false;return;}
        sol=player.transform;
        motor=player.GetComponent<CharacterController>();
        anim=player.GetComponentInChildren<Animator>();
        if(anim){
            anim.applyRootMotion=false;
            if(anim.isHuman){
                upper=anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
                forearm=anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
                hand=anim.GetBoneTransform(HumanBodyBones.RightHand);
                otherArm=anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                otherForearm=anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                otherHand=anim.GetBoneTransform(HumanBodyBones.LeftHand);
            }
        }
        movement=player;
        dodge=player.GetComponent<Terra2Dodge>();
        follow=view.GetComponent<SimpleFollowCamera>();
        if(follow)follow.target=sol;
        if(motor)motor.stepOffset=Mathf.Min(motor.height*.45f,Mathf.Max(motor.stepOffset,.46f));
        view.clearFlags=CameraClearFlags.SolidColor;
        view.backgroundColor=new Color(.06f,.038f,.13f);
        view.nearClipPlane=.045f;view.farClipPlane=Mathf.Max(250,view.farClipPlane);
        lit=Shader.Find("Universal Render Pipeline/Lit");
        unlit=Shader.Find("Universal Render Pipeline/Unlit");
        if(!unlit)unlit=Shader.Find("Sprites/Default");
        if(!lit)lit=unlit;
        CreateStage();
        SetupAudio();
        Warp(Ground(0,16));sol.rotation=Quaternion.LookRotation(-Front);
        Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
        Change(Act.Arrival);
        Current=this;started=true;
    }
    Vector3 standingSpot;
    bool standing;
    void StandStill(){
        movement.ResetInteractionLocomotion();
        if(anim && anim.isActiveAndEnabled){
            anim.applyRootMotion=false;
            anim.speed=1f;
            anim.SetBool("Jump",false);
            anim.SetBool("FreeFall",false);
            anim.SetBool("Grounded",true);
            anim.SetFloat("Speed",0f);
            anim.SetFloat("MotionSpeed",1f);
            int idle=Animator.StringToHash("Base Layer.Idle Walk Run Blend");
            if(anim.HasState(0,idle))anim.Play(idle,0,0f);
            anim.Update(0f);
        }
        standingSpot=Ground(0,6);
        Warp(standingSpot);
        if(motor && motor.enabled){
            Physics.SyncTransforms();
            standingSpot.y+=Floor(standingSpot)-motor.bounds.min.y+.012f;
            Warp(standingSpot);
        }
        standing=true;
        sol.rotation=Quaternion.LookRotation(-Front);
    }
    void Warp(Vector3 p){
        if(motor)motor.enabled=false;
        sol.position=p;
        if(motor)motor.enabled=true;

    }
    Transform Node(string label,Transform parent=null){
        var obj=new GameObject(label);obj.transform.SetParent(parent?parent:transform,false);return obj.transform;
    }
    Material Paint(Color c,bool glow=false){
        var dict=glow?glowing:palette;
        if(dict.TryGetValue(c,out var mat))return mat;
        mat=Own(new Material(glow?unlit:lit));
        mat.color=c;
        if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",c);
        if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",.38f);
        dict[c]=mat;return mat;
    }
    Transform Orb(string name,Transform parent,Color c,float size,bool glow=true){
        var o=GameObject.CreatePrimitive(PrimitiveType.Sphere);o.name=name;
        var collider=o.GetComponent<Collider>();collider.enabled=false;if(Application.isPlaying)Destroy(collider);else DestroyImmediate(collider);
        o.transform.SetParent(parent,false);o.transform.localScale=Vector3.one*size;
        o.GetComponent<Renderer>().sharedMaterial=Paint(c,glow);
        return o.transform;
    }
    LineRenderer Line(string name,Color c,float thickness,Transform parent=null){
        var r=Node(name,parent).gameObject.AddComponent<LineRenderer>();
        r.useWorldSpace=false;r.sharedMaterial=Paint(c,true);r.widthMultiplier=thickness;
        r.numCapVertices=4;r.numCornerVertices=3;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        r.positionCount=0;return r;
    }
    static void Segment(LineRenderer r,Vector3 a,Vector3 b){
        r.useWorldSpace=true;r.positionCount=2;r.SetPosition(0,a);r.SetPosition(1,b);
    }
    static void Circle(LineRenderer r,float radius,int count=96){
        r.loop=true;r.positionCount=count;
        for(int k=0;k<count;k++){
            float a=k*2*Mathf.PI/count;
            r.SetPosition(k,new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));
        }
    }
    LineRenderer Ring(string name,Transform parent,Color c,float radius,float width,Vector3 euler){
        var l=Line(name,c,width,parent);Circle(l,radius);l.transform.localEulerAngles=euler;return l;
    }
    Light Lamp(string name,Color c,float range){
        var l=Node(name).gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=c;l.range=range;l.shadows=LightShadows.None;return l;
    }
    Transform Character(string file,float height){
        var root=Node(file);
        var model=Instantiate(Resources.Load<GameObject>(Path+file),root,false);
        foreach(var cam in model.GetComponentsInChildren<Camera>(true))cam.enabled=false;
        foreach(var l in model.GetComponentsInChildren<Light>(true))l.enabled=false;
        foreach(var a in model.GetComponentsInChildren<Animator>(true))a.enabled=false;
        var parts=model.GetComponentsInChildren<MeshRenderer>(true);
        var bounds=parts[0].bounds;
        foreach(var r in parts){
            bounds.Encapsulate(r.bounds);
            Color c;
            string n=r.name;
            if(file=="Eclipse")c=n=="polySurface95"?new Color(.39f,.14f,.49f):new Color(.15f,.095f,.24f);
            else if(n=="roupa")c=new Color(.45f,.57f,.83f);
            else if(n=="polySurface3498"||n=="polySurface3497")c=new Color(.60f,.36f,.24f);
            else if(n=="polySurface3288")c=new Color(.21f,.20f,.49f);
            else if(n=="polySurface159"||n=="polySurface167")c=Ice;
            else c=new Color(.96f,.83f,.51f);
            var mats=r.sharedMaterials;for(int i=0;i<mats.Length;i++)mats[i]=Paint(c);
            r.sharedMaterials=mats;
        }
        float fit=height/bounds.size.y;
        model.transform.localScale*=fit;
        model.transform.localPosition-=(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)-root.position)*fit;
        return root;
    }
    void CreateStage(){
        bossSpot=Ground(0,0);moonSpot=Ground(-5,-2)+Up*2.4f;
        voidLord=Character("Eclipse",3.65f);luna=Character("Lua",2.1f);
        voidLord.position=bossSpot;luna.position=moonSpot;
        corona=Node("Horizonte de eventos",voidLord);corona.localPosition=Up*2.15f-Front*.64f;
        Ring("Anel violeta",corona,Bright(Violet,1.8f),2.32f,.07f,new Vector3(84,0,0));
        Ring("Arco exterior",corona,Violet,2.46f,.019f,new Vector3(84,0,0));
        Ring("Disco de acreção",corona,Bright(Rose,1.5f),2.56f,.043f,new Vector3(12,0,18));
        Orb("Sombra",corona,new Color(.012f,.007f,.029f),4.52f).localScale=new Vector3(4.52f,4.52f,.11f);
        for(int i=0;i<34;i++){
            float a=2*Mathf.PI*i/34;
            var m=Orb("Fragmento",corona,i%4==0?Rose:Violet,i%4==0?.066f:.03f);
            m.localPosition=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*(2.6f+.14f*Mathf.Sin(i*7));
        }
        lunarHalo=Node("Halo da Lua",luna);lunarHalo.localPosition=Up*1.22f-Front*.35f;
        Ring("Luz lunar",lunarHalo,Ice,1.44f,.028f,new Vector3(90,0,0));
        Ring("Órbita lunar",lunarHalo,Ice,1.62f,.014f,new Vector3(63,0,29));
        sunLight=Lamp("Luz solar",Gold,7);moonLight=Lamp("Luz lunar",Ice,8);eclipseLight=Lamp("Penumbra",Violet,10);
        fill=Node("Luar").gameObject.AddComponent<Light>();fill.type=LightType.Directional;
        fill.color=new Color(.78f,.82f,1);fill.intensity=1.05f;
        fill.transform.rotation=Quaternion.Euler(48,151,0);
        playerRing=Ring("Sinal do Sol",transform,Bright(Gold,1.55f),.71f,.065f,Vector3.zero);
        drain=Line("Energia da Lua",Ice,.04f);
        for(int i=0;i<12;i++)motes.Add(Orb("Gota de luz",transform,Ice,.10f));
        boundary=Line("Limite orbital",Violet,.045f);
        warning=Line("Área de colapso",Rose,.105f);wave=Line("Onda gravitacional",Violet,.18f);
        pulse=Line("Pulso solar",Bright(Gold,2),.12f);
        solarRay=Line("Energia solar",Bright(Gold,3),.3f);shadowRay=Line("Energia do eclipse",Bright(Violet,2),.32f);
        leftOrb=Orb("Sol nascente",transform,Bright(Gold,2),1);
        rightOrb=Orb("Eclipse",transform,Violet,1);
        heart=Orb("Convergência",transform,Color.white,1);
        stars=Node("Firmamento");
        Starfield();
        worlds=Node("Reinos");worlds.position=bossSpot+Up*3;
        Color[] colors={new Color(.65f,.55f,.47f),Gold,Ice,Rose,new Color(1,.63f,.44f),new Color(.94f,.86f,.59f),new Color(.45f,1,.82f),new Color(.27f,.44f,1)};
        for(int i=0;i<8;i++){
            var p=Orb("Reino "+(i+1),worlds,colors[i],i==4?1.05f:.55f,false);
            planets.Add(p);
            if(i==5)Ring("Anéis",p,Gold,1.1f,.065f,new Vector3(18,0,20));
            paths.Add(Ring("Órbita",worlds,colors[i]*.52f,5+i*.72f,.016f,new Vector3(8+i*3,0,9-i*3)));
        }
        GroundRing(boundary,bossSpot,Radius);
    }
    void Starfield(){
        var rng=new System.Random(28);
        var verts=new Vector3[4800];var tris=new int[7200];
        for(int i=0;i<1200;i++){
            float a=(float)rng.NextDouble()*6.283f,b=(float)rng.NextDouble()*1.58f-.25f;
            var normal=new Vector3(Mathf.Cos(a)*Mathf.Cos(b),Mathf.Sin(b),Mathf.Sin(a)*Mathf.Cos(b));
            Vector3 p=normal*120;float size=.052f+.18f*Mathf.Pow((float)rng.NextDouble(),4);
            Vector3 x=Vector3.Cross(Up,normal).normalized*size,y=Vector3.Cross(normal,x);
            int j=i*4,k=i*6;verts[j]=p-x;verts[j+1]=p+y;verts[j+2]=p+x;verts[j+3]=p-y;
            tris[k]=j;tris[k+1]=j+1;tris[k+2]=j+2;tris[k+3]=j;tris[k+4]=j+2;tris[k+5]=j+3;
        }
        var mesh=Own(new Mesh());mesh.vertices=verts;mesh.triangles=tris;mesh.RecalculateBounds();
        stars.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        stars.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Paint(new Color(.78f,.82f,1),true);
    }
    void GroundRing(LineRenderer ring,Vector3 center,float radius){
        ring.positionCount=80;ring.loop=true;ring.useWorldSpace=true;
        for(int j=0;j<80;j++){
            float a=j*2*Mathf.PI/80;
            ring.SetPosition(j,Ground(center.x+radius*Mathf.Cos(a),center.z+radius*Mathf.Sin(a))+Up*.07f);
        }
    }

    AudioSource Channel(bool track){
        var channel=gameObject.AddComponent<AudioSource>();channel.playOnAwake=false;channel.spatialBlend=0;
        if(track)GamePreferences.RouteSoundtrack(channel);else GamePreferences.RouteEffects(channel);
        return channel;
    }
    AudioClip Tone(string id,float seconds,float from,float to){
        int n=(int)(seconds*22050);var samples=new float[n];float phase=0;
        for(int i=0;i<n;i++){
            float t=i/(float)n;
            phase+=Mathf.Lerp(from,to,t)*2*Mathf.PI/22050;
            samples[i]=(.62f*Mathf.Sin(phase)+.24f*Mathf.Sin(phase*2.01f)+.13f*Mathf.Sin(phase*3.98f))*Mathf.Min(t*32,1)*(1-t)*(1-t);
        }
        var clip=Own(AudioClip.Create(id,n,1,22050,false));clip.SetData(samples,0);return clip;
    }
    void SetupAudio(){
        music=Channel(true);voice=Channel(false);sfx=Channel(false);
        voice.priority=10;music.priority=20;music.volume=.40f;
        lines=Enumerable.Range(1,13).Select(i=>Resources.Load<AudioClip>(Path+"Voz"+i)).ToArray();
        hit=Tone("Pulso",.32f,740,180);dash=Tone("Passagem",.26f,160,630);
        burst=Tone("Gravidade",.9f,135,37);boom=Tone("Choque",2,218,28);
        music.clip=Resources.Load<AudioClip>(Path+"Equilibrio");music.loop=true;if(Application.isPlaying)music.Play();
    }
    static readonly string[] Script={
        "Finalmente! Que prazer encontrá-lo frente a frente!",
        "Quem você pensa que é? Como pôde ter causado todo esse caos?",
        "Grande hipócrita! Por acaso já pensou em toda a destruição que seus antepassados causaram? Fomos expulsos e tratados como se nem sequer existíssemos!",
        "E o que você estava pensando? Por onde passa, só causa dor e destruição! Você não deveria ter sido expulso, mas sim eliminado!",
        "NÃO! SOL, NÃO O DESTRUA!",
        "Espere! Não pode ser!",
        "Nós estamos conectados! Isso significa que, se eu for eliminado, tudo será destruído. Você é a única exceção, pois é um ser independente de todos nós. Na verdade, é você quem nos mantém vivos!",
        "Isso significa que não posso construir meu próprio reinado? Nada seria capaz de suportar a minha existência?",
        "Isso não significa que você não tenha seu próprio papel. Quero lhe pedir perdão em nome dos meus antepassados por tudo o que fizeram contra você. Sem dúvida, você é mais poderoso e importante do que todos nós juntos.",
        "Então, isso significa que, durante todo esse tempo, eu também fazia parte do universo? Apenas de uma maneira diferente?",
        "Certamente! Agora você pode fazer sua escolha: poupar nossas vidas e continuar exercendo seu papel no universo ou destruir tudo ao seu redor e permanecer sozinho em meio ao vazio.",
        "Eu escolho fazer a minha parte e garantir que todos possam continuar vivendo. Saber que precisam de mim já é o suficiente."
    };
    static readonly string[] Epilogue={
        "Naquele momento, todos compreenderam que cada um possuía um papel essencial na existência do universo.",
        "O Buraco Negro finalmente reconheceu o verdadeiro valor de sua importância e percebeu que seu lugar sempre esteve ali.",
        "Assim, todos os reinos estabeleceram um novo acordo, comprometendo-se a viver em harmonia e respeito mútuo.",
        "Por fim, o Sol conseguiu resgatar sua amada Lua e retornou ao seu posto, utilizando sua energia para revitalizar e reconstruir os reinos.",
        "Dessa forma, o universo recuperou seu equilíbrio, e todos puderam compreender que cada existência, independentemente de suas diferenças, possui um papel indispensável."
    };
    static readonly string[] Voices={"BURACO NEGRO","SOL","BURACO NEGRO","SOL","LUA","BURACO NEGRO","SOL","BURACO NEGRO","SOL","BURACO NEGRO","LUA","BURACO NEGRO"};
    void Say(int index){
        turn=index;voiceTime=0;voice.Stop();voice.clip=lines[index];
        voiceLength=voice.clip?voice.clip.length+.12f:index==12?41.4f:Mathf.Max(2,Script[index].Length/14f);
        if(voice.clip&&Application.isPlaying)voice.Play();
        speaker=index==12?"":Voices[index];subtitle=index==12?"":Script[index];
    }
    void Change(Act next){
        ClosePanel();act=next;clock=0;turn=-1;voice.Stop();speaker=subtitle="";
        bool duel=act==Act.Combat;
        playerRing.enabled=duel||act==Act.Arrival;
        voidLord.gameObject.SetActive(true);luna.gameObject.SetActive(true);
        worlds.gameObject.SetActive(act==Act.Epilogue||act==Act.End);
        boundary.enabled=duel||act==Act.Arrival;
        warning.enabled=wave.enabled=pulse.enabled=false;
        solarRay.enabled=shadowRay.enabled=act==Act.Charge;
        rightOrb.gameObject.SetActive(solarRay.enabled);leftOrb.gameObject.SetActive(solarRay.enabled);
        heart.gameObject.SetActive(act==Act.Collision);
        volumeTarget=duel||act==Act.Arrival?.40f:.16f;
        SetControls(duel||act==Act.Arrival);
        switch(act){
            case Act.Introduction:
                Warp(Ground(0,6));sol.rotation=Quaternion.LookRotation(-Front);
                sfx.PlayOneShot(burst,.75f);Say(0);break;
            case Act.Instructions:
                speaker="COMO ENFRENTAR O BURACO NEGRO";
                subtitle="<color=#FFDB94>Atacar</color>   Segure F ou o botão esquerdo do mouse para lançar pulsos solares. A mira é automática.\n\n"+
                    "<color=#FFDB94>Mover</color>   Use WASD para sair dos círculos e das faixas no chão. Mova o mouse para girar a câmera e aperte Espaço para pular.\n\n"+
                    "<color=#FFDB94>Esquivar</color>   Pule sobre a onda violeta ou a faixa com Espaço. Para esquivar, use Q ou o botão direito do mouse.";
                break;
            case Act.Combat:
                standing=false;
                if(Application.isPlaying && !viewsStarted)StartCoroutine(PrepareViews());
                Warp(Ground(0,5.8f));sol.rotation=Quaternion.LookRotation(-Front);
                revelation=0;health=power=moonEnergy=100;dashTimer=dashing=shotTimer=hurt=0;hitGrace=1;
                round=stage=0;pattern=-1;patternTime=0;patternLength=1.5f;break;
            case Act.Defeat:
                sfx.PlayOneShot(boom,.6f);break;
            case Act.Charge:
                if(Application.isPlaying && !viewsStarted)StartCoroutine(PrepareViews());
                flash=.9f;StandStill();
                sfx.PlayOneShot(burst,.55f);break;
            case Act.Collision:
                flash=1;sfx.PlayOneShot(boom,.92f);
                volumeTarget=.085f;break;
            case Act.Accord: volumeTarget=.09f;Say(5);break;
            case Act.Epilogue:
                volumeTarget=.24f;
                if(epilogueMusic && Application.isPlaying){
                    music.Stop();
                    music.clip=epilogueMusic;
                    music.volume=volumeTarget;
                    music.Play();
                }
                Say(12);break;
            case Act.End:
                PlayerPrefs.SetInt("SunOfMidnight.FinalConcluido",1);PlayerPrefs.Save();
                Cursor.lockState=CursorLockMode.None;Cursor.visible=true;volumeTarget=.5f;break;
        }
    }
    void SetControls(bool live){
        // The same movement, jump and camera components as in the lobby own gameplay.
        if(dodge)dodge.enabled=live;
        if(!live)movement.ResetInteractionLocomotion();
        movement.enabled=live;
        if(follow){
            follow.enabled=live;
            if(live){
                follow.thirdPersonOffset=act==Act.Combat?new Vector3(0,3.1f,-7.2f):new Vector3(0,2f,-4.8f);
                view.fieldOfView=60f;
            }else if(follow.currentMode==SimpleFollowCamera.CameraMode.FirstPerson){
                follow.currentMode=SimpleFollowCamera.CameraMode.ThirdPerson;
                foreach(var r in sol.GetComponentsInChildren<Renderer>())r.forceRenderingOff=false;
            }
        }
    }
    void ArenaBounds(){
        if(sol.position.y<1){Warp(Ground(0,act==Act.Combat?5.8f:16));return;}
        if(act!=Act.Combat)return;
        var p=sol.position;
        Vector3 radial=new Vector3(p.x,0,p.z);
        float distance=radial.magnitude;
        if(distance>Radius || distance<2.15f){
            var limit=(distance<.001f?Front:radial.normalized)*Mathf.Clamp(distance,2.15f,Radius);
            if(motor&&motor.enabled)motor.Move(limit-radial);
        }
    }
    float previousWaveGap;
    void BeginPattern(){
        pattern=stage==0?round%2:round%3;round++;
        aim=sol.position;patternTime=0;struck=false;
        patternLength=pattern==1?2.85f-.2f*stage:2.25f-.26f*stage;
        warning.enabled=true;wave.enabled=false;warning.widthMultiplier=.11f;
        warning.sharedMaterial=Paint(Rose,true);
        if(pattern==0)GroundRing(warning,aim,2.35f+.18f*stage);
        if(pattern==1){
            previousWaveGap=Horizontal(sol.position,bossSpot)-1.5f;
            GroundRing(warning,bossSpot,2.1f);
        }
        if(pattern==2){
            warning.loop=false;warning.positionCount=2;
            var d=Vector3.ProjectOnPlane(aim-bossSpot,Up).normalized;
            Segment(warning,bossSpot+Up*.45f-d*Radius,bossSpot+Up*.45f+d*Radius);
        }
    }
    bool ClearedLowAttack(){
        if(!motor || !motor.enabled || motor.isGrounded)return false;
        // Use the feet after movement, not the character pivot or the jump key.
        float clearance=motor.bounds.min.y-Floor(sol.position);
        return clearance >= (pattern==1 ? .18f : .40f);
    }
    void Damage(){
        if((pattern==1 || pattern==2) && ClearedLowAttack())return;
        if(hitGrace>0||(dodge&&dodge.IsInvulnerable))return;
        hurt=1;hitGrace=.82f;health=Mathf.Max(0,health-16-2*stage);
        sfx.PlayOneShot(burst,.68f);
        if(health<=0)Change(Act.Defeat);
    }
    void Battle(float dt){
        if(revelation>0){
            revelation=Mathf.Max(0,revelation-dt);
            if(revelation==0){SetControls(true);hitGrace=1.15f;pattern=-1;patternTime=0;patternLength=.75f;}
            return;
        }
        shotTimer-=dt;hitGrace-=dt;
        ArenaBounds();
        dashTimer=dodge?dodge.CooldownRemaining:0;
        float wasDashing=dashing;
        dashing=dodge&&dodge.IsDodging?.23f:0;
        if(dashing>0 && wasDashing<=0)sfx.PlayOneShot(dash,.34f);
        var pad=Gamepad.current;
        bool fire=Mouse.current?.leftButton.isPressed==true||Keyboard.current?.fKey.isPressed==true||pad?.rightTrigger.isPressed==true;
        ResolveBattle(dt,fire);
    }
    void ResolveBattle(float dt,bool fire){
        if(fire&&shotTimer<=0&&dashing<=0){
            shotOrigin=sol.position+Up*1.32f+sol.forward*.54f;shotTimer=.57f;
            float amount=stage switch{0=>3.2f,1=>2.7f,_=>2.25f};
            power=Mathf.Max(0,power-amount);sfx.PlayOneShot(hit,.28f);
            int next=power<=33?2:power<=68?1:0;
            if(next!=stage){
                stage=next;flash=.26f;sfx.PlayOneShot(boom,.58f);
                if(stage==1){
                    SetControls(false);revelation=3.4f;moonEnergy=88;shotTimer=dashing=dashTimer=0;
                    warning.enabled=wave.enabled=pulse.enabled=false;
                    return;
                }
            }
            if(power<=0){Change(Act.Charge);return;}
        }
        pulse.enabled=shotTimer>.31f;
        if(pulse.enabled){
            Vector3 target=voidLord.position+Up*2.1f;
            float travel=(.57f-shotTimer)/.23f;
            Segment(pulse,Vector3.Lerp(shotOrigin,target,travel-.6f),Vector3.Lerp(shotOrigin,target,travel));
            pulse.widthMultiplier=.055f+.12f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(travel));
        }
        if(stage>0)moonEnergy=Mathf.Max(6,moonEnergy-dt*(stage==1?5.4f:9));
        patternTime+=dt*(1+.2f*(1-moonEnergy/100));
        if(patternTime>=patternLength)BeginPattern();
        if(pattern<0)return;
        float u=patternTime/patternLength;
        float radius=2.35f+.18f*stage;
        if(pattern==1){
            warning.enabled=u<.3f;wave.enabled=u>=.3f;
            float distance=Mathf.Lerp(1.5f,14,(u-.3f)/.7f);
            if(wave.enabled){
                GroundRing(wave,bossSpot,distance);
                float gap=Horizontal(sol.position,bossSpot)-distance;
                // Catch a crossing even when a slow frame skips the visible ring.
                if(!struck && (Mathf.Abs(gap)<.32f || previousWaveGap*gap<=0)){
                    struck=true;
                    Damage();
                }
                previousWaveGap=gap;
            }
        }else{
            warning.enabled=u<.86f;wave.enabled=false;
            warning.widthMultiplier=pattern==2?(.1f+Ease(u/.57f)*1.65f):(.09f+Ease(u/.56f)*.22f);
            if(pattern==0&&u<.62f){wave.enabled=true;GroundRing(wave,aim,radius*(1-u/.62f));}
            if(!struck&&u>=.62f){
                struck=true;sfx.PlayOneShot(burst,.35f);warning.sharedMaterial=Paint(Bright(Rose,2),true);
                bool unsafeZone=pattern==0?Horizontal(sol.position,aim)<radius:
                    Mathf.Abs(Vector3.Dot(sol.position-bossSpot,Vector3.Cross(Up,(aim-bossSpot).normalized)))<1.08f;
                if(unsafeZone)Damage();
            }
        }
    }

    bool Skip => advanceRequested || Keyboard.current?.enterKey.wasPressedThisFrame==true || Gamepad.current?.buttonWest.wasPressedThisFrame==true;
    void Update(){
        if(!started)return;
        if(Paused){
            if(voice.isPlaying)voice.Pause();
            if(music.isPlaying)music.Pause();
            wasMoving=true;return;
        }
        if(wasMoving){voice.UnPause();music.UnPause();wasMoving=false;}
        // A direct arena load can lack the EventSystem normally provided by the campaign.
        if(panelOpen && !UnityEngine.EventSystems.EventSystem.current &&
           Mouse.current?.leftButton.wasPressedThisFrame==true && CampaignFlow26.Instance &&
           CampaignFlow26.Instance.FinalButtonContains(Mouse.current.position.ReadValue()))
            advanceRequested=true;
        float dt=Mathf.Min(.065f,Time.deltaTime);clock+=dt;elapsed+=dt;
        if(turn>=0)voiceTime+=Time.deltaTime;
        if(act==Act.Epilogue){
            if(voice.isPlaying && voice.clip)voiceTime=voice.time;
            clock=voiceTime;
        }
        flash=Mathf.Max(0,flash-1.6f*dt);hurt=Mathf.Max(0,hurt-2.1f*dt);
        music.volume=Mathf.MoveTowards(music.volume,volumeTarget,.32f*dt);
        switch(act){
            case Act.Arrival:
                ArenaBounds();
                if(Horizontal(sol.position,bossSpot)<=EncounterDistance)Change(Act.Introduction);
                break;
            case Act.Introduction:
            case Act.Accord:
                if((voiceTime>=voiceLength&&!voice.isPlaying)||(voiceTime>.32f&&Skip)){
                    if(turn==3)Change(Act.Instructions);
                    else if(turn==11)Change(Act.Epilogue);
                    else Say(turn+1);
                }
                break;
            case Act.Instructions:
                if(clock>.25f && (Skip || Gamepad.current?.buttonSouth.wasPressedThisFrame==true))Change(Act.Combat);
                break;
            case Act.Combat: Battle(dt);break;
            case Act.Defeat:
                if(clock>.45f&&(Skip||Keyboard.current?.rKey.wasPressedThisFrame==true||Gamepad.current?.buttonSouth.wasPressedThisFrame==true))Change(Act.Combat);
                break;
            case Act.Charge:
                if(clock>=1.65f&&turn<0)Say(4);
                if(turn==4&&voiceTime>=voiceLength)Change(Act.Collision);
                break;
            case Act.Collision:
                if(clock>2.5f)Change(Act.Accord);break;
            case Act.Epilogue:
                if(voiceTime>2)subtitle=Epilogue[voiceTime<7.9f?0:voiceTime<15?1:voiceTime<21?2:voiceTime<29.5f?3:4];
                if(voiceTime>=voiceLength||voiceTime>1&&Skip)Change(Act.End);
                break;
            case Act.End:
                if(clock>.5f&&(Skip||Gamepad.current?.buttonSouth.wasPressedThisFrame==true)){
                    enabled=false;SceneManager.LoadSceneAsync("menu");
                }
                break;
        }
        AnimateStage(dt);
    }
    void AnimateStage(float dt){
        var ending=act==Act.Epilogue||act==Act.End;
        float peace=ending?(act==Act.End?1:Ease(clock/33)):0;
        float reunion=act==Act.End?1:act==Act.Epilogue?Ease((clock-29.85f)/7.35f):0;
        float strength=act==Act.Combat?1-moonEnergy*.01f:act==Act.Charge?1:0;
        enemyScale=Mathf.MoveTowards(enemyScale,1+strength*.26f,dt*.32f);
        voidLord.localScale=Vector3.one*enemyScale;
        voidLord.position=bossSpot+Up*(.27f+Mathf.Sin(elapsed*2.2f)*.10f);
        var toSun=Vector3.ProjectOnPlane(sol.position-bossSpot,Up);
        if(toSun.sqrMagnitude>.01f)voidLord.rotation=Quaternion.LookRotation(toSun);
        corona.localRotation=Quaternion.Euler(0,0,elapsed*(10+strength*16));
        corona.localScale=Vector3.one*(1+.025f*Mathf.Sin(elapsed*3));
        luna.position=Vector3.Lerp(moonSpot,sol.position+Side*1.65f,reunion)+Up*(.11f*Mathf.Sin(elapsed*1.65f)-strength*1.22f)*(1-reunion);
        luna.rotation=Quaternion.Slerp(Quaternion.LookRotation(Front+Side*.42f),Quaternion.LookRotation(-Side),reunion);
        lunarHalo.localScale=Vector3.one*(1-.48f*strength);
        lunarHalo.localRotation=Quaternion.Euler(0,0,-elapsed*9);
        playerRing.transform.position=sol.position+Up*.16f;
        playerRing.transform.localScale=Vector3.one*(1f+Mathf.Max(0,dashing)*1.5f);
        stars.position=view.transform.position;
        stars.rotation=Quaternion.Euler(0,elapsed*.3f,0);
        sunLight.transform.position=sol.position+Up*2-Front*.6f;
        sunLight.intensity=5+flash*4+peace*3+(revelation>0?8f*(1-revelation/3.4f):0);
        moonLight.transform.position=luna.position+Up*2+Front;
        moonLight.intensity=3.2f*(1-.65f*strength);
        eclipseLight.transform.position=voidLord.position+Up*2.6f+voidLord.forward*2;
        eclipseLight.intensity=8+6*strength;
        var a=sol.position+Up*1.3f;
        var b=voidLord.position+Up*2.04f*enemyScale;
        var m=luna.position+Up*1.4f;
        bool absorbing=(act==Act.Combat&&stage>0)||act==Act.Charge;
        drain.enabled=absorbing;
        if(absorbing){
            Segment(drain,m,b);
            drain.widthMultiplier=.022f+.016f*Mathf.Sin(elapsed*7);
        }
        for(int i=0;i<motes.Count;i++){
            var mote=motes[i];
            mote.gameObject.SetActive(absorbing);
            if(absorbing){
                float u=(i/(float)motes.Count+elapsed*.65f)%1;
                mote.position=Vector3.Lerp(m,b,u)+new Vector3(0,Mathf.Sin(u*16),Mathf.Cos(u*16))*.23f*Mathf.Sin(u*Mathf.PI);
            }
        }
        if(act==Act.Charge){
            float charge=Ease(clock/2.85f),fly=turn==4?Ease((voiceTime-voiceLength+.52f)/.52f):0;
            Vector3 pt=(a+b)*.5f;
            leftOrb.position=Vector3.Lerp(a-Front*.88f,pt,fly);
            rightOrb.position=Vector3.Lerp(b+Front*1.24f,pt,fly);
            leftOrb.localScale=rightOrb.localScale=Vector3.one*(.12f+charge*1.5f);
            Segment(solarRay,a,leftOrb.position);Segment(shadowRay,b,rightOrb.position);
        }
        if(act==Act.Collision){
            heart.position=(a+b)*.5f;heart.localScale=Vector3.one*Mathf.Lerp(3,.04f,Ease(clock/2.5f));
        }
        if(ending){
            for(int i=0;i<planets.Count;i++){
                float t=elapsed*(.28f-i*.018f)+i*2.4f;
                float size=act==Act.End?1:Ease((clock-9-i*2)/2.8f);
                bool intimate=act==Act.Epilogue && clock>=29.5f;
                if(intimate)size=0;
                paths[i].enabled=size>0;paths[i].widthMultiplier=.02f*size;
                planets[i].localScale=Vector3.one*size*(i==4?1.28f:.72f);
                planets[i].position=paths[i].transform.TransformPoint(new Vector3(Mathf.Cos(t),0,Mathf.Sin(t))*(5+i*.72f));
            }
            view.backgroundColor=Color.Lerp(new Color(.025f,.014f,.069f),new Color(.18f,.20f,.39f),peace);
            corona.localScale=Vector3.one*(1-.32f*peace);
            sol.rotation=Quaternion.Slerp(Quaternion.LookRotation(-Front),Quaternion.LookRotation(Side),reunion);
        }
    }
    // Timecodes follow the recorded narration. End the narration on the reunion.
    readonly string[] vistaScenes={"FaseVenus","Jupiter_Arena","TerraCorrigida","FaseMarte"};
    readonly float[] shotStarts={0f,7.9f,15f,21f};
    readonly float[] shotEnds={7.9f,15f,21f,29.5f};
    readonly Transform[] scenery=new Transform[4];
    readonly Vector3[] landmarks={new Vector3(0,11,0),new Vector3(0,2,35),
        new Vector3(-405.9f,-26.73f,-233.06f),new Vector3(10.69f,-31.6f,-222.69f)};
    readonly Vector3[] travelFrom={new Vector3(-46,31,-55),new Vector3(-19,27,-47),
        new Vector3(-36,32,-51),new Vector3(48,47,-89)};
    readonly Vector3[] travelTo={new Vector3(-12,21,-51),new Vector3(14,19,-34),
        new Vector3(-8,22,-38),new Vector3(9,35,-63)};
    readonly Color[] skies={new Color(.78f,.41f,.24f),new Color(.24f,.35f,.57f),
        new Color(.39f,.67f,.84f),new Color(.72f,.32f,.21f)};
    int activeVista=-1;
    float fade,normalFar;
    bool viewsStarted;
    System.Collections.IEnumerator PrepareViews(){
        viewsStarted=true;
        foreach(int i in new[]{3,0,1,2}){
            var request=Resources.LoadAsync<GameObject>(Path+"Vista"+vistaScenes[i]);
            yield return request;
            var source=request.asset as GameObject;
            if(!source)source=Resources.Load<GameObject>(Path+"Vista"+vistaScenes[i]);
            if(!source){Debug.LogError("Eclipse: vista indisponível para "+vistaScenes[i]);continue;}
            var copy=Instantiate(source,transform,false);
            copy.SetActive(false);
            foreach(var collider in copy.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            scenery[i]=copy.transform;
            scenery[i].position=new Vector3(5000,0,0);
            string anchor=i==0?"01 - Torre central":i==1?"Inicio do percurso":i==3?"Entrada da arena - Portao dos tres selos":null;
            if(anchor!=null){
                var marker=copy.GetComponentsInChildren<Transform>(true).FirstOrDefault(n=>n.name==anchor);
                if(marker)landmarks[i]=marker.position-scenery[i].position+Up*(i==0?8:i==1?4:6);
            }
            yield return null;
        }
    }
    void FilmRealms(){
        int shot=-1;
        float now=voiceTime;
        if(act==Act.Epilogue){
            for(int i=0;i<scenery.Length;i++)
                if(now>=shotStarts[i]&&now<shotEnds[i]&&scenery[i])shot=i;
        }
        fade=0;
        if(activeVista!=shot){
            if(activeVista>=0){
                scenery[activeVista].gameObject.SetActive(false);
                view.farClipPlane=normalFar;
                fill.intensity=1.05f;
                stars.position=eye;
                stars.gameObject.SetActive(true);
            }
            activeVista=shot;
            if(shot>=0){
                normalFar=view.farClipPlane;
                scenery[shot].gameObject.SetActive(true);
                view.farClipPlane=850;
                fill.intensity=1.52f;
                stars.gameObject.SetActive(false);
            }
        }
        if(act!=Act.Epilogue)return;
        for(int i=0;i<scenery.Length;i++){
            if(!scenery[i])continue;
            float gap=Mathf.Min(Mathf.Abs(now-shotStarts[i]),Mathf.Abs(now-shotEnds[i]));
            fade=Mathf.Max(fade,1-Ease(gap/.34f));
        }
        if(shot<0)return;
        float p=Mathf.InverseLerp(shotStarts[shot],shotEnds[shot],now);
        var center=scenery[shot].position+landmarks[shot];
        eye=center+Vector3.Lerp(travelFrom[shot],travelTo[shot],p)+Up*(Mathf.Sin(p*Mathf.PI)*1.8f);
        focus=center+Front*(p*6)+Up*2;
        if(shot==3){
            // Cross the gate, then descend into the ring toward the guardian's tower.
            Vector3 start=new Vector3(58,48,-270);
            Vector3 mid=new Vector3(10,56,-224);
            Vector3 finish=new Vector3(-30,20,-192);
            var origin=scenery[shot].position;
            eye=origin+Vector3.Lerp(Vector3.Lerp(start,mid,p),Vector3.Lerp(mid,finish,p),p);
            focus=origin+Vector3.Lerp(new Vector3(10,-12,-139),new Vector3(10,-14,-105),p);
        }
        view.backgroundColor=skies[shot];
    }
    void LateUpdate(){
        if(!started)return;
        RefreshPanel();
        advanceRequested=false;
        if(Paused)return;
        if(standing)sol.position=standingSpot;
        if(Interactive && follow && follow.enabled){CastPose();return;}
        Vector3 a=sol.position+Up*1.3f,b=voidLord.position+Up*2.1f,m=luna.position+Up*1.48f;
        float fov=49;
        switch(act){
            case Act.Arrival:
                focus=a-Front*2;eye=a+Front*5.7f+Up*2.15f;fov=57;break;
            case Act.Combat:
            case Act.Defeat:
                if(revelation>1.45f){
                    focus=Vector3.Lerp(m,b,.38f);
                    eye=focus+Front*(8.6f-(3.4f-revelation)*.65f)+Up*.7f;
                    break;
                }
                if(revelation>0){
                    focus=a+Up*.16f;
                    eye=focus+sol.forward*(1.74f+revelation*.54f)+sol.right*.72f+Up*.13f;
                    break;
                }
                focus=Vector3.Lerp(bossSpot,sol.position,.41f);
                float zoom=Mathf.Max(1,1.32f/view.aspect);
                eye=focus+(Up*15.6f+Front*9.8f)*zoom;
                fov=65;break;
            case Act.Instructions:
                focus=b;eye=b+Front*11f+Side*3f+Up*2.2f;break;
            case Act.Introduction:
            case Act.Accord:
                if(turn==0||turn==11){
                    focus=b;eye=b+Front*(8-Ease(voiceTime/voiceLength)*2)+Side*2.2f-Up*.25f;
                }else if(speaker=="LUA"){
                    focus=m;eye=m+Front*3.85f+Side*1.6f;
                }else if(speaker=="SOL"){
                    focus=a+Up*.13f;eye=a-Front*2.65f+Side*1.7f+Up*.23f;
                }else{
                    focus=b+Up*.35f;eye=b+Front*4.8f+Side*2+Up*.25f;
                }
                if(voiceTime>5 && turn!=11){focus=(a+b)*.5f;eye=focus+Side*8.8f+Up*2.4f+Front*1.8f;}
                else eye=Vector3.Lerp(eye,focus,.08f*Ease(voiceTime/voiceLength));
                break;
            case Act.Charge:
                if(turn==4&&voiceTime<voiceLength-.72f){focus=m;eye=m+Front*2.85f+Side*1.1f;}
                else {focus=(a+b)*.5f;eye=focus+Side*9.4f+Up*1.8f;}
                break;
            case Act.Collision:
                focus=(a+b)*.5f;eye=focus+Side*(8+clock)+Up*2.3f+Vector3.one*(flash*.15f*Mathf.Sin(clock*120));break;
            default:
                float t=act==Act.End?44+clock:clock;
                if(t<9){focus=b;eye=b+Front*6+Side*(2-t*.4f);}
                else if(t<20){focus=(b+m+a)/3;eye=focus+Front*11+Up*4+Side*5;}
                else if(act==Act.Epilogue){
                    float close=Ease((t-29.5f)/8.5f);
                    focus=(a+m)*.5f-Up*.35f;
                    eye=focus+Front*Mathf.Lerp(9.25f,4.5f,close)*Mathf.Max(1,1.55f/view.aspect)+Up*Mathf.Lerp(1.4f,.6f,close);
                }
                else {focus=bossSpot+Up*2;float r=12+Ease((t-29)/10)*12;eye=focus+new Vector3(Mathf.Sin(t*.09f),.62f,Mathf.Cos(t*.09f))*r;}
                break;
        }
        float lift=act==Act.Introduction||act==Act.Accord||act==Act.Epilogue||act==Act.Charge ? .27f:0;
        focus-=Up*lift;
        CastPose();
        FilmRealms();
        view.fieldOfView=activeVista>=0?53:fov;
        view.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
    }

    static void Reach(Transform arm,Transform elbow,Transform palm,Vector3 direction,float weight){
        if(!arm||!elbow||!palm||weight<.001f)return;
        arm.rotation=Quaternion.Slerp(arm.rotation,Quaternion.FromToRotation(elbow.position-arm.position,direction)*arm.rotation,weight);
        elbow.rotation=Quaternion.Slerp(elbow.rotation,Quaternion.FromToRotation(palm.position-elbow.position,direction+Up*.16f)*elbow.rotation,weight);
    }
    void CastPose(){
        float raise=act==Act.Charge?Ease(clock/1.2f):act==Act.Combat?Mathf.SmoothStep(0,1,shotTimer/.38f):0;
        if(revelation>0)raise=.78f*Ease((1.55f-revelation)/.65f);

        var dir=sol.forward+Up*(act==Act.Epilogue?-.18f:.12f);
        Reach(upper,forearm,hand,dir+sol.right*.09f,raise);
        if(act!=Act.Combat)Reach(otherArm,otherForearm,otherHand,dir-sol.right*.09f,raise);
    }

    static readonly Color Panel=new Color(.026f,.019f,.075f,.93f),Ink=new Color(.97f,.95f,.87f);
    GUIStyle title,copy;
    void Fill(Rect r,Color col){var old=GUI.color;GUI.color=col;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
    void Text(Rect r,string message,int size,Color col,bool bold=false,TextAnchor align=TextAnchor.MiddleCenter){
        var style=bold?title:copy;
        style.fontSize=Mathf.RoundToInt(size*Mathf.Clamp(GamePreferences.TextMultiplier,.9f,1.18f));
        style.alignment=align;style.normal.textColor=col;
        GUI.Label(r,message,style);
    }
    void Bar(float x,float y,float w,float value,string name,Color color){
        Fill(new Rect(x,y,w,56),Panel);
        Text(new Rect(x+16,y+4,w-24,28),name,16,Ink,true,TextAnchor.MiddleLeft);
        Text(new Rect(x,y+4,w-16,28),Mathf.CeilToInt(value).ToString(),16,color,true,TextAnchor.MiddleRight);
        Fill(new Rect(x+16,y+36,w-32,7),new Color(.22f,.2f,.32f));
        Fill(new Rect(x+16,y+36,(w-32)*Mathf.Clamp01(value/100),7),color);
    }
    void OnGUI(){
        if(!started||Paused)return;
        if(title==null){
            title=new GUIStyle(GUI.skin.label){font=GameTypography.Title,wordWrap=true};
            copy=new GUIStyle(GUI.skin.label){font=GameTypography.Body,wordWrap=true};
        }
        var old=GUI.matrix;float scale=Mathf.Min(Screen.width/1440f,Screen.height/810f);
        if(scale<=0)return;
        GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
        float w=Screen.width/scale,h=Screen.height/scale,x=w*.5f;
        if(act==Act.Arrival){
            Fill(new Rect(x-312,34,624,86),Panel);
            Text(new Rect(x-300,40,600,30),"TERRAS DO BURACO NEGRO",17,Violet,true);
            Text(new Rect(x-300,73,600,38),"Caminhe até o centro da arena  ·  "+Mathf.CeilToInt(Mathf.Max(0,Horizontal(sol.position,bossSpot)-EncounterDistance))+" m",22,Ink);
            Text(new Rect(x-300,h-85,600,35),"WASD   Mover     •     Espaço   Pular     •     Q   Esquiva",17,Ink,true);
        }else if(act==Act.Combat&&revelation>0){
            Fill(new Rect(x-406,h-130,812,62),Panel);
            Text(new Rect(x-406,h-130,812,62),"O Buraco Negro está absorvendo a energia da Lua!",23,Ice,true);
        }else if(act==Act.Combat){

            Bar(x-233,28,466,power,"BURACO NEGRO",Violet);
            Bar(w-300,28,258,moonEnergy,"ENERGIA DA LUA",Ice);
            string danger=pattern<0?"Mantenha F pressionado para lançar luz":pattern==0?"Saia do círculo":pattern==1?"Pule a onda ou use a esquiva":"Pule ou saia da faixa";
            Fill(new Rect(x-280,93,560,39),Panel);
            Text(new Rect(x-280,93,560,39),danger,19,pattern<0?Ink:Rose,true);
            Fill(new Rect(x-508,h-83,1016,55),Panel);
            Text(new Rect(x-500,h-81,1000,47),"F / Clique   Pulso solar     Espaço   Pular     Q / Botão direito   Esquiva     ·     "+(stage==0?"Eclipse":stage==1?"Absorção lunar":"Colapso"),19,Ink,true);
            Fill(new Rect(x-500,h-33,1000*Mathf.Clamp01(1-dashTimer/Mathf.Max(.01f,dodge?dodge.cooldown:1f)),3),Gold);
        }else if(act==Act.Defeat||act==Act.End){
            bool end=act==Act.End;
            Fill(new Rect(0,0,w,h),new Color(.018f,.011f,.052f,.55f));
            Text(new Rect(x-600,h*.39f-64,1200,54),end?"FIM DA JORNADA":"TENTAR NOVAMENTE",20,end?Gold:Violet,true);
            Text(new Rect(x-600,h*.39f,1200,90),end?"O equilíbrio do universo":"A luz enfraqueceu",49,Ink,true);
            Text(new Rect(x-560,h*.39f+92,1120,65),end?"Todos os reinos voltaram a brilhar.":"Pule a onda violeta ou use a esquiva. Continue lançando pulsos de luz.",22,Ink);
            Text(new Rect(x-500,h*.72f,1000,55),end?"ENTER    Voltar ao menu":"R    Recomeçar a batalha",21,Gold,true);
        }else{
            Fill(new Rect(0,0,w,44),Color.black);Fill(new Rect(0,h-42,w,42),Color.black);
        }
        if(fade>0)Fill(new Rect(0,0,w,h),new Color(.015f,.01f,.036f,fade));
        if(hurt>0)Fill(new Rect(0,0,w,h),new Color(.9f,.06f,.18f,.21f*hurt));
        if(flash>0)Fill(new Rect(0,0,w,h),new Color(1,.92f,.76f,.77f*flash));
        GUI.matrix=old;
    }
}