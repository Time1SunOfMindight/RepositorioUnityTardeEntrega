using TMPro;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class VenusKeyInventoryHUD : MonoBehaviour
{
 enum Tab { Items, Artifacts, Letters }
 static VenusKeyInventoryHUD activeInventory;
 static int lastClosedFrame = -1;
 public static float DestinationCardHeight { get; private set; } = 72f;
 internal static bool BlocksGameplay => activeInventory || lastClosedFrame == Time.frameCount;
 public bool IsOpen30 => open;

 const float HintInset = .06f;
 const float HintPadding = 14f;
 const float HintWidth = 440f;

 Tab tab;
 Canvas hintCanvas;
 RectTransform hintPanel;
 TextMeshProUGUI hintLabel;
 string lastHint;
 float nextHint;
 bool open;
 float pendingUntil = -1f;
 Scene pendingScene;
 string openedScene;
 string readingTitle;
 string[] readingPages;
 int readingPage;
 Vector2 readingScroll;

 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
 static void ResetInventory()
 {
  activeInventory = null;
  lastClosedFrame = -1;
 }

 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
 static void Create()
 {
  var host = new GameObject("Inventário da jornada");
  DontDestroyOnLoad(host);
  host.AddComponent<VenusKeyInventoryHUD>();
 }

 bool InVenus() => SceneManager.GetActiveScene().name.Contains("Venus");

 bool InGameplay() => SceneManager.GetActiveScene().name switch
 {
  "Lobby" or CampaignProgress26.ArtifactLobby or "TerraCorrigida" or "FaseTerra2" or "FaseJupiter" or "Jupiter_Arena"
   or "FaseMarte" => true,
  "Level Boss" => FinalEclipse.Current && FinalEclipse.Current.CanRead,
  _ => InVenus()
 };

 void Update()
 {
  HandleInventoryInput();
  UpdateHint();
 }

 void HandleInventoryInput()
 {
  if (open && (SceneManager.GetActiveScene().name != openedScene || Time.timeScale <= 0))
  {
   Close();
   return;
  }
  if (!InGameplay() || Time.timeScale <= 0) { pendingUntil = -1f; return; }

  var keyboard = Keyboard.current;
  if (open && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
  {
   if (readingPages != null) readingPages = null;
   else Close();
   return;
  }
  if ((keyboard != null && keyboard.bKey.wasPressedThisFrame) ||
      (Gamepad.current != null && Gamepad.current.selectButton.wasPressedThisFrame))
  {
   if (open) { Close(); return; }
   pendingScene = SceneManager.GetActiveScene();
   pendingUntil = Time.unscaledTime + .25f;
  }
  if (pendingUntil < Time.unscaledTime || open) return;
  if (pendingScene != SceneManager.GetActiveScene()) { pendingUntil = -1f; return; }
  if (CampaignFlow26.TryCaptureInventory())
  {
   pendingUntil = -1f;
   Open();
  }
 }

 void Open()
 {
  open = true;
  activeInventory = this;
  openedScene = SceneManager.GetActiveScene().name;
  tab = InVenus() ? Tab.Items : Tab.Letters;
  readingPages = null;
 }

 void Close()
 {
  open = false;
  activeInventory = null;
  lastClosedFrame = Time.frameCount;
  readingPages = null;
  CampaignFlow26.ReleaseInventory();
 }

 void OnDisable()
 {
  if (open) Close();
  if (hintCanvas) hintCanvas.enabled = false;
 }

 string RelicHint()
 {
  string goal = (CampaignProgress26.Data.artifacts & 1) != 0
   ? "Ampulheta recolhida."
   : SceneManager.GetActiveScene().name switch
   {
    "FaseVenus" => "Procure a ampulheta perto da chegada.",
    "Venus_TorreCentral" => "Procure a ampulheta junto à alavanca.",
    _ => "Volte à área externa de Vênus para encontrar a ampulheta."
   };
  return goal + "\n[L] Voltar ao lobby dos artefatos";
 }

 void UpdateHint()
 {
     bool visible=InVenus()&&!open&&Time.timeScale>0&&!CampaignFlow26.ModalOpen;
     if(!visible){if(hintCanvas)hintCanvas.enabled=false;return;}
     if(!hintCanvas) BuildHint();
     hintCanvas.enabled=true;
     if(Time.unscaledTime<nextHint) return;
     nextHint=Time.unscaledTime+.2f;
     string hint=CampaignProgress26.Data.stage>=4?RelicHint():VenusPatch30.Restored?"O planeta Vênus foi restaurado com sucesso, volte para seu domínio e prossiga sua jornada.":VenusPuzzleProgress19.AllComplete?"Todas as áreas foram estabelecidas, vá para a torre central e restaure seu núcleo":"Leia a carta e restaure o núcleo do reino.\n"+Hint();
     float size=22*GamePreferences.TextMultiplier;
     float canvasWidth = ((RectTransform)hintPanel.parent).rect.width;
     float width = Mathf.Clamp(canvasWidth * (1f - 2f * HintInset) - 32f, 2f * HintPadding + 1f, HintWidth);
     bool sameWidth = Mathf.Approximately(hintPanel.rect.width, width);
     if(lastHint==hint&&Mathf.Approximately(hintLabel.fontSize,size)&&sameWidth)return;
     hintPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
     lastHint=hint;
     hintLabel.text=hint;
     hintLabel.fontSize=size;
     float textHeight = hintLabel.GetPreferredValues(hint, width - 2f * HintPadding, Mathf.Infinity).y;
     hintPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Ceil(textHeight) + 24f);
     DestinationCardHeight = hintPanel.rect.height;
 }

 void BuildHint()
 {
     var root=new GameObject("Instruções de Vênus",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
     root.transform.SetParent(transform,false);
     hintCanvas=root.GetComponent<Canvas>();
     hintCanvas.renderMode=RenderMode.ScreenSpaceOverlay;
     hintCanvas.sortingOrder=89;
     var scaler=root.GetComponent<CanvasScaler>();
     scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
     scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
     var background=new GameObject("Cartão",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
     background.transform.SetParent(root.transform,false);
     background.raycastTarget=false;
     background.color=new Color(.025f,.055f,.07f,.88f);
     hintPanel=background.rectTransform;
     hintPanel.anchorMin = hintPanel.anchorMax = new Vector2(HintInset, 1f);
     hintPanel.pivot = new Vector2(0f, 1f);
     hintPanel.anchoredPosition = new Vector2(16f, -76f);
     hintPanel.sizeDelta = new Vector2(HintWidth, 72f);
     hintLabel=new GameObject("Subtítulo do objetivo",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
     hintLabel.transform.SetParent(hintPanel,false);
     hintLabel.rectTransform.anchorMin=Vector2.zero;
     hintLabel.rectTransform.anchorMax=Vector2.one;
     hintLabel.rectTransform.offsetMin=new Vector2(HintPadding,12);
     hintLabel.rectTransform.offsetMax=new Vector2(-HintPadding,-12);
     hintLabel.font=GameTypography.SubtitleSdf;
     hintLabel.color=Color.white;
     hintLabel.raycastTarget=false;
     hintLabel.textWrappingMode=TextWrappingModes.Normal;
     hintLabel.alignment=TextAlignmentOptions.TopLeft;
 }
 string Hint(){string scene=SceneManager.GetActiveScene().name;if(scene=="Venus_Usina"){var puzzle=Object.FindAnyObjectByType<VenusUsinaGearPuzzle>();if(puzzle)return puzzle.Objective;}if(scene=="Venus_Mina"&&!VenusJourneyState.HasTorch&&Object.FindAnyObjectByType<VenusMineEscape>()&&Object.FindAnyObjectByType<VenusMineEscape>().exitOpened)return "Saída aberta. Pegue a tocha no suporte e pressione E na saída para voltar a Vênus.";if(scene=="Venus_Mina"&&!VenusJourneyState.HasTorch)return "Encontre a saída da Mina. Explore as galerias e procure a alavanca que abre a passagem final.";if(scene=="Venus_Fortaleza"&&!VenusJourneyState.HasTorch)return "Está escuro. Encontre uma tocha na Mina antes de explorar a Fortaleza.";return new[]{"Próximo destino: Mina. Encontre a saída para conseguir a tocha.","Próximo destino: Fortaleza. Equipe a tocha e procure a chave do laboratório.","Próximo destino: Laboratório. Resolva as pistas e insira a chave branca.","Próximo destino: Usina. O laboratório já foi concluído."}[VenusJourneyState.Stage];}
 static void Fill(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
 static void Frame(Rect r,float t){Color gold=new Color32(239,187,62,255);Fill(new Rect(r.x,r.y,r.width,t),gold);Fill(new Rect(r.x,r.yMax-t,r.width,t),gold);Fill(new Rect(r.x,r.y,t,r.height),gold);Fill(new Rect(r.xMax-t,r.y,t,r.height),gold);}
 static GUIStyle Style(float size,Color color,Font font=null){var s=new GUIStyle(GUI.skin.label){font=font??GameTypography.Subtitle,fontSize=Mathf.RoundToInt(size),wordWrap=true,clipping=TextClipping.Overflow};s.normal.textColor=color;return s;}
 void Item(Rect r,string name,string description,GUIStyle nameStyle,GUIStyle descriptionStyle){float k=r.height/190f;Fill(r,new Color(.09f,.065f,.035f,.24f));Frame(r,Mathf.Max(1,1.5f*k));GUI.Label(new Rect(r.x+18*k,r.y+12*k,r.width-36*k,46*k),name,nameStyle);GUI.Label(new Rect(r.x+18*k,r.y+65*k,r.width-36*k,r.height-112*k),description,descriptionStyle);}

 void OnGUI()
 {
  if (!InGameplay() || Time.timeScale <= 0 || CampaignFlow26.DialogueOpen ||
      LobbyOpening.IsActive || LobbyReturnArrival.IsActive || Terra2IntroCutscene.IsActive) return;

  float scale = Mathf.Min(Screen.width / 1100f, Screen.height / 760f);
  var text = Style(18 * scale * GamePreferences.TextMultiplier, new Color(.88f, .84f, .72f));
  if (!open)
  {
   string torch = InVenus() && VenusJourneyState.TorchEquipped ? " · Tocha equipada" : "";
   bool jupiter = SceneManager.GetActiveScene().name is "FaseJupiter" or "Jupiter_Arena";
   float hintLeft = jupiter ? Screen.width * .06f + 16f * scale : 38f * scale;
   float bottom = jupiter ? Screen.height * .06f : 0f;
   GUI.Label(new Rect(hintLeft, Screen.height - bottom - 52f * scale, 550f * scale, 32f * scale),
    "[B] Inventário" + torch, text);
   return;
  }

  float width = 980 * scale, height = 650 * scale;
  float x = (Screen.width - width) / 2f, y = (Screen.height - height) / 2f;
  var window = new Rect(x, y, width, height);
  Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, .42f));
  Fill(window, new Color(.025f, .018f, .01f, .96f));
  Frame(window, 2 * scale);
  var title = Style(31 * scale, Color.white, GameTypography.Title);
  var heading = Style(20 * scale, Color.white, GameTypography.Subtitle);
  var body = Style(19 * scale * GamePreferences.TextMultiplier, new Color(.93f, .9f, .79f));
  GUI.Label(new Rect(x + 30 * scale, y + 22 * scale, width - 110 * scale, 44 * scale),
   readingPages != null ? readingTitle : "INVENTÁRIO", title);
  if (WorldGoldGUI24.Button(new Rect(x + width - 78 * scale, y + 22 * scale, 46 * scale, 40 * scale), "×", scale))
  {
   Close();
   return;
  }

  if (readingPages != null)
  {
   DrawLetter(window, scale, body);
   return;
  }

  float tabX = x + 30 * scale;
  float tabY = y + 70 * scale;
  if (InVenus())
  {
   DrawTab("Itens", Tab.Items, ref tabX, tabY, scale);

  }
  if(CampaignProgress26.Data.stage>=4) DrawTab("Artefatos", Tab.Artifacts, ref tabX, tabY, scale);
  DrawTab("Cartas", Tab.Letters, ref tabX, tabY, scale);

  float left = x + 30 * scale, top = y + 122 * scale;
  float column = (width - 78 * scale) / 2f, card = 190 * scale;
  var first = new Rect(left, top, column, card);
  var second = new Rect(left + column + 18 * scale, top, column, card);
  var third = new Rect(left, top + card + 16 * scale, column, card);
  switch (tab)
  {
   case Tab.Items:
    DrawVenusItems(first, second, third, heading, body, scale);
    break;
   case Tab.Artifacts:
    var progress=CampaignProgress26.Data;
    for(int i=0;i<3;i++){
     int bit=1<<i;
     bool found=(progress.artifacts&bit)!=0;
     Item(i==0?first:i==1?second:third,found?CampaignProgress26.ArtifactName(i):"Enigma "+(i+1),
      !found?"Ainda não encontrado.":(progress.placed&bit)!=0?"No altar da família real.":"Guardado no inventário.",heading,body);
    }
    break;
   case Tab.Letters:
    DrawLetterCard(first, "Lenda do Vazio", CampaignFlow26.StoredLobbyLegend, heading, body, scale);
    DrawLetterCard(second, "Carta de Urano", CampaignFlow26.StoredUranusLetter, heading, body, scale);
    DrawLetterCard(new Rect(second.x,third.y,column,card),"Carta de Marte",CampaignFlow26.StoredMarsLetter,heading,body,scale);
    DrawLetterCard(third, "Carta dos habitantes", CampaignFlow26.StoredRefugeeLetter, heading, body, scale);
    break;
  }

  GUI.Label(new Rect(left, y + height - 45 * scale, width - 60 * scale, 28 * scale),
   "[B] ou [Esc] para voltar ao jogo", text);
 }

 void DrawTab(string label, Tab target, ref float x, float y, float scale)
 {
  var rect = new Rect(x, y, 160 * scale, 36 * scale);
  if (WorldGoldGUI24.Button(rect, label, scale)) tab = target;
  if (tab == target)
   Fill(new Rect(rect.x + 2 * scale, rect.yMax - 3 * scale, rect.width - 4 * scale, 2 * scale), SettingsGoldStyle.Gold);
  x += 174 * scale;
 }

 void DrawVenusItems(Rect torch, Rect key, Rect note, GUIStyle heading, GUIStyle body, float scale)
 {
  string torchStatus = VenusJourneyState.HasTorch
   ? (VenusJourneyState.TorchEquipped ? "Equipada na mão esquerda." : "Guardada · ilumina a Fortaleza.")
   : "Não encontrada · procure na Mina.";
  Item(torch, "TOCHA", torchStatus, heading, body);
  if (VenusJourneyState.HasTorch && WorldGoldGUI24.Button(
      new Rect(torch.x + 18 * scale, torch.yMax - 45 * scale, torch.width - 36 * scale, 34 * scale),
      VenusJourneyState.TorchEquipped ? "Guardar tocha" : "Equipar tocha", scale))
   VenusJourneyState.EquipTorch(!VenusJourneyState.TorchEquipped);
  Item(key, "CHAVE BRANCA", VenusFortressChest.LaboratoryKeyInserted
   ? "Usada · permanece na fechadura do Laboratório." : VenusFortressChest.HasLaboratoryKey
    ? "No inventário · use no Laboratório." : "Não encontrada · procure ao longo do percurso da Fortaleza.", heading, body);
  Item(note, "ANOTAÇÃO DO LABORATÓRIO", VenusLabRiddle.LaboratoryNoteStored
   ? "Guardada · diário da pesquisadora. Pista: o instrumento que revela o mundo escondido."
   : "Ainda não guardada · leia o diário no Laboratório.", heading, body);
 }

 void DrawLetterCard(Rect rect, string name, string[] pages, GUIStyle heading, GUIStyle body, float scale)
 {
  Item(rect, name, pages != null ? "Guardada" : "Ainda não coletada", heading, body);
  if (pages == null || !WorldGoldGUI24.Button(new Rect(rect.x + 18 * scale, rect.yMax - 45 * scale,
      rect.width - 36 * scale, 34 * scale), "Reler", scale)) return;
  readingTitle = name;
  readingPages = pages;
  SetReadingPage(0);
 }

 void DrawLetter(Rect window, float scale, GUIStyle body)
 {
  var view = new Rect(window.x + 30 * scale, window.y + 82 * scale, window.width - 60 * scale, window.height - 163 * scale);
  float width = view.width - 24 * scale;
  string page = readingPages[readingPage];
  float height = Mathf.Max(view.height - 1, body.CalcHeight(new GUIContent(page), width));
  readingScroll = GUI.BeginScrollView(view, readingScroll, new Rect(0, 0, width, height));
  GUI.Label(new Rect(0, 0, width, height), page, body);
  GUI.EndScrollView();

  float y = window.yMax - 62 * scale;
  if (WorldGoldGUI24.Button(new Rect(window.x + 30 * scale, y, 155 * scale, 36 * scale), "Voltar às cartas", scale))
  {
   readingPages = null;
   return;
  }
  GUI.Label(new Rect(window.center.x - 46 * scale, y, 92 * scale, 36 * scale),
   (readingPage + 1) + " / " + readingPages.Length, body);
  if (readingPage > 0 && WorldGoldGUI24.Button(
      new Rect(window.xMax - 290 * scale, y, 120 * scale, 36 * scale), "Anterior", scale))
   SetReadingPage(readingPage - 1);
  if (readingPage + 1 < readingPages.Length && WorldGoldGUI24.Button(
      new Rect(window.xMax - 155 * scale, y, 125 * scale, 36 * scale), "Próxima", scale))
   SetReadingPage(readingPage + 1);
 }

 void SetReadingPage(int index)
 {
  readingPage = index;
  readingScroll = Vector2.zero;
 }
}
