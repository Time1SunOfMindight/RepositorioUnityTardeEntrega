using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
public sealed class VenusLabRiddle : MonoBehaviour {
 public Transform leverGrip; public float LeverAnimationTime=>leverElapsed; public Transform leverPivot; public bool leverPulling,leverPulled; float leverElapsed; Quaternion leverRest;
 public bool useWhiteKeyLock; public Transform keySocket; public GameObject insertedKeyVisual; public bool keyInserting; float keyInsertElapsed,lockNoticeUntil; string lockNotice="";
 public const string AccountName="Venus";
 public bool noteStored,credentialsFound,loggedIn;public Transform usernameNote;public Light terminalGuideLight;public Renderer[] terminalGuideRenderers;public Transform containmentDoor;Vector3 closedDoorPosition;
 public Transform[] stations;public Renderer[] indicators;public Light[] lamps;public Transform reward,note,answerTerminal;public int progress,mistakes;public bool solved,collected,clueFound;public TMPro.TMP_Text statusLabel;
 public static string Clue="DIÁRIO DA PESQUISADORA\n\nSem tirar a amostra do lugar, faço um mundo escondido aparecer.\nTenho lentes, mas não sou óculos.\nMeu olho revela o que o seu não consegue ver.\nQuem sou eu?";
 public static string CredentialText="CONTROLE DE ACESSO\nLaboratório de Vênus\n\nUsuário: "+AccountName+"\n\nA senha continua sendo o instrumento descrito no diário.\n\nNão deixe esta ficha junto ao computador.";
 Transform player;StarterAssets.ThirdPersonController movement;SimpleFollowCamera follow;bool moveWas,followWas;CursorLockMode cursorWas;bool cursorVisibleWas;float lookup;string message="",username="",password="";bool reading,readingCredentials,answering,focusLogin; int activeLoginField;
 public static bool ModalOpen {get;private set;}
 void OnEnable(){if(Keyboard.current!=null)Keyboard.current.onTextInput+=OnTextInput;}
 void OnTextInput(char value){if(!answering||loggedIn||char.IsControl(value)||Time.timeScale<=0)return;AppendLoginText(value.ToString());}
 void AppendLoginText(string text){foreach(char c in text){if(char.IsControl(c))continue;if(activeLoginField==0){if(username.Length<50)username+=c;}else if(password.Length<50)password+=c;}}
 public static bool LaboratoryNoteStored=>PlayerPrefs.GetInt("VenusLaboratoryNoteStored",0)==1;
 void Start(){InitGuides();noteStored=LaboratoryNoteStored;if(containmentDoor)closedDoorPosition=containmentDoor.localPosition;if(leverPivot)leverRest=leverPivot.localRotation;if(useWhiteKeyLock&&VenusFortressChest.LaboratoryKeyInserted){solved=collected=leverPulled=true;if(insertedKeyVisual)insertedKeyVisual.SetActive(true);}}
 bool Near(Transform t)=>player&&t&&Vector3.Distance(player.position,t.position)<3.5f;
 void Update(){UpdateTerminalGuide();if(Time.timeScale<=0)return;if(containmentDoor&&solved)containmentDoor.localPosition=Vector3.Lerp(containmentDoor.localPosition,closedDoorPosition+Vector3.right*3.1f,Time.deltaTime*2);
 if(!player&&Time.time>=lookup){lookup=Time.time+1;movement=Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();if(movement)player=movement.transform;}if(!player)return;
 if(answering&&!loggedIn&&Keyboard.current!=null){var kb=Keyboard.current;if(kb.tabKey.wasPressedThisFrame)activeLoginField=1-activeLoginField;if(kb.backspaceKey.wasPressedThisFrame){if(activeLoginField==0&&username.Length>0)username=username.Substring(0,username.Length-1);else if(activeLoginField==1&&password.Length>0)password=password.Substring(0,password.Length-1);}if((kb.leftCtrlKey.isPressed||kb.rightCtrlKey.isPressed)&&kb.vKey.wasPressedThisFrame)AppendLoginText(GUIUtility.systemCopyBuffer);if(kb.enterKey.wasPressedThisFrame||kb.numpadEnterKey.wasPressedThisFrame)TryLogin(username,password);}
 if(keyInserting){keyInsertElapsed+=Time.deltaTime;if(keyInsertElapsed>=2.4f){keyInserting=false;collected=leverPulled=true;VenusPuzzleProgress19.Complete(VenusPuzzle19.Laboratorio);PlayerPrefs.SetInt("VenusLaboratorioConcluido",1);PlayerPrefs.Save();}return;}
 if(leverPulling){leverElapsed+=Time.deltaTime;float t=Mathf.SmoothStep(0,1,Mathf.Clamp01((leverElapsed-.7f)/.8f));if(leverPivot)leverPivot.localRotation=Quaternion.Slerp(leverRest,Quaternion.Euler(-55,0,0),t);if(leverElapsed>=1.9f){leverPulling=false;leverPulled=collected=true;if(movement){movement.ResetInteractionLocomotion();movement.enabled=moveWas;}VenusPuzzleProgress19.Complete(VenusPuzzle19.Laboratorio);PlayerPrefs.SetInt("VenusLaboratorioConcluido",1);PlayerPrefs.Save();}return;}
 if(reading||readingCredentials||answering||!movement||!movement.enabled)return;
 bool input=(Keyboard.current!=null&&Keyboard.current.eKey.wasPressedThisFrame)||(Gamepad.current!=null&&Gamepad.current.buttonWest.wasPressedThisFrame);if(!input)return;
 if(Near(note)){ReadNote();reading=true;Open();}else if(Near(usernameNote)){ReadCredentials();readingCredentials=true;Open();}else if(Near(answerTerminal)){answering=true;message="";focusLogin=!loggedIn;Open();}else if(solved&&!collected&&Near(reward))Collect();
 }
 public void ReadNote(){clueFound=true;message="";}public void ReadCredentials(){credentialsFound=true;}public void StoreNote(){if(clueFound){noteStored=true;PlayerPrefs.SetInt("VenusLaboratoryNoteStored",1);PlayerPrefs.Save();UpdateTerminalGuide();}}
 static string Normalize(string s){string result="";foreach(char c in (s??"").Trim().ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD))if(CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)result+=c;return result;}
 public bool Submit(string text){string value=Normalize(text);return value=="microscopio"||value=="o microscopio";}
 public bool TryLogin(string user,string pass){if(!credentialsFound||Normalize(user)!=Normalize(AccountName)||!Submit(pass)){mistakes++;message="Usuário ou senha incorretos.";return false;}loggedIn=true;password="";message="";return true;}
 public bool ActivateChamber(){if(!loggedIn||solved)return false;solved=true;progress=1;foreach(var l in lamps)if(l)l.color=new Color(.25f,1,.6f);if(statusLabel)statusLabel.text="";UpdateTerminalGuide();return true;}
 public bool InsertLaboratoryKey(){
 if(Time.timeScale<=0||!useWhiteKeyLock||!solved||collected||keyInserting||VenusFortressChest.LaboratoryKeyInserted||!reward||!keySocket)return false;
 if(!player){movement=Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();if(movement)player=movement.transform;}
 if(!Near(reward))return false;
 if(containmentDoor&&Vector3.Distance(containmentDoor.localPosition,closedDoorPosition)<2.4f)return false;
 if(!VenusFortressChest.TryInsertLaboratoryKey()){lockNotice="Você precisa da chave branca encontrada no baú da Fortaleza.";lockNoticeUntil=Time.unscaledTime+4;return false;}
 keyInserting=true;keyInsertElapsed=0;if(insertedKeyVisual){insertedKeyVisual.transform.position=keySocket.position-keySocket.forward*.32f;insertedKeyVisual.SetActive(true);}VenusFinalPass22.BeginKey(this,movement);return true;
 }
 public bool Collect(){return useWhiteKeyLock?InsertLaboratoryKey():PullLever();}
 public bool PullLever(){if(useWhiteKeyLock)return InsertLaboratoryKey();if(!solved||collected||leverPulling||!leverPivot)return false;if(containmentDoor&&Vector3.Distance(containmentDoor.localPosition,closedDoorPosition)<2.4f)return false;leverRest=leverPivot.localRotation;leverElapsed=0;leverPulling=true;if(movement){moveWas=movement.enabled;movement.ResetInteractionLocomotion();movement.enabled=false;var pull=movement.GetComponent<VenusLeverPullAnimation>();if(!pull)pull=movement.gameObject.AddComponent<VenusLeverPullAnimation>();pull.Begin(this,leverGrip?leverGrip:leverPivot);var direction=leverPivot.position-movement.transform.position;direction.y=0;if(direction.sqrMagnitude>.001f)movement.transform.rotation=Quaternion.LookRotation(direction);}return true;} public bool Activate(int unused){return false;}
 sealed class Guide {
     public Light light;
     public Renderer[] parts;
     public Color tint;
     public bool visible;
 }
 readonly System.Collections.Generic.List<Material> glowMaterials=new();
 MaterialPropertyBlock glowBlock;
 Guide diaryGuide, accountGuide, lockGuide, screenGuide;
 Guide MakeGuide(Transform target,Color tint,Renderer[] specific=null){
     if(!target)return null;
     var parts=specific!=null&&specific.Length>0?specific:target.GetComponentsInChildren<MeshRenderer>(true);
     var center=target.position;
     int count=0;
     foreach(var r in parts){
         if(!r||r is not MeshRenderer||r.GetComponent<TMPro.TMP_Text>())continue;
         if(count++==0)center=r.bounds.center;
         var mats=r.sharedMaterials;
         for(int k=0;k<mats.Length;k++){
             var src=mats[k];
             if(!src||!src.HasProperty("_EmissionColor"))continue;
             var copy=new Material(src);
             copy.EnableKeyword("_EMISSION");
             glowMaterials.Add(copy);
             mats[k]=copy;
         }
         r.sharedMaterials=mats;
     }
     var light=new GameObject("Luz de interação").AddComponent<Light>();
     light.transform.SetParent(target,false);
     light.transform.position=target==reward && keySocket ? keySocket.position+Vector3.up*.12f : center+Vector3.up*.32f;
     light.type=LightType.Point;light.range=1.75f;light.color=tint;
     light.shadows=LightShadows.None;
     return new Guide{light=light,parts=parts,tint=tint,visible=true};
 }
 void InitGuides(){
     glowBlock=new MaterialPropertyBlock();
     var gold=new Color(1,.63f,.12f);
     diaryGuide=MakeGuide(note,gold);
     accountGuide=MakeGuide(usernameNote,gold);
     screenGuide=MakeGuide(answerTerminal,new Color(.08f,.74f,1),terminalGuideRenderers);
     lockGuide=MakeGuide(reward,new Color(.3f,1,.73f));
 }
 void Glow(Guide g,bool show,float strength){
     if(g==null||!g.light||(!show&&!g.visible))return;
     g.visible=show;
     g.light.enabled=show;
     g.light.intensity=1.75f*strength;
     foreach(var r in g.parts){
         if(!r||r is not MeshRenderer||r.GetComponent<TMPro.TMP_Text>())continue;
         r.GetPropertyBlock(glowBlock);
         glowBlock.SetColor("_EmissionColor",show?g.tint*strength:Color.black);
         r.SetPropertyBlock(glowBlock);
     }
 }
 void UpdateTerminalGuide(){
     float wave=1f+.23f*Mathf.Sin(Time.time*2.8f);
     Glow(diaryGuide,!noteStored&&!solved,wave*.49f);
     Glow(accountGuide,!credentialsFound&&!solved,wave*.49f);
     Glow(screenGuide,!solved,wave*1.08f);
     Glow(lockGuide,solved&&!collected&&!keyInserting&&!leverPulling,wave*.55f);
     if(terminalGuideLight){terminalGuideLight.enabled=!solved;terminalGuideLight.intensity=2.5f*wave;}
 }
 void OnDestroy(){foreach(var m in glowMaterials)if(m)Destroy(m);}
 void Open(){ModalOpen=true;if(movement){moveWas=movement.enabled;movement.ResetInteractionLocomotion();movement.enabled=false;}follow=Object.FindAnyObjectByType<SimpleFollowCamera>();if(follow){followWas=follow.enabled;follow.enabled=false;}cursorWas=Cursor.lockState;cursorVisibleWas=Cursor.visible;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
 void Close(){ModalOpen=false;reading=readingCredentials=answering=false;if(movement){movement.ResetInteractionLocomotion();movement.enabled=moveWas;}if(follow)follow.enabled=followWas;Cursor.lockState=cursorWas;Cursor.visible=cursorVisibleWas;}
 void OnDisable(){if(leverPulling&&movement){movement.ResetInteractionLocomotion();movement.enabled=moveWas;}if(Keyboard.current!=null)Keyboard.current.onTextInput-=OnTextInput;if(reading||readingCredentials||answering)Close();}
 static void Fill(Rect rect,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;}
 static GUIStyle Text(float size,Color color,TextAnchor anchor=TextAnchor.UpperLeft,Font font=null){var s=new GUIStyle(GUI.skin.label){ font = font ?? GameTypography.Body,fontSize=Mathf.Max(11,Mathf.RoundToInt(size)),wordWrap=true,alignment=anchor};foreach(var state in new[]{s.normal,s.hover,s.active,s.focused,s.onNormal,s.onHover,s.onActive,s.onFocused}){state.textColor=color;state.background=null;}return s;}
 static void DrawPaper(Rect r,float scale){Fill(r,new Color(.94f,.9f,.77f));for(float y=r.y+55*scale;y<r.yMax-60*scale;y+=26*scale)Fill(new Rect(r.x+18*scale,y,r.width-36*scale,1),new Color(.55f,.63f,.66f,.3f));Fill(new Rect(r.x+26*scale,r.y+14*scale,1,r.height-70*scale),new Color(.65f,.25f,.2f,.35f));}
 void Computer(float k){float w=740*k,h=500*k,x=(Screen.width-w)/2,y=(Screen.height-h)/2;Color blue=new Color(.035f,.095f,.13f),navy=new Color(.018f,.038f,.055f),ink=new Color(.78f,.9f,.94f);Fill(new Rect(x-3,y-3,w+6,h+6),new Color(.01f,.02f,.03f));Fill(new Rect(x,y,w,h),new Color(.045f,.065f,.085f));Fill(new Rect(x,y,w,38*k),navy);GUI.Label(new Rect(x+15*k,y+6*k,w-220*k,28*k),"VÊNUS  |  ESTAÇÃO DE PESQUISA",Text(16*k,Color.white));if(GUI.Button(new Rect(x+w-196*k,y+4*k,184*k,30*k),"Sair do computador",GameTypography.ButtonStyle)){Close();return;}
 Fill(new Rect(x,y+38*k,205*k,h-38*k),blue);GUI.Label(new Rect(x+24*k,y+210*k,157*k,70*k),"Laboratório\nAcesso restrito",Text(22*k,GameTypography.Orange,font:GameTypography.Subtitle));GUI.Label(new Rect(x+24*k,y+425*k,160*k,48*k),"Estação local\nPesquisa · Vênus",Text(13*k,new Color(.7f,.84f,.94f)));
 float left=x+245*k,fieldW=445*k;var inputStyle=new GUIStyle(GUI.skin.textField){ font = GameTypography.Body,fontSize=Mathf.Max(12,Mathf.RoundToInt(20*k)),padding=new RectOffset(10,8,6,5)};var buttonStyle=new GUIStyle(GUI.skin.button){ font = GameTypography.Subtitle,fontSize=Mathf.Max(12,Mathf.RoundToInt(18*k))};
 if(!loggedIn){GUI.Label(new Rect(left,y+66*k,fieldW,45*k),"Entrar",Text(30*k,Color.white,font:GameTypography.Title));GUI.Label(new Rect(left,y+125*k,fieldW,28*k),"Usuário",Text(17*k,ink));GUI.SetNextControlName("LabUsername");if(GUI.Button(new Rect(left,y+154*k,fieldW,43*k),username+(activeLoginField==0?"|":""),inputStyle))activeLoginField=0;GUI.Label(new Rect(left,y+212*k,fieldW,28*k),"Senha",Text(17*k,ink));GUI.SetNextControlName("LabPassword");if(GUI.Button(new Rect(left,y+241*k,fieldW,43*k),new string('•',password.Length)+(activeLoginField==1?"|":""),inputStyle))activeLoginField=1;
 if(focusLogin){activeLoginField=0;focusLogin=false;}GUI.Label(new Rect(left,y+299*k,fieldW,48*k),message,Text(16*k,new Color(1,.48f,.38f)));bool enter=Event.current.type==EventType.KeyDown&&(Event.current.keyCode==KeyCode.Return||Event.current.keyCode==KeyCode.KeypadEnter);if(GUI.Button(new Rect(left,y+364*k,fieldW,45*k),"Entrar",buttonStyle)||enter){TryLogin(username,password);if(enter)Event.current.Use();}GUI.Label(new Rect(left,y+435*k,fieldW,28*k),"Use as credenciais da equipe de pesquisa.",Text(14*k,new Color(.48f,.64f,.69f)));}
 else {GUI.Label(new Rect(left,y+65*k,fieldW,46*k),"Controle da câmara",Text(29*k,Color.white,font:GameTypography.Title));GUI.Label(new Rect(left,y+124*k,fieldW,34*k),"Conectado como "+AccountName,Text(16*k,new Color(.49f,.68f,.73f)));Fill(new Rect(left,y+185*k,fieldW,115*k),new Color(.075f,.12f,.145f));GUI.Label(new Rect(left+18*k,y+204*k,fieldW-36*k,80*k),collected?"CHAVE BRANCA INSERIDA\nProcedimento concluído.":solved?"CÂMARA ATIVADA\nInsira a chave branca na fechadura para concluir.":"CÂMARA EM ESPERA\nAguardando autorização de abertura.",Text(19*k,ink));GUI.enabled=!solved;if(GUI.Button(new Rect(left,y+337*k,fieldW,54*k),"Ativar câmara",buttonStyle))ActivateChamber();GUI.enabled=true;}
 }
 void OnGUI(){if(!player||Time.timeScale<=0)return;float k=Mathf.Min(1.25f,Mathf.Min((Screen.width-28)/740f,(Screen.height-28)/500f));if(answering){Computer(k);return;}if(reading||readingCredentials){float w=620*k,h=450*k,x=(Screen.width-w)/2,y=(Screen.height-h)/2;var rect=new Rect(x,y,w,h);DrawPaper(rect,k);GUI.Label(new Rect(x+35*k,y+24*k,w-70*k,h-100*k),readingCredentials?CredentialText:Clue,Text(21*k,GameTypography.DarkInk));if(GUI.Button(new Rect(x+24*k,y+h-52*k,w-48*k,35*k),"Guardar anotação",GameTypography.ButtonStyle)){if(reading)StoreNote();Close();}return;}
 if(!leverPulled&&!answering&&!reading&&!readingCredentials){string objective=(!noteStored||!credentialsFound)?"Encontre as duas anotações":!loggedIn?"Acesse o computador":!solved?"Ative a câmara no computador":keyInserting?"Inserindo chave branca...":(VenusFortressChest.HasLaboratoryKey?"Insira a chave branca na fechadura da câmara":"Encontre a chave branca no baú da Fortaleza");GUI.Label(new Rect(18,138,Mathf.Min(520,Screen.width-36),44),objective,Text(18, new Color(.75f,.9f,.94f)));}
 string prompt="";if(Near(note)||Near(usernameNote))prompt="[E] Ler";else if(Near(answerTerminal))prompt="[E] Usar";else if(solved&&!collected&&Near(reward))prompt=useWhiteKeyLock?(keyInserting?"Inserindo chave branca...":VenusFortressChest.HasLaboratoryKey?"[E] Inserir chave branca":"Fechadura · Precisa da chave branca da Fortaleza"):"[E] Puxar alavanca";if(Time.unscaledTime<lockNoticeUntil)prompt=lockNotice;if(prompt.Length>0)GUI.Box(new Rect((Screen.width-Mathf.Min(620*k,Screen.width-28))/2,Screen.height-88*k,Mathf.Min(620*k,Screen.width-28),64*k),prompt,Text(19*k,Color.white,TextAnchor.MiddleCenter));
 }
}



