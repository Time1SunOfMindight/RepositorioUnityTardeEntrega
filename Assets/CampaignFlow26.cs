using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

[Serializable] public sealed class CampaignSave26
{
 public int version=1, stage, artifacts, placed, jupiterRelays;
 public bool letterRead, finalEncounterSeen, letterCollected;
 public bool earthWandererSeen;
 // Older saves unlocked Jupiter before the temple dialogue existed.
 public bool NeedsWanderer => stage < 3 && !earthWandererSeen;
 public bool CanMeetWanderer(bool purified) => NeedsWanderer && (stage == 2 || purified);
 public void FinishWanderer()
 {
  earthWandererSeen = true;
  if (stage < 2) stage = 2;
 }
}
public static class CampaignProgress26
{
 public const string ArtifactLobby = "LobbyArtefatos";
 public static string LobbyScene => Data.stage >= 4 ? ArtifactLobby : "Lobby";
 public static bool IsLobby(string name) => name == "Lobby" || name == ArtifactLobby;
 public const string SaveKey="SunOfMidnight.Campaign26.v1";
 static CampaignSave26 data;
 public static CampaignSave26 Data=>data??=Load();
 static CampaignSave26 Load(){try{var d=JsonUtility.FromJson<CampaignSave26>(PlayerPrefs.GetString(SaveKey,""));if(d!=null&&d.version==1){d.stage=Mathf.Clamp(d.stage,0,5);d.artifacts&=7;d.placed&=d.artifacts;d.jupiterRelays&=7;return d;}}catch{}return new CampaignSave26();}
 public static void Save(){PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(Data));PlayerPrefs.Save();}
 public static void Reset(){data=new CampaignSave26();Save();}
 public static bool AllowedLobby(string target,int stage){if(target=="FaseVenus")return true;if(stage==2 && target=="Jupiter_Arena")return true;if(target=="Level Boss"||target=="LevelBossFight"||target=="FaseBoss")return stage==5;if(stage>=4)return target=="Jupiter_Arena"||target=="FaseVenus"||target=="TerraCorrigida"||target=="FaseJupiter";return target==new[]{"FaseVenus","TerraCorrigida","FaseJupiter","FaseMarte"}[Mathf.Clamp(stage,0,3)];}
 public static string ArtifactName(int index)=>new[]{"Ampulheta Quebrada","Maçã Dourada de Newton","Esfera Armilar"}[index];
#if UNITY_EDITOR
 public static void TestData(CampaignSave26 value){data=value;}
 public static void Reload(){data=null;}
#endif
}

public sealed class CampaignFlow26:MonoBehaviour
{
static readonly string[] RefugeeLetterPages51 = new string[]{"À Vossa Majestade,\n\nEsperamos que esta carta chegue às suas mãos.\n\nDiante das graves consequências que nossos reinos vêm enfrentando e, sobretudo, preocupados com a segurança","de nosso povo, fomos obrigados a abandonar nossos territórios e buscar refúgio em Urano, que gentilmente nos ofereceu abrigo. Acreditamos que, por ora, esse será o único lugar","capaz de nos manter vivos, uma vez que seus habitantes ainda dispõem de uma pequena reserva de energia que poderão compartilhar conosco.\n\nNão sabemos ao certo o que está","acontecendo, mas nossos sistemas de emergência deixaram de funcionar, agravando ainda mais a situação. Estamos lutando para sobreviver e tememos que, em pouco tempo, nossos","territórios sejam completamente extintos.\n\nDiante de tamanha calamidade, rogamos que Vossa Majestade nos estenda a mão e intervenha para recuperar nossos reinos antes que tudo","seja destruído por completo. Nosso povo já não dispõe de forças ou recursos suficientes para enfrentar essa situação sozinho.\n\nQue ainda haja esperança para nossos reinos."};

 const string LobbyLegendTitle = "A LENDA DO VAZIO";
 const string UranusLetterTitle = "CARTA DE URANO";

 static readonly string[] UranusLetterPages =
 {
  "Vossa Majestade,\n\nVenho, por meio desta, informar que o universo se encontra em estado de colapso. Os planetas estão, gradativamente, à beira da extinção, e alguns já dispõem de pouco tempo de sobrevivência. Certas reservas de emergência foram danificadas, deixando seus habitantes em completo desespero.",
  "Temos feito o possível para resistir, porém, diante da escassez de recursos e da ausência de soluções, resta-nos apenas recorrer às poucas fontes de vida e energia que ainda nos restam, na esperança de que Vossa Majestade possa nos prestar auxílio.",
  "É imprescindível que a Lua retorne, assim como é urgente prestar assistência aos reinos mais afetados. Os habitantes de Vênus e Terra vieram até o meu reino em busca de socorro, visto que seus reinos são os mais prejudicados entre todos, devido à sua intensa dependência da energia solar.\n\nGovernador de Urano."
 };
 static readonly string[] LobbyLegendPages =
 {
  "Há milênios, uma família foi expulsa do reino de Lactarys por ser considerada uma grande ameaça ao equilíbrio dos demais reinos. Essa família habitava um pequeno território chamado Plutão, onde começou a construir seu próprio reinado.",
  "Com o passar do tempo, o poder e a influência da família cresceram de maneira extraordinária. Mesmo governando um território pequeno, seus integrantes se destacavam cada vez mais por sua força, ambição e capacidade de conquistar espaço entre os grandes nomes de Lactarys.",
  "Esse crescimento despertou o temor dos demais reinos, incluindo a própria família real, que passou a acreditar que, se aquele poder continuasse aumentando, todo o reino estaria ameaçado.",
  "Movidos pelo medo de perder o controle, os outros reinos decidiram expulsar a família de Lactarys e retirar de Plutão o reconhecimento de seu título de reinado.\n\nA não ser o reino de Marte que por sempre se acharem e de fato serem um reino forte e guerreiro, não temiam os perigos e boatos. Porém como leais escudeiros da família real, resolveram evitar as “possíveis” superstições do reinado de Lactarys.",
  "Entretanto, a decisão trouxe consequências inesperadas. Como resultado da injustiça cometida, todos os reinos foram atingidos por uma terrível maldição: jamais poderiam se locomover livremente de seus lugares. A partir daquele momento, tornaram-se dependentes uns dos outros, condenados a permanecer presos em suas próprias órbitas.",
  "Depois daquele acontecimento, nunca mais se ouviu falar da família vazia. Seu paradeiro tornou-se um mistério, e sua história passou a ser lembrada como uma antiga lenda, marcada pela ambição, pela injustiça e por uma maldição que jamais deixou de existir."
 };

 public static CampaignFlow26 Instance{get;private set;}
 internal static bool DialogueOpen => Instance && (Instance.modal || Instance.busy);
 public static bool ModalOpen => DialogueOpen || VenusKeyInventoryHUD.BlocksGameplay;
 internal static string[] StoredLobbyLegend => Instance && Instance.lobbyLegendCollected ? LobbyLegendPages : null;
 internal static string[] StoredUranusLetter => Instance && Instance.uranusLetterRead ? UranusLetterPages : null;
 internal static string[] StoredRefugeeLetter => CampaignProgress26.Data.letterCollected ? RefugeeLetterPages51 : null;

 internal static bool TryCaptureInventory()
 {
  if (!Instance || DialogueOpen || LobbyOpening.IsActive || LobbyReturnArrival.IsActive
      || Terra2IntroCutscene.IsActive || Terra2MoleculePuzzle.AnyOpen || VenusLabRiddle.ModalOpen) return false;
  var actor = Instance.FindActor();
  if (FinalEclipse.Current ? !FinalEclipse.Current.CanRead : !HasActiveLocomotion(actor)) return false;
  Instance.actor = actor;
  Instance.Capture();
  Instance.inventoryCaptured = true;
  return true;
 }

 internal static void ReleaseInventory()
 {
  if (!Instance || !Instance.inventoryCaptured) return;
  Instance.inventoryCaptured = false;
  Instance.Restore();
 }
 public static bool IsFinalPortal(Portal p)=>p&&(p.nomeDaCena=="Level Boss"||p.nomeDaCena=="FaseBoss"||p.nomeDaCena=="LevelBossFight");
 readonly List<(GameObject go,Action action,string prompt,Func<bool> visible)> interactables=new List<(GameObject,Action,string,Func<bool>)>();
 readonly Dictionary<Behaviour,bool> frozen=new Dictionary<Behaviour,bool>();
 Canvas ui; GameObject dialoguePanel;RectTransform objectivePanel;TextMeshProUGUI speaker,body,objective,hint,nextLabel;Button nextButton, earthActionButton; Action earthAction;
 bool lobbyLegendCollected, uranusLetterRead, venusLetterPickupShown;
 bool modal,busy,closing,inventoryCaptured;
 float measuredObjectiveFontSize = -1f;
 float measuredObjectiveWidth;
 string lastObjectiveMessage;string[] lines;int line;Action after;
 Transform actor;Camera camera;Vector3 cameraStart,cameraEnd;Quaternion cameraRotation;float cameraFov;CursorLockMode cursorLock;bool cursorVisible;float originalTimeScale;
 string sceneName,notice;float noticeUntil,nextPoll;int generation;GameObject pluto,bossRoot;Portal bossPortal;bool marsOffered;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void ResetStatics(){ReturningWithMarsLetter=false;Instance=null;}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Boot(){var go=new GameObject("Campanha / Guerra do Eclipse");DontDestroyOnLoad(go);Instance=go.AddComponent<CampaignFlow26>();}
 void Awake(){if(Instance&&Instance!=this){Destroy(gameObject);return;}Instance=this;SceneManager.sceneLoaded+=Loaded;BuildUI();}
 void OnDestroy(){StopVoicedDialogue();SceneManager.sceneLoaded-=Loaded;if(Instance==this)Instance=null;}
 void Loaded(Scene scene,LoadSceneMode mode){if(mode==LoadSceneMode.Additive)return;EndMarsPanel();StopVoicedDialogue();shoveWeight=0;nextButton.gameObject.SetActive(true);generation++;earthConversation=false;earthGate=null;closing=false;interactables.Clear();actor=null;pluto=null;bossPortal=null;bossRoot=null;sceneName=scene.name;if(sceneName=="menu"){ReturningWithMarsLetter=false;lobbyLegendCollected=false;uranusLetterRead=false;venusLetterPickupShown=false;}nextPoll=0;busy=false;marsOffered=false;if(modal || inventoryCaptured || frozen.Count > 0){Restore();inventoryCaptured=false;modal=false;dialoguePanel.SetActive(false);}StartCoroutine(Configure(scene,generation));}
 Transform FindActor(){var player=UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();if(player)return player.transform;foreach(var m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))if(m&&m.GetType().Name=="SolPortableController"&&m.gameObject.activeInHierarchy)return m.transform;return null;}
 static Transform Marker(string name)=>GameObject.Find("Campanha26_"+name)?.transform;
 static Vector3 At(string name,Vector3 fallback)=>Marker(name)?Marker(name).position:fallback;
 IEnumerator Configure(Scene scene,int token){yield return null;yield return null;if(token!=generation||scene.name=="Loading"||scene.name=="menu")yield break;actor=FindActor();if(!actor)yield break;
  var d=CampaignProgress26.Data;
  if(CampaignProgress26.IsLobby(scene.name))SetupLobby();
  if(scene.name=="FaseVenus"&&d.stage<4){
   var spot=At("Carta",actor.position+actor.forward*3);
   var letter=Paper(spot);
   Add(letter, () =>
   {
    if (!VenusLetterReady()) return;
    if (venusLetterPickupShown) ReadStoredLetter();
    else StartCoroutine(ReadLetter(letter));
   }, "[E] Ler a carta dos habitantes", () => true);
   if (!venusLetterPickupShown) StartCoroutine(PresentVenusLetter(letter, token));
  }
  if(scene.name=="FaseTerra2"){
   pluto = NPC(At("Pluto", new Vector3(-16.5f, 14.52f, -29.2f)), "PLUTÃO");
   Add(pluto, TalkPlutoTerra, "[E] Conversar com PLUTÃO", () => d.stage <= 2 && TerraReady());
  }
  if(scene.name=="TerraCorrigida"){
   if(d.stage>=4){
    // Revisit only. Preserve mission state and leave the original run unchanged.
    foreach(var puzzle in FindObjectsByType<Terra2MoleculePuzzle>()) puzzle.enabled=false;
    foreach(var enemy in FindObjectsByType<Terra2Enemy>()) enemy.enabled=false;
   }
   SetupEarthTemple();
  }
  if(scene.name=="FaseJupiter"&&d.stage<=2)SetupJupiter();
  if(d.stage==4) StartCoroutine(LocateRelic(token));
 }
 static bool Has(int value,int bit)=>(value&bit)!=0;
 void Add(GameObject go,Action action,string prompt,Func<bool> visible){interactables.Add((go,action,prompt,visible));go.SetActive(visible());}
 void SetupEarthTemple()
 {
  var temple = FindObjectsByType<MeshCollider>().FirstOrDefault(mesh => mesh.name == "templo");
  if (!temple) { Debug.LogError("Terra: colisão do templo não encontrada."); return; }
  var bounds = temple.bounds;
  var approach = Vector3.ProjectOnPlane(new Vector3(-112.94f, 0, 100.32f) - bounds.center, Vector3.up).normalized;
  var side = Vector3.Cross(Vector3.up, approach);
  float scale = Mathf.Max(1, actor.lossyScale.y);
  var bridge = FindObjectsByType<MeshCollider>().FirstOrDefault(mesh => mesh.name == "polySurface1889");
  if (!bridge) { Debug.LogError("Terra: ponte do templo não encontrada."); return; }
  Vector3 bridgeEnd = bridge.bounds.center;
  float deckHeight = bridge.bounds.max.y;
  Vector3 probe = bridgeEnd + Vector3.up * (deckHeight - bridgeEnd.y + scale);
  Vector3 foot;
  if (temple.Raycast(new Ray(probe + side * scale, -approach), out var facade, bounds.size.magnitude)
      || temple.Raycast(new Ray(probe - side * scale, -approach), out facade, bounds.size.magnitude))
   foot = facade.point - Vector3.Project(facade.point - bridgeEnd, side);
  else
  {
   var edge = bridge.bounds.ClosestPoint(bounds.center);
   foot = edge - Vector3.Project(edge - bridgeEnd, side);
  }
  foot.y = deckHeight;
  var floorProbe = foot + approach * (.8f * scale);
  if (Physics.Raycast(floorProbe + Vector3.up * (.65f * scale), Vector3.down, out var landing, 1.9f * scale, ~0, QueryTriggerInteraction.Ignore))
   foot.y = landing.point.y;

  var gate = new GameObject("Terra / Portal do templo");
  gate.transform.SetPositionAndRotation(foot, Quaternion.LookRotation(-approach));
  earthGate = gate.transform;
  earthScale = scale;
  var progress = CampaignProgress26.Data;
  Add(gate, () =>
  {
   if (progress.stage >= 3) { LobbyReturnArrival.PrepareReturn("TerraCorrigida"); Load(CampaignProgress26.LobbyScene); return; }
   if (progress.NeedsWanderer) return;
   Load(EarthDestination);
  }, progress.stage >= 3 ? "[E] Voltar ao Lobby" : "[E] Ir a Júpiter", () => !progress.NeedsWanderer);
  if (!progress.NeedsWanderer) return;

  Vector3 npcFoot = foot + side * (1.15f * scale) + approach * (2.4f * scale);
  for (int step = 0; step < 7; step++)
  {
   Vector3 sample = foot + side * (1.15f * scale) + approach * ((2.4f + step * .5f) * scale);
   if (!Physics.Raycast(sample + Vector3.up * scale, Vector3.down, out var floor, 3f * scale, ~0, QueryTriggerInteraction.Ignore)
       || floor.normal.y < .65f) continue;
   Vector3 bottom = floor.point + Vector3.up * (.35f * scale);
   Vector3 top = floor.point + Vector3.up * (1.45f * scale);
   if (Physics.CheckCapsule(bottom, top, .26f * scale, ~0, QueryTriggerInteraction.Ignore)) continue;
   npcFoot = floor.point;
   break;
  }
  pluto = CreateWanderer(npcFoot,Quaternion.LookRotation(approach),scale);  pluto.SetActive(false);




 }
 GameObject CreateWanderer(Vector3 npcFoot,Quaternion rotation,float scale){
  var wanderer = new GameObject("Andarilho");
  wanderer.transform.SetPositionAndRotation(npcFoot, rotation);
  var prefab = Resources.Load<GameObject>("ModelosYann/Terra/Plutao");
  if (prefab)
  {
   var model = Instantiate(prefab, wanderer.transform, false);
   foreach (var importedCamera in model.GetComponentsInChildren<Camera>(true)) importedCamera.enabled = false;
   foreach (var light in model.GetComponentsInChildren<Light>(true)) light.enabled = false;
   foreach (var listener in model.GetComponentsInChildren<AudioListener>(true)) listener.enabled = false;
   foreach (var animator in model.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
   var renderers = model.GetComponentsInChildren<Renderer>();
   if (renderers.Length > 0)
   {
    var modelBounds = renderers[0].bounds;
    foreach (var renderer in renderers) modelBounds.Encapsulate(renderer.bounds);
    if (modelBounds.size.y > .01f)
    {
     float fit = 1.65f * scale / modelBounds.size.y;
     model.transform.localScale *= fit;
     var baseCenter = new Vector3(modelBounds.center.x, modelBounds.min.y, modelBounds.center.z);
     model.transform.localPosition -= (baseCenter - npcFoot) * fit;
     model.AddComponent<PlutoAppearance>().Apply(renderers, wanderer.transform);
     StartCoroutine(BreatheInPlace(model.transform));
    }
   }
  }


  return wanderer;
 }
 IEnumerator BreatheInPlace(Transform model)
 {
  var restScale = model.localScale;
  var restPosition = model.localPosition;
  while (model)
  {
   float breath = 1 + .008f * Mathf.Sin(Time.time * 1.9f);
   model.localScale = new Vector3(restScale.x * breath, restScale.y * breath, restScale.z * breath);
   model.localPosition = restPosition * breath;
   yield return null;
  }
 }
 bool TerraReady(){
  var purifier=UnityEngine.Object.FindAnyObjectByType<TerraSimpleChemistryPuzzle>();
  if(purifier)return purifier.IsPurified;
  var legacy=UnityEngine.Object.FindAnyObjectByType<Terra2Purifier>();
  return legacy&&legacy.IsComplete;
 }
 static bool HasActiveLocomotion(Transform player)
 {
     return player && player.GetComponents<Behaviour>().Any(component =>
         component && component.isActiveAndEnabled && (component is StarterAssets.ThirdPersonController
         || component.GetType().Name == "SolPortableController"));
 }

 bool VenusLetterReady()
 {
     return Time.timeScale > 0 && HasActiveLocomotion(actor)
         && !VenusCoreSequence19.IsCinematic && !LobbyOpening.IsActive
         && !UnityEngine.Object.FindAnyObjectByType<Terra2IntroCutscene>()
         && !UnityEngine.Object.FindAnyObjectByType<VenusStructureArrival>();
 }

 VenusLetterPickup28 letterPose;

 IEnumerator PresentVenusLetter(GameObject letter, int token)
 {
     while (token == generation && (ModalOpen || !VenusLetterReady())) yield return null;
     if (token == generation) yield return ReadLetter(letter);
 }

 IEnumerator ReadLetter(GameObject letter)
 {
     if (ModalOpen || !letter || !VenusLetterReady() || venusLetterPickupShown) yield break;
     yield return ReadLetterWithPickup(letter, "CARTA DOS HABITANTES", RefugeeLetterPages51, () =>
     {
         venusLetterPickupShown = true;
         if (CampaignProgress26.Data.letterRead && CampaignProgress26.Data.letterCollected) return;
         CampaignProgress26.Data.letterRead = true;
         CampaignProgress26.Data.letterCollected = true;
         CampaignProgress26.Save();
     });
 }

 IEnumerator ReadLobbyLetter(GameObject letter, string title, string[] pages, Action finish)
 {
     if (ModalOpen || !actor || !letter || Time.timeScale <= 0f) yield break;
     yield return ReadLetterWithPickup(letter, title, pages, finish);
 }

 IEnumerator ReadLetterWithPickup(GameObject letter, string title, string[] pages, Action finish)
 {
     if (ModalOpen || !actor || !letter) yield break;
     busy = true;
     var label = letter.transform.Find("Identificação");
     if (label) label.gameObject.SetActive(false);
     int token = generation;
     yield return AnimateLetterPickup(letter, token);
     if (token != generation || !actor) yield break;
     if (letterPose)
     {
         letterPose.Stand();
         while (letterPose && token == generation) yield return null;
     }
     if (token != generation || !actor) yield break;
     letter.SetActive(false);
     busy = false;
     OpenDialogue(title, pages, finish);
 }

 IEnumerator AnimateLetterPickup(GameObject letter, int token)
 {
     var toward = Vector3.ProjectOnPlane(letter.transform.position - actor.position, Vector3.up);
     if (toward.sqrMagnitude < .01f) toward = actor.forward;
     toward.Normalize();
     Capture();
     Vector3 start = actor.position;
     Quaternion facing = Quaternion.LookRotation(toward);
     Quaternion startRotation = actor.rotation;
     var controller = actor.GetComponent<CharacterController>();
     var animator = actor.GetComponentsInChildren<Animator>().FirstOrDefault(anim => anim.isHuman);
     bool hasSpeed = animator && animator.parameters.Any(parameter => parameter.name == "Speed");
     if (hasSpeed) animator.SetFloat("Speed", 0f);
     const float approachThreshold = .7f;
     if (controller && controller.enabled && Vector3.ProjectOnPlane(letter.transform.position - start, Vector3.up).sqrMagnitude > approachThreshold * approachThreshold)
     {
         float distance = Mathf.Max(0f, Vector3.Dot(letter.transform.position - start, toward) - .45f);
         float moved = 0f, approach = .4f; if(hasSpeed)animator.SetFloat("Speed",2f);
         for (float t = 0; t < approach && token == generation && actor; t += Time.unscaledDeltaTime)
         {
             float step = distance * Mathf.SmoothStep(0, 1, t / approach);
             controller.Move(toward * (step - moved) + Vector3.down * 2f * Time.unscaledDeltaTime);
             moved = step;
             actor.rotation = Quaternion.Slerp(startRotation, facing, Mathf.Clamp01(t / .35f));
             yield return null;
         }
     }
     if (token != generation || !actor) yield break;
     actor.rotation = facing; if(hasSpeed)animator.SetFloat("Speed",0f);
     if (animator)
     {
         letterPose = animator.gameObject.AddComponent<VenusLetterPickup28>();
         letterPose.Begin(animator, actor, letter.transform);
     }
     Vector3 focus = Vector3.Lerp(actor.position, letter.transform.position, .34f) + Vector3.up * .85f;
     Vector3 eye = ClearDialogueEye(focus, actor.position + actor.right * 1.7f - toward * .8f + Vector3.up * 1.65f);
     const float cameraBlend = .5f;
     for (float t = 0; t < cameraBlend && token == generation && actor; t += Time.unscaledDeltaTime)
     {
         if (camera)
         {
             camera.transform.position = Vector3.Lerp(cameraStart, eye, Mathf.SmoothStep(0, 1, t / cameraBlend));
             camera.transform.rotation = Quaternion.Slerp(cameraRotation, Quaternion.LookRotation(focus - eye), t / cameraBlend);
         }
         yield return null;
     }
     if (token != generation || !actor) yield break;
     if (letterPose) yield return new WaitForSecondsRealtime(.77f);
 }
 public static void ReadStoredLetter(){if(!Instance||ModalOpen||!CampaignProgress26.Data.letterCollected)return;Instance.Dialogue("CARTA DOS HABITANTES",RefugeeLetterPages51,()=>{});} 
 Transform earthGate;
 float earthScale;
 bool earthConversation;
 const string EarthDestination = "Jupiter_Arena";

 static List<VoicedTurn> EarthTurns()
 {
  var turns = new List<VoicedTurn>();
  void Say(string name, params (float start, string text)[] cues)
  {
   var turn = new VoicedTurn { Speaker = name,
    Clip = Resources.Load<AudioClip>("Audio/DialogoTerra/" + (turns.Count + 1).ToString("00")) };
   turn.Cues.AddRange(cues);
   turns.Add(turn);
  }
  Say("SOL", (0, "Por acaso, você é deste reino?"),
   (2.72f, "Você não foi se abrigar em Urano?"));
  Say("DESCONHECIDO", (0, "Não, Majestade. Sou apenas um andarilho de Lactarys."),
   (3.57f, "Vago pelos reinos."));
  Say("SOL", (0, "Certo, mas não é um bom momento para visitar os reinos."),
   (4.02f, "E certamente não é correto que faça isso,"),
   (6.18f, "já que é a principal lei de Lactarys."));
  Say("ANDARILHO", (0, "Vossa Majestade está certo."),
   (2.17f, "Porém, não causei nenhum mal durante o tempo em que andei vagando por aí."));
  Say("SOL", (0, "Certo. Com certeza está magoado com as minhas decisões, que não foram sábias."),
   (4.22f, "Mas estou tentando consertar isso."),
   (6.31f, "Apenas tenha cautela e procure um lugar seguro."));
  Say("ANDARILHO", (0, "Vossa Majestade deveria ir até o reino de Júpiter."),
   (3.32f, "Talvez ele o ajude e possa lhe dar conselhos sobre como agir diante do caos."),
   (7.55f, "E lembre-se, Majestade,"),
   (9.24f, "certas decisões podem afetar eternamente a vida de alguém."),
   (13.34f, "A Lua não sumiu. Ela certamente foi capturada"),
   (16.44f, "e o seu tempo está se esgotando."));
  return turns;
 }

 bool TryEarthEncounter()
 {
  if (sceneName != "TerraCorrigida" || !earthGate || !pluto || earthConversation ||
      Terra2MoleculePuzzle.AnyOpen) return false;
  var progress = CampaignProgress26.Data;
  var delta = actor.position - earthGate.position;
  float distance = Vector3.ProjectOnPlane(delta, Vector3.up).magnitude / earthScale;
  if (distance > 22f || Mathf.Abs(delta.y) > 3.5f * earthScale ||
      !progress.CanMeetWanderer(TerraReady())) return false;

  if (!pluto.activeSelf) pluto.SetActive(true);
  if (distance > 11f) return false;
  var player = actor.GetComponent<StarterAssets.ThirdPersonController>();
  if (player && (!player.enabled || !player.Grounded)) return false;
  if (player) player.ResetInteractionLocomotion();
  StartCoroutine(RevealWanderer(generation));
  return true;
 }

 IEnumerator RevealWanderer(int token)
 {
  busy = earthConversation = true;
  hint.text = "";
  earthActionButton.gameObject.SetActive(false);
  objectivePanel.gameObject.SetActive(false);
  Capture();
  var turns = EarthTurns();
  var npc = pluto.transform;
  var toward = Vector3.ProjectOnPlane(npc.position - actor.position, Vector3.up);
  if (toward.sqrMagnitude < .01f) toward = earthGate.forward;
  var oldFacing = actor.rotation;
  npc.rotation = Quaternion.LookRotation(-toward);
  Vector3 focus = npc.position + Vector3.up * earthScale;
  Vector3 eye = ClearDialogueEye(focus, focus + (earthGate.right * 1.75f -
      earthGate.forward * 3.6f + Vector3.up * .6f) * earthScale);
  for (float t = 0; t < 1.45f; t += Time.unscaledDeltaTime)
  {
   if (token != generation) yield break;
   float u = Mathf.SmoothStep(0, 1, t / .88f);
   actor.rotation = Quaternion.Slerp(oldFacing, Quaternion.LookRotation(toward), u);

   if (camera)
   {
    camera.transform.SetPositionAndRotation(Vector3.Lerp(cameraStart, eye, u),
       Quaternion.Slerp(cameraRotation, Quaternion.LookRotation(focus - eye), u));
    camera.fieldOfView = Mathf.Lerp(cameraFov, 41f, u);
   }
   yield return null;
  }
  if (token != generation) yield break;
  pluto.SetActive(true);
  StartVoices(turns, null);
 }

 void FrameEarth(bool sol)
 {
  if (!camera) return;
  var subject = sol ? actor : pluto.transform;
  Vector3 side = Vector3.Cross(Vector3.up, actor.forward);
  shotFocus = subject.position + Vector3.up * ((sol ? 1.37f : 1.08f) * earthScale);
  var offset = (subject.forward * 2.55f + side * 1.72f + Vector3.up * .23f) * earthScale;
  shotFrom = ClearDialogueEye(shotFocus, shotFocus + offset);
  shotTo = Vector3.Lerp(shotFrom, shotFocus, .09f);
  camera.transform.position = shotFrom;
  camera.transform.LookAt(shotFocus);
 }

 // The temple FBX has no armature. Bend its lower meshes in character space.
 sealed class RunningMesh
 {
  public Mesh mesh;
  public Vector3[] rest, pose;
  public Matrix4x4 toMesh;
 }

 List<RunningMesh> PrepareStride(Transform npc)
 {
  var parts = new List<RunningMesh>();
  foreach (var filter in npc.GetComponentsInChildren<MeshFilter>())
  {
   var source = filter.sharedMesh;
   if (!source || !source.isReadable || !filter.TryGetComponent<Renderer>(out var r)
       || r.bounds.min.y > npc.position.y + .76f * earthScale) continue;
   var local = npc.worldToLocalMatrix * filter.transform.localToWorldMatrix;
   var rest = source.vertices;
   for (int i=0; i<rest.Length; i++) rest[i] = local.MultiplyPoint3x4(rest[i]) / earthScale;
   var mesh = Instantiate(source);
   mesh.MarkDynamic();
   filter.sharedMesh = mesh;
   parts.Add(new RunningMesh { mesh=mesh, rest=rest, pose=new Vector3[rest.Length], toMesh=local.inverse });
  }
  return parts;
 }

 void AnimateStride(List<RunningMesh> parts, float phase, float strength)
 {
  foreach (var part in parts)
  {
   for (int i=0; i<part.rest.Length; i++)
   {
    var p = part.rest[i];
    if (p.y < .76f)
    {
     float swing = Mathf.Clamp(p.x / .07f, -1, 1);
     float weight = strength * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.76f, .18f, p.y));
     p.z += weight * swing * Mathf.Sin(phase) * .26f;
     p.y += weight * Mathf.Max(0, swing * Mathf.Cos(phase)) * .19f;
    }
    part.pose[i] = part.toMesh.MultiplyPoint3x4(p * earthScale);
   }
   part.mesh.vertices = part.pose;
   part.mesh.RecalculateBounds();
  }
 }

 IEnumerator FleeIntoTemple(int token)
 {
  dialoguePanel.SetActive(false);
  var npc = pluto.transform;
  Vector3 from = npc.position;
  Vector3 end = earthGate.position + earthGate.forward * (.32f * earthScale);
  var facing = Quaternion.LookRotation(Vector3.ProjectOnPlane(end - from, Vector3.up));
  var initial = npc.rotation;
  Vector3 eye = ClearDialogueEye(from + Vector3.up * earthScale,
      from + (earthGate.right * 2.7f - earthGate.forward * 3.7f + Vector3.up * 1.7f) * earthScale);
  var parts = PrepareStride(npc);
  var glow = new GameObject("Luz da passagem").AddComponent<Light>();
  glow.transform.SetParent(earthGate, false);
  glow.transform.localPosition = (Vector3.up - Vector3.forward * .45f) * earthScale;
  glow.range = 4f * earthScale;
  glow.color = new Color(.4f,.82f,1f);
  float duration = Mathf.Max(.85f, Vector3.Distance(from, end) / (4.5f * earthScale));
  for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
  {
   if (token != generation) yield break;
   float u = t / duration;
   glow.intensity = Mathf.SmoothStep(0, 7, u);
   float stride = t * 13f;
   AnimateStride(parts, stride, Mathf.Clamp01(t * 6f));
   var point = Vector3.Lerp(from, end, u * (.42f + .58f * u));
   point.y += Mathf.Abs(Mathf.Sin(stride)) * .095f * earthScale;
   npc.SetPositionAndRotation(point, Quaternion.Slerp(initial, facing, Mathf.SmoothStep(0,1,t/.19f))
       * Quaternion.Euler(11f, 0, 5f * Mathf.Sin(stride)));
   if (camera)
   {
    camera.transform.position = eye;
    camera.transform.LookAt(point + Vector3.up * (.87f * earthScale));
   }
   yield return null;
  }
  if (token != generation) yield break;
  pluto.SetActive(false);
  foreach (var part in parts) Destroy(part.mesh);
  Destroy(pluto);
  earthConversation = false;
  CampaignProgress26.Data.FinishWanderer();
  CampaignProgress26.Save();
  for (float t=0; t<.4f && token==generation; t+=Time.unscaledDeltaTime)
  {
   glow.intensity = Mathf.SmoothStep(7, 0, t/.4f);
   yield return null;
  }
  if (glow) Destroy(glow.gameObject);
  if (token == generation) yield return CloseDialogue();
 }













 void TalkPlutoTerra(){Dialogue("PLUTÃO",new[]{"Sol, eu sou Plutão. Você devolveu esperança à Terra. Mas não vá para Marte ainda.","Primeiro, procure Júpiter. A rota dele pode nos aproximar da origem deste desequilíbrio.","Atravesse o portal do templo para Júpiter. Depois de ajudá-lo, siga para Marte."},()=>{if(CampaignProgress26.Data.stage<2){CampaignProgress26.Data.stage=2;CampaignProgress26.Save();}Notify("Júpiter é seu próximo destino. O portal do templo foi liberado.");},sceneName != "TerraCorrigida" && pluto ? pluto.transform : null);}
 void SetupJupiter(){for(int i=0;i<3;i++){int index=i,bit=1<<i;var p=At("Selo"+(i+1),actor.position+actor.forward*(8+i*8)+actor.right*(i-1)*6);var seal=Seal(p,i);Add(seal,()=>{
   if(Has(CampaignProgress26.Data.jupiterRelays,bit)){Notify("Este selo já foi restaurado.");return;}CampaignProgress26.Data.jupiterRelays|=bit;CampaignProgress26.Save();var light=seal.GetComponentInChildren<Light>();if(light){light.color=new Color(1,.77f,.35f);light.intensity=3;}Notify("Selo orbital "+(index+1)+" restaurado.");if(CampaignProgress26.Data.jupiterRelays==7)Dialogue("JÚPITER",new[]{"As órbitas voltaram a responder à luz. Você estabilizou os três selos do meu reino.","Marte conhece a chave para enfrentar o Buraco Negro. Atravesse o portal e encontre-o."},()=>{});
  },"[E] Restaurar selo orbital "+(i+1),()=>true);}}
 void Collect(int index,GameObject go){int bit=1<<index;if(Has(CampaignProgress26.Data.artifacts,bit))return;CampaignProgress26.Data.artifacts|=bit;CampaignProgress26.Save();go.SetActive(false);Dialogue("ARTEFATO ENCONTRADO",new[]{CampaignProgress26.ArtifactName(index)+" agora está no seu inventário.","Leve este artefato ao pedestal correspondente no centro do lobby."},()=>{});}
 void SetupLobby(){var d=CampaignProgress26.Data;bossPortal=UnityEngine.Object.FindObjectsByType<Portal>(FindObjectsInactive.Include).FirstOrDefault(IsFinalPortal);if(bossPortal){bossRoot=bossPortal.transform.root.gameObject;var t=bossPortal.transform;while(t.parent&&t.name!="PortalBoss")t=t.parent;if(t.name=="PortalBoss")bossRoot=t.gameObject;SetBossVisible(d.stage>=5);}
  if (d.stage<4 && (!lobbyLegendCollected || !uranusLetterRead)) PlaceLobbyLetters();
  if(d.stage<4 || sceneName!=CampaignProgress26.ArtifactLobby)return;var center=At("Ritual",new Vector3(-117.9f,.35f,351.78f));var offsets=new[]{new Vector3(-2.2f,0,-1.4f),new Vector3(0,0,2.4f),new Vector3(2.2f,0,-1.4f)};
  for(int i=0;i<3;i++){int index=i,bit=1<<i;var root=Marker("Ritual");
   var anchor=root ? root.Find(new[]{"Altar 1 - Tempo","Altar 2 - Gravidade","Altar 3 - Espaco"}[i]) : null;
   var pos=anchor ? anchor.position : center+offsets[i];
   var pad=anchor ? anchor.gameObject : Pedestal(pos,i);
   if(anchor)WorldLabel(anchor,new[]{"Tempo","Gravidade","Espaço"}[i],new Vector3(0,2.35f,0));
   
   if(Has(d.placed,bit))altarRelics[i]=Artifact(i,pos+Vector3.up*.9f);Add(pad,()=>Place(index,pos),Has(d.placed,bit)?"Artefato posicionado":Has(d.artifacts,bit)?"[E] Posicionar "+CampaignProgress26.ArtifactName(index):"Altar "+(index+1)+" • Artefato ausente",()=>true);}
  if(ReturningWithMarsLetter){
   ReturningWithMarsLetter=false;
   if(d.placed!=7)StartCoroutine(ShowRoyalAltar(center,generation));
  }
  if(d.stage==4&&d.placed==7)StartCoroutine(Ritual());

 }
 void PlaceLobbyLetters()
 {
  // Use the hidden final portal as the reference point for the two letters.
  Vector3 position = At("Lenda", new Vector3(-89.45f, actor.position.y, 342.57f));
  Vector3 direction = Vector3.forward;
  if (bossPortal)
  {
   bossPortal.GetWalkingPath(actor.position, out var entrance, out _, out direction);
   position = entrance - direction * .75f;
  }

  if (!lobbyLegendCollected)
   AddLobbyLetter(position, "Lenda do Vazio", LobbyLegendTitle, LobbyLegendPages, () => !lobbyLegendCollected, () =>
   {
    lobbyLegendCollected = true;
    if (!uranusLetterRead) Notify("Leia também a carta de Urano ao lado.");
   });

  if (!uranusLetterRead)
   AddLobbyLetter(position + Vector3.Cross(Vector3.up, direction) * 1.35f,
    "Carta de Urano", UranusLetterTitle, UranusLetterPages, () => !uranusLetterRead,
    () => uranusLetterRead = true);
 }

 void AddLobbyLetter(Vector3 position, string name, string title, string[] pages, Func<bool> unread, Action finish)
 {
  if (Physics.Raycast(position + Vector3.up * 1.5f, Vector3.down, out var floor, 12f, ~0,
      QueryTriggerInteraction.Ignore))
   position = floor.point + Vector3.up * .07f;
  else if (Terrain.activeTerrain)
   position.y = Terrain.activeTerrain.SampleHeight(position) + Terrain.activeTerrain.GetPosition().y + .07f;

  var letter = Model("Carta", position);
  letter.name = "Lobby / " + name;
  letter.transform.localScale *= 1.35f;
  WorldLabel(letter.transform, name, Vector3.up * .7f);
  Add(letter, () => StartCoroutine(ReadLobbyLetter(letter, title, pages, finish)),
   "[E] Recolher: " + name, () => unread() && !LobbyOpening.IsActive && !LobbyReturnArrival.IsActive);
 }

 void SetBossVisible(bool visible){if(bossRoot)bossRoot.SetActive(visible);foreach(var marker in UnityEngine.Object.FindObjectsByType<PortalAccessibility>(FindObjectsInactive.Include)){if(marker.destination=="Boss"||marker.destination=="LevelBossFight"||marker.destination=="Buraco Negro"){marker.destination="Buraco Negro";if(marker.label)marker.label.text="BURACO NEGRO";marker.gameObject.SetActive(visible);}else if(marker.destination=="Terra2"&&marker.label)marker.label.text="TERRA";}}
 void Place(int index,Vector3 pos){var d=CampaignProgress26.Data;int bit=1<<index;if(Has(d.placed,bit)){Notify("Este artefato já está posicionado.");return;}if(!Has(d.artifacts,bit)){Notify("Releia o enigma "+(index+1)+" da carta de Marte.");return;}d.placed|=bit;CampaignProgress26.Save();altarRelics[index]=Artifact(index,pos+Vector3.up*.9f);if(d.placed==7)StartCoroutine(Ritual());else Notify("Artefato posicionado. Restam "+(3-Count(d.placed))+" pedestais.");}
 static int Count(int mask){int n=0;for(int i=0;i<3;i++)if(Has(mask,1<<i))n++;return n;}
 readonly GameObject[] altarRelics=new GameObject[3];
 float shoveWeight;
 Transform shoveArm,shoveForearm;
 Vector3 shoveDirection;

 IEnumerator Ritual(){
  if(busy||!bossPortal||!bossRoot)yield break;
  busy=true;
  while(LobbyOpening.IsActive||LobbyReturnArrival.IsActive)yield return null;
  Capture();
  int token=generation;
  Vector3 center=At("Ritual",actor.position);
  bossPortal.GetWalkingPath(center,out var gate,out _,out var forward);
  Vector3 right=Vector3.Cross(Vector3.up,forward);
  var gateRoot=bossRoot.transform;
  Vector3 fullSize=gateRoot.localScale;
  var lights=altarRelics.Select(g=>g?g.GetComponent<Light>():null).ToArray();
  var powers=lights.Select(l=>l?l.intensity:0f).ToArray();
  var flare=new GameObject("Luz da abertura").AddComponent<Light>();
  flare.transform.position=gate+Vector3.up*2-forward;
  flare.color=new Color(.62f,.42f,1f);flare.range=10;flare.intensity=0;
  try{
   for(float t=0;t<7.6f;t+=Time.unscaledDeltaTime){
    if(token!=generation||!gateRoot)yield break;
    for(int i=0;i<3;i++)if(lights[i]){
     float beat=Mathf.Clamp01((t-.35f-i*.68f)/1.15f);
     lights[i].intensity=powers[i]+Mathf.Sin(beat*Mathf.PI)*3.2f;
    }
    if(t>=3.3f && !gateRoot.gameObject.activeSelf){
     gateRoot.localScale=fullSize*.015f;
     SetBossVisible(true);
    }
    float reveal=Mathf.Clamp01((t-3.3f)/1.65f);
    if(t>=3.3f)gateRoot.localScale=fullSize*Mathf.SmoothStep(.015f,1f,reveal);
    flare.intensity=9*Mathf.Sin(reveal*Mathf.PI);
    if(camera){
     Vector3 focus=center+Vector3.up*1.45f;
     Vector3 eye=focus+Quaternion.AngleAxis(-38+19*t,Vector3.up)*(-forward*6.2f)+Vector3.up*2.25f;
     float blend=Mathf.SmoothStep(0,1,t/.68f);
     Vector3 pos=Vector3.Lerp(cameraStart,eye,blend);
     Quaternion rot=Quaternion.Slerp(cameraRotation,Quaternion.LookRotation(focus-eye),blend);
     if(t>=3.1f){
      focus=gate+Vector3.up*1.95f;
      pos=focus-forward*Mathf.Lerp(10,7,Mathf.Clamp01((t-3.1f)/3.4f))+right*1.1f+Vector3.up*.7f;
      rot=Quaternion.LookRotation(focus-pos);
     }
     float back=Mathf.SmoothStep(0,1,(t-6.4f)/1.2f);
     camera.transform.SetPositionAndRotation(Vector3.Lerp(pos,cameraStart,back),Quaternion.Slerp(rot,cameraRotation,back));
    }
    yield return null;
   }
   CampaignProgress26.Data.stage=5;
   CampaignProgress26.Save();
  }finally{
   if(flare)Destroy(flare.gameObject);
   if(gateRoot)gateRoot.localScale=fullSize;
   for(int i=0;i<3;i++)if(lights[i])lights[i].intensity=powers[i];
   if(token==generation){Restore();busy=false;}
  }
 }

 bool BeginFinalEncounter(bool atThreshold=false){
  var d=CampaignProgress26.Data;
  if(!CampaignProgress26.IsLobby(sceneName)||!actor||!bossPortal||busy||modal||
     d.stage!=5||d.placed!=7||d.finalEncounterSeen||LobbyOpening.IsActive||LobbyReturnArrival.IsActive||Portal.LobbyLeaving)return false;
  bossPortal.GetWalkingPath(At("Ritual",actor.position),out var gate,out _,out var forward);
  var delta=Vector3.ProjectOnPlane(gate-actor.position,Vector3.up);
  if(!atThreshold && (delta.sqrMagnitude>25f||Vector3.Dot(delta,forward)<0))return false;
  StartCoroutine(FinalEncounter(gate,forward));
  return true;
 }

 static Vector3 GateFloor(Vector3 position){
  if(Physics.Raycast(position+Vector3.up*.65f,Vector3.down,out var hit,1.45f,~0,QueryTriggerInteraction.Ignore)
    && hit.normal.y>.6f)position.y=hit.point.y;
  return position;
 }

 static readonly string[] FinalLines={
  "Não faça isso!",
  "Não tenho tempo a perder! Você já me causou problemas demais!",
  "Não o destrua! Já não basta terem nos discriminado? Nós só queremos viver em paz e ter o direito de existir!",
  "CHEGA!",
  "E... espere!"
 };

 IEnumerator FinalEncounter(Vector3 gate,Vector3 forward){
  busy=true;
  Capture();
  int token=generation;
  var player=actor;
  var cc=player.GetComponent<CharacterController>();
  bool hadController=cc&&cc.enabled;
  if(cc)cc.enabled=false;
  var anim=player.GetComponentInChildren<Animator>();
  bool hasSpeed=anim&&anim.parameters.Any(p=>p.name=="Speed");
  bool hasMotion=anim&&anim.parameters.Any(p=>p.name=="MotionSpeed");
  Vector3 side=Vector3.Cross(Vector3.up,forward);
  gate.y=player.position.y;
  Vector3 block=GateFloor(gate-forward*1.8f);
  Vector3 stop=GateFloor(block-forward*1.55f);
  Vector3 start=player.position;
  Quaternion facing=Quaternion.LookRotation(forward),initial=player.rotation;
  bool completed=false;
  try{
   pluto=CreateWanderer(block+side*1.55f,Quaternion.LookRotation(-forward),1f);
   var npc=pluto.transform;
   if(anim&&anim.isHuman){
    shoveArm=anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
    shoveForearm=anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
   }
   if(!shoveArm)shoveArm=player.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name.EndsWith("RightArm"));
   if(!shoveForearm)shoveForearm=player.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name.EndsWith("RightForeArm"));
   if(!dialogueVoice){
    dialogueVoice=gameObject.AddComponent<AudioSource>();
    dialogueVoice.playOnAwake=false;dialogueVoice.spatialBlend=0;
    GamePreferences.RouteSoundtrack(dialogueVoice);
   }
   var clips=Enumerable.Range(1,5).Select(i=>Resources.Load<AudioClip>("PortalFinal/Fala"+i)).ToArray();
   nextButton.gameObject.SetActive(false);
   for(float t=0;t<.95f;t+=Time.unscaledDeltaTime){
    if(token!=generation||!player||!npc)yield break;
    float u=Mathf.SmoothStep(0,1,t/.95f);
    player.SetPositionAndRotation(Vector3.Lerp(start,stop,u),Quaternion.Slerp(initial,facing,u));
    if(hasSpeed)anim.SetFloat("Speed",Mathf.Sin(u*Mathf.PI)*2);
    if(hasMotion)anim.SetFloat("MotionSpeed",1f);
    npc.position=block+side*(1.55f*(1-u))+Vector3.up*(.05f*Mathf.Abs(Mathf.Sin(u*2*Mathf.PI)));
    if(camera){
     Vector3 focus=(stop+block)*.5f+Vector3.up*1.2f;
     Vector3 eye=focus+side*3.55f-forward*2.1f+Vector3.up*.5f;
     camera.transform.SetPositionAndRotation(Vector3.Lerp(cameraStart,eye,u),Quaternion.Slerp(cameraRotation,Quaternion.LookRotation(focus-eye),u));
    }
    yield return null;
   }
   player.SetPositionAndRotation(stop,facing);npc.position=block;
   if(hasSpeed)anim.SetFloat("Speed",0);
   dialoguePanel.SetActive(true);
   for(int i=0;i<5;i++){
    bool sun=i%2==1;
    speaker.text=sun?"SOL":"PLUTÃO";body.text=FinalLines[i];LayoutVoiceSubtitles();
    var clip=clips[i];
    dialogueVoice.clip=clip;
    if(clip)dialogueVoice.Play();
    float duration=clip?clip.length+.06f:new[]{1.8f,3.75f,7.1f,1.1f,1.4f}[i];
    Vector3 focus=(sun?stop:block)+Vector3.up*(sun?1.45f:1.25f);
    Vector3 eye=focus+side*1.35f+forward*(sun?1.72f:-1.72f)+Vector3.up*.12f;
    if(i>=3){
     focus=block+Vector3.up*1.07f-forward*.25f;
     eye=focus+side*3.8f-forward*1.7f+Vector3.up*.65f;
    }
    for(float t=0;t<duration;t+=Time.unscaledDeltaTime){
     if(token!=generation||!npc||!player)yield break;
     if(i>=3){
      float beat=i==3?t:1.2f+t;
      float reach=Mathf.SmoothStep(0,1,(beat-.23f)/.32f);
      float impact=Mathf.Clamp01((beat-.51f)/.54f);
      float recoil=1-(1-impact)*(1-impact);
      shoveWeight=reach*(1-Mathf.SmoothStep(0,1,(beat-.64f)/.37f));
      shoveDirection=(forward+side*(.14f+recoil*.9f)-Vector3.up*.16f).normalized;
      player.position=stop+forward*(.85f*reach+(i==4?Mathf.Min(t,1f)*.87f:0));
      player.rotation=facing*Quaternion.Euler(0,-18*shoveWeight,0);
      if(hasSpeed)anim.SetFloat("Speed",i==4?1.3f:Mathf.Sin(reach*Mathf.PI)*1.8f);
      npc.position=block+side*(1.46f*recoil)+forward*(.22f*recoil)+Vector3.up*(.075f*Mathf.Sin(impact*Mathf.PI));
      npc.rotation=Quaternion.LookRotation(-forward-side*recoil)*Quaternion.Euler(-12*Mathf.Sin(impact*Mathf.PI),0,19*Mathf.Sin(impact*Mathf.PI));
     }
     if(camera){
      camera.transform.position=Vector3.Lerp(eye,focus,.08f*t/duration);
      camera.transform.LookAt(focus);
     }
     yield return null;
    }
   }
   CampaignProgress26.Data.finalEncounterSeen=true;
   CampaignProgress26.Save();
   completed=true;
  }finally{
   if(player&&cc)cc.enabled=hadController;
   if(token==generation){
    shoveWeight=0;shoveArm=shoveForearm=null;
    if(hasSpeed&&anim)anim.SetFloat("Speed",0);
    StopVoicedDialogue();dialoguePanel.SetActive(false);nextButton.gameObject.SetActive(true);
    if(camera){cameraStart=camera.transform.position;cameraRotation=camera.transform.rotation;}
    Restore();busy=false;
   }
  }
  if(completed&&bossPortal)bossPortal.EnterAfterEncounter();
 }

 void PoseShove(){
  if(shoveWeight<=0||!shoveArm||!shoveForearm)return;
  var current=shoveForearm.position-shoveArm.position;
  shoveArm.rotation=Quaternion.Slerp(shoveArm.rotation,Quaternion.FromToRotation(current,shoveDirection)*shoveArm.rotation,shoveWeight);
  if(shoveForearm.childCount>0){
   current=shoveForearm.GetChild(0).position-shoveForearm.position;
   shoveForearm.rotation=Quaternion.Slerp(shoveForearm.rotation,Quaternion.FromToRotation(current,shoveDirection)*shoveForearm.rotation,shoveWeight);
  }
 }

 void Update(){AnimatePickup();if(marsInput!=null)return;earthAction = null;if(earthActionButton)earthActionButton.interactable = false;if(sceneName=="menu"||sceneName=="Loading"||sceneName=="Level Boss"||VenusKeyInventoryHUD.BlocksGameplay){objectivePanel.gameObject.SetActive(false);hint.text="";return;}UpdateObjectivePanel();if(modal){UpdateVoicedDialogue();if(closing)return;if(voicedTurns!=null){LayoutVoiceSubtitles();HandleDialogueInput();return;}bool reading=letterPose||speaker.text=="CARTA DOS HABITANTES"||speaker.text==LobbyLegendTitle||speaker.text==UranusLetterTitle||speaker.text==MarsLetterTitle;var box=(RectTransform)dialoguePanel.transform;float bodyHeight=reading?Mathf.Max(125,body.preferredHeight):210;float boxHeight=reading?bodyHeight+190:430;box.sizeDelta=new Vector2(1140,boxHeight);box.anchoredPosition=new Vector2(0,reading?boxHeight*.5f+100:245);speaker.rectTransform.sizeDelta=new Vector2(1020,64);speaker.rectTransform.anchoredPosition=new Vector2(0,reading?boxHeight*.5f-55:145);body.rectTransform.anchoredPosition=new Vector2(0,reading?-5:10);body.rectTransform.sizeDelta=new Vector2(1020,bodyHeight);((RectTransform)nextButton.transform).anchoredPosition=new Vector2(0,reading?-boxHeight*.5f+48:-160);HandleDialogueInput();return;}if(busy||Time.timeScale<=0||Terra2IntroCutscene.IsActive){hint.text="";return;}if(!actor)actor=FindActor();if(!actor)return;
  if (BeginFinalEncounter()) return;
  if (OnRelicVisit && Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame
      && !VenusStructureDoor.HasPendingArrival && !VenusCoreSequence19.IsCinematic
      && !Terra2MoleculePuzzle.AnyOpen && !VenusLabRiddle.ModalOpen)
  {
   CampaignProgress26.Save();
   LobbyReturnArrival.PrepareReturn(sceneName.Contains("Venus") ? "FaseVenus" : sceneName);
   Load(CampaignProgress26.ArtifactLobby);
   return;
  }
  if (TryEarthEncounter()) return;
  if(Time.unscaledTime>=nextPoll){nextPoll=Time.unscaledTime+.25f;foreach(var item in interactables)if(item.go)item.go.SetActive(item.visible());CheckCompletion();}
  float best=sceneName=="TerraCorrigida"?Mathf.Max(3.2f,actor.lossyScale.y*2.1f):3.2f;int nearest=-1;for(int i=0;i<interactables.Count;i++){var item=interactables[i];if(!item.go||!item.go.activeInHierarchy)continue;float dist=Vector3.Distance(actor.position,item.go.transform.position);if(CampaignProgress26.IsLobby(sceneName)&&item.go.name.StartsWith("Altar ")&&dist>1.95f)continue;if(dist<best){best=dist;nearest=i;}}
  if(sceneName == "TerraCorrigida" && nearest >= 0)
  {
   earthAction = interactables[nearest].action;
   earthActionButton.gameObject.SetActive(true);
   earthActionButton.interactable = true;
   earthActionButton.GetComponentInChildren<TextMeshProUGUI>().text = interactables[nearest].prompt;
  }
  if (earthAction == null) earthActionButton.gameObject.SetActive(false);
  string prompt = nearest >= 0 && sceneName != "TerraCorrigida" ? interactables[nearest].prompt : "";
  hint.text = Time.unscaledTime < noticeUntil ? notice : prompt;
  if (nearest >= 0 && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
   interactables[nearest].action();
 }
 void CheckCompletion(){var d=CampaignProgress26.Data;if(d.stage==0&&sceneName=="FaseVenus"&&d.letterRead&&VenusCoreSequence19.Activated&&!VenusCoreSequence19.IsCinematic){d.stage=1;CampaignProgress26.Save();}
  if(sceneName=="FaseMarte"&&!marsOffered){var dialogue=UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include).FirstOrDefault(x=>x&&x.GetType().Name=="GuardianCalmingDialogue");if(dialogue&&Flag(dialogue,"IsPacified")&&!Flag(dialogue,"IsOpen")){MarsDeliveryFinished();}}}
 static bool Flag(MonoBehaviour value,string property)=>value.GetType().GetProperty(property)?.GetValue(value) is bool b&&b;
 public static bool TryRoute(Portal portal,out string target){target=portal.nomeDaCena;if(!Instance)return true;if(ModalOpen)return false;var d=CampaignProgress26.Data;string source=portal.gameObject.scene.name;
  if(CampaignProgress26.IsLobby(source)){
   if(d.stage>=4&&target=="FaseJupiter")target="Jupiter_Arena";
   if (target == "FaseVenus" && d.stage<4 && !Instance.lobbyLegendCollected)
   {
    Instance.Notify("Recolha a Lenda do Vazio no antigo portal do santuário antes de ir a Vênus.");
    return false;
   }
   if (target == "FaseVenus" && d.stage<4 && !Instance.uranusLetterRead)
   {
    Instance.Notify("Leia a carta de Urano ao lado da Lenda do Vazio antes de ir a Vênus.");
    return false;
   }
   if(IsFinalPortal(portal)){target="Level Boss";if(d.stage==5&&d.placed==7&&!d.finalEncounterSeen){Instance.BeginFinalEncounter(true);return false;}if(d.stage!=5||d.placed!=7){Instance.Notify("Reúna os três artefatos e conclua o ritual no centro do lobby.");return false;}if(!Application.CanStreamedLevelBeLoaded(target)){Instance.Notify("O confronto final ainda não está disponível. Sua jornada foi salva.");return false;}return true;}if(!CampaignProgress26.AllowedLobby(target,d.stage)){Instance.Notify("Siga a ordem da jornada: "+Instance.Destination()+".");return false;}return true;}
  if(source=="TerraCorrigida" && d.stage<3)
  {
   if(d.NeedsWanderer) { Instance.Notify("Vá até a entrada do templo após a purificação."); return false; }
   target=EarthDestination;
   return true;
  }
  if(source=="FaseTerra2" && d.stage<4)
  {
   if(d.stage<2) return false;
   target=EarthDestination;
   return true;
  }
  if (source == "Jupiter_Arena" && target == "FaseMarte" && d.stage<4)
  {
   if (d.stage < 3)
   {
    d.stage = 3;
    CampaignProgress26.Save();
   }
   return true;
  }
  if(source=="FaseJupiter"&&d.stage<4){if(d.jupiterRelays!=7){Instance.Notify("Restaure os três selos orbitais de Júpiter.");return false;}d.stage=3;CampaignProgress26.Save();target="FaseMarte";return true;}
  if(d.stage>=4&&!CampaignProgress26.IsLobby(source)){target=CampaignProgress26.LobbyScene;LobbyReturnArrival.PrepareReturn(source);return true;}return true;
 }
 public static bool CanActivateVenusCore()=>!Instance||CampaignProgress26.Data.stage!=0||CampaignProgress26.Data.letterRead;
 public void Notify(string message){notice=message;noticeUntil=Time.unscaledTime+3.5f;}
 void Load(string target){if(busy)return;busy=true;PlayerPrefs.SetString("ProximaCena",target);VenusTunnelFade.Begin(Application.CanStreamedLevelBeLoaded("Loading")?"Loading":target);}
 string Destination()=>new[]{"Vênus","Terra","Júpiter","Marte","os três artefatos","o Buraco Negro"}[CampaignProgress26.Data.stage];
 void UpdateObjectivePanel()
 {
  bool show = !sceneName.Contains("Venus") && !modal && !busy && Time.timeScale > 0
   && !Terra2MoleculePuzzle.AnyOpen && !VenusLabRiddle.ModalOpen;
  objectivePanel.gameObject.SetActive(show);
  if (!show) return;

  float canvasScale = Mathf.Max(.01f, ui.scaleFactor);
  float availableWidth = ((RectTransform)ui.transform).rect.width;
  Vector2 corner = sceneName is "FaseJupiter" or "Jupiter_Arena" ? new Vector2(.94f, .94f) : Vector2.one;
  objectivePanel.anchorMin = objectivePanel.anchorMax = corner;
  float width = Mathf.Min(Mathf.Max(440f, 260f / canvasScale), availableWidth * .62f);
  float fontSize = Mathf.Max(27f, 15f / canvasScale) * GamePreferences.TextMultiplier;
  if (!Mathf.Approximately(objective.fontSize, fontSize)) objective.fontSize = fontSize;

  string message = Objective();
  if (lastObjectiveMessage == message && Mathf.Approximately(measuredObjectiveFontSize, fontSize)
      && Mathf.Approximately(measuredObjectiveWidth, width)) return;
  lastObjectiveMessage = message;
  measuredObjectiveFontSize = fontSize;
  measuredObjectiveWidth = width;
  int headingEnd = message.IndexOf('\n');
  objective.text = headingEnd < 0 ? message
   : "<b>" + message.Substring(0, headingEnd) + "</b>" + message.Substring(headingEnd);

  const float padding = 16f;
  float needed = objective.GetPreferredValues(objective.text, width - padding * 2f, Mathf.Infinity).y;
  objectivePanel.sizeDelta = new Vector2(width, Mathf.Max(140f, Mathf.Ceil(needed) + padding * 2f));
 }

 string Objective(){var d=CampaignProgress26.Data;
  if(d.stage==4 || OnRelicVisit)return SearchHint();
  if(d.stage==5)return "Aproxime-se do portal do Buraco Negro.";
  if (sceneName == "FaseMarte") return "Desvie dos ataques e tente conversar com Marte";
  if (sceneName is "FaseJupiter" or "Jupiter_Arena")
   return "JÚPITER\nVá até o grande sábio buscar conselhos e ajuda, desvie dos ataques";
  if (CampaignProgress26.IsLobby(sceneName) && d.stage == 0 && uranusLetterRead)
   return "Vá até Vênus oferecer apoio, e procurar por algo que possa ajudar a encontrar a Lua";
  if (CampaignProgress26.IsLobby(sceneName) && !lobbyLegendCollected)
   return "LENDA DO VAZIO\nO que é aquilo brilhando no portal vazio? Será uma carta? Vá até lá e descubra";
  if (CampaignProgress26.IsLobby(sceneName) && !uranusLetterRead)
   return "CARTA DE URANO\nLeia a carta ao lado da Lenda do Vazio.";
  if (sceneName == "TerraCorrigida" && d.stage < 3)
  {
   if (!d.NeedsWanderer) return "TERRA\nAtravesse o portal para buscar ajuda em Júpiter. Depois, siga para Marte.";
   return d.CanMeetWanderer(TerraReady()) ? "TERRA\nVá até o portal para o próximo reino buscar ajuda." :
    "TERRA\nResolva a mesa à esquerda, passe pela zona elétrica e purifique a água.";
  }


  return d.stage switch{0=>"VÊNUS\nLeia a carta e restaure o núcleo do reino.",1=>"TERRA\nConclua a purificação e vá até o portal do templo.",2=>"JÚPITER\nRestaure os selos orbitais: "+Count(d.jupiterRelays)+" / 3. Depois, siga para Marte.",3=>"MARTE\nConclua o desafio da arena e ouça a missão de Marte.",4=>SearchHint(),_=>"BURACO NEGRO\n"+"Aproxime-se do portal."};}
 public void Dialogue(string title,string[] text,Action finished,Transform focus=null){if(modal||busy)return;actor=actor?actor:FindActor();Capture();OpenDialogue(title,text,finished);if(focus&&actor){var facing=Vector3.ProjectOnPlane(actor.position-focus.position,Vector3.up);if(facing.sqrMagnitude>.01f)focus.rotation=Quaternion.LookRotation(facing);}if(camera&&focus){Vector3 delta=Vector3.ProjectOnPlane(focus.position-actor.position,Vector3.up).normalized;cameraEnd=(Vector3.Distance(actor.position,focus.position)>8?focus.position-delta*3:actor.position-delta*2)+Vector3.Cross(Vector3.up,delta)*2+Vector3.up*1.8f;cameraEnd=ClearDialogueEye(focus.position+Vector3.up*1.25f,cameraEnd);StartCoroutine(DialogueCamera(focus));}}
 const string JupiterVoicePath = "Audio/DialogoJupiter/";
 sealed class VoicedTurn
 {
     public string Speaker;
     public AudioClip Clip;
     public readonly List<(float start, string text)> Cues = new();
 }

 AudioSource dialogueVoice;
 List<VoicedTurn> voicedTurns;
 int voiceTurnIndex, voiceCueIndex;
 double voiceStart, voiceEnd;
 Transform jupiterDialogueGuardian;
 Vector3 shotFrom, shotTo, shotFocus;

 internal bool JupiterIsSpeaking(Transform guardian) => voicedTurns != null
     && jupiterDialogueGuardian == guardian && voicedTurns[voiceTurnIndex].Speaker == "JÚPITER";

 internal bool PlayJupiterTruce(Transform guardian, Action finished)
 {
     if (ModalOpen) return false;
     var subtitles = Resources.Load<TextAsset>(JupiterVoicePath + "Legendas");
     if (!subtitles) return false;

     var turns = new List<VoicedTurn>();
     foreach (string row in subtitles.text.Split('\n'))
     {
         if (string.IsNullOrWhiteSpace(row)) continue;
         var fields = row.TrimEnd('\r').Split('\t');
         if (fields.Length != 3 || !float.TryParse(fields[1], System.Globalization.NumberStyles.Float,
                 System.Globalization.CultureInfo.InvariantCulture, out float start))
             return false;
         if (turns.Count == 0 || turns[turns.Count - 1].Speaker != fields[0])
         {
             turns.Add(new VoicedTurn
             {
                 Speaker = fields[0],
                 Clip = Resources.Load<AudioClip>(JupiterVoicePath + (turns.Count + 1).ToString("00"))
             });
         }
         turns[turns.Count - 1].Cues.Add((start, fields[2]));
     }
     if (turns.Count == 0) return false;

     actor = actor ? actor : FindActor();
     if (!actor || !guardian) return false;
     Capture();
     busy = true;
     StartCoroutine(BeginJupiterConversation(guardian, turns, finished, generation));
     return true;
 }

 IEnumerator BeginJupiterConversation(Transform guardian, List<VoicedTurn> turns, Action finished, int token)
 {
     var movement = actor.GetComponent<StarterAssets.ThirdPersonController>();
     var controller = actor.GetComponent<CharacterController>();
     var animator = actor.GetComponentInChildren<Animator>();
     if (movement) movement.ResetInteractionLocomotion();
     jupiterDialogueGuardian = guardian;
     Vector3 facing = Vector3.ProjectOnPlane(guardian.position - actor.position, Vector3.up);
     if (facing.sqrMagnitude > .1f)
     {
         actor.rotation = Quaternion.LookRotation(facing);
         guardian.rotation = Quaternion.LookRotation(-facing);
     }
     if (controller && controller.enabled)
     {
         Vector3 direction = facing.normalized;
         float distance = Mathf.Clamp(facing.magnitude - 3.4f, 0f, 1.65f);
         float moved = 0f;
         for (float t = 0f; t < .7f && moved < distance && token == generation && actor; t += Time.unscaledDeltaTime)
         {
             float step = distance * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t + Time.unscaledDeltaTime) / .7f));
             Vector3 next = actor.position + direction * (step - moved);
             Vector3 probe = next + direction * Mathf.Min(.28f, distance - moved);
             if (!Physics.Raycast(probe + Vector3.up * .4f, Vector3.down, out var ground, .85f, ~0, QueryTriggerInteraction.Ignore)
                 || ground.normal.y < .7f) break;
             if (animator) animator.SetFloat("Speed", 2f, .08f, Time.unscaledDeltaTime);
             controller.Move(direction * (step - moved) + Vector3.down * (2f * Time.unscaledDeltaTime));
             moved = step;
             yield return null;
         }
     }

     if (token != generation) yield break;
     if (!actor || !guardian)
     {
         Restore();
         busy = false;
         yield break;
     }
     if (controller && controller.enabled) controller.Move(Vector3.down * .22f);
     if (movement) movement.ResetInteractionLocomotion();
     StartVoices(turns, finished);
 }

 void StartVoices(List<VoicedTurn> turns, Action finished)
 {
     OpenDialogue(turns[0].Speaker, new[] { turns[0].Cues[0].text }, finished);
     busy = false;
     if (!dialogueVoice)
     {
         dialogueVoice = gameObject.AddComponent<AudioSource>();
         dialogueVoice.playOnAwake = false;
         dialogueVoice.spatialBlend = 0f;
         GamePreferences.RouteSoundtrack(dialogueVoice);
     }
     voicedTurns = turns;
     voiceTurnIndex = 0;
     BeginVoiceTurn();
 }

 void BeginVoiceTurn()
 {
     var turn = voicedTurns[voiceTurnIndex];
     speaker.text = turn.Speaker;
     body.text = turn.Cues[0].text;
     nextLabel.text = voiceTurnIndex == voicedTurns.Count - 1 ? "Concluir" : "Pular fala";
     voiceCueIndex = 0;
     if (earthConversation) FrameEarth(turn.Speaker == "SOL");
     else FrameJupiterDialogue(turn.Speaker == "JÚPITER");
     dialogueVoice.Stop();
     dialogueVoice.clip = turn.Clip;
     voiceStart = AudioSettings.dspTime + .06;
     voiceEnd = voiceStart + (turn.Clip ? turn.Clip.length : turn.Cues[turn.Cues.Count - 1].start + 4f) + .22;
     if (turn.Clip) dialogueVoice.PlayScheduled(voiceStart);
 }

 // Marte.Runtime is a separate assembly. The encounter supplies its input callback on opening.
 Action<int> marsInput;
 Button[] marsOptions;
 [UnityEngine.Scripting.Preserve]
 void BeginMarsPanel(Action<int> input)
 {
     if(modal)return;
     marsInput=input;
     if(marsOptions==null){
         marsOptions=new Button[2];
         for(int i=0;i<2;i++){
             int index=i;
             var b=Instantiate(nextButton,dialoguePanel.transform);
             b.name="Resposta "+(i+1);
             b.onClick=new Button.ButtonClickedEvent();
             b.onClick.AddListener(()=>marsInput?.Invoke(index));
             b.navigation=new Navigation{mode=Navigation.Mode.None};
             b.GetComponentInChildren<TextMeshProUGUI>().alignment=TextAlignmentOptions.MidlineLeft;
             marsOptions[i]=b;
         }
     }
     objectivePanel.gameObject.SetActive(false);
     hint.text="";
 }
 [UnityEngine.Scripting.Preserve]
 void RenderMarsPanel(string[] info)
 {
     if(marsInput==null)return;
     dialoguePanel.SetActive(true);
     bool choosing=info.Length==4;
     speaker.text=info[0];
     body.text=info[1];
     nextButton.gameObject.SetActive(!choosing);
     nextLabel.text=info[2];
     LayoutVoiceSubtitles();
     var box=(RectTransform)dialoguePanel.transform;
     float width=box.sizeDelta.x-88;
     float row=60;
     for(int i=0;i<2;i++){
         var b=marsOptions[i];
         b.gameObject.SetActive(choosing);
         if(!choosing)continue;
         var label=b.GetComponentInChildren<TextMeshProUGUI>();
         label.text="  "+(i+1)+".  "+info[i+2];
         row=Mathf.Max(row,label.GetPreferredValues(label.text,width-12,Mathf.Infinity).y+20);
     }
     if(!choosing)return;
     float height=88+2*row;
     box.sizeDelta=new Vector2(width+88,height);
     box.anchoredPosition=new Vector2(0,((RectTransform)ui.transform).rect.height*.075f+height*.5f);
     speaker.rectTransform.anchoredPosition=new Vector2(0,height*.5f-30);
     for(int i=0;i<2;i++){
         var r=(RectTransform)marsOptions[i].transform;
         r.sizeDelta=new Vector2(width,row);
         r.anchoredPosition=new Vector2(0,height*.5f-60-row*.5f-i*(row+8));
     }
 }
 [UnityEngine.Scripting.Preserve]
 void SelectMarsOption(int selected)
 {
     if(marsInput==null||marsOptions==null)return;
     for(int i=0;i<marsOptions.Length;i++){
         var item=marsOptions[i];
         if(!item)continue;
         var background=item.GetComponent<Image>();
         if(background)background.color=i==selected?new Color(.30f,.19f,.07f):Color.black;
     }
 }
 [UnityEngine.Scripting.Preserve]
 void EndMarsPanel()
 {
     if(marsInput==null)return;
     marsInput=null;
     foreach(var b in marsOptions)b.gameObject.SetActive(false);
     nextButton.gameObject.SetActive(true);
     dialoguePanel.SetActive(false);
 }

 internal void ShowFinalPanel(string name, string message, string action, Action<int> advance)
 {
     if(marsInput==null) BeginMarsPanel(advance);
     RenderMarsPanel(new[]{name,message,action});
     nextButton.gameObject.SetActive(action.Length>0);
 }
 internal bool FinalButtonContains(Vector2 point) =>
     nextButton.gameObject.activeInHierarchy &&
     RectTransformUtility.RectangleContainsScreenPoint((RectTransform)nextButton.transform,point);
 internal void HideFinalPanel() => EndMarsPanel();
 void LayoutVoiceSubtitles()
 {
     var canvasRect = ((RectTransform)ui.transform).rect;
     var box = (RectTransform)dialoguePanel.transform;
     float width = Mathf.Min(1100f, canvasRect.width * .8f);
     float textWidth = width - 88f;
     float bodyHeight = Mathf.Max(52f, Mathf.Ceil(body.GetPreferredValues(body.text, textWidth, Mathf.Infinity).y) + 6f);
     float height = bodyHeight + 125f;
     box.sizeDelta = new Vector2(width, height);
     box.anchoredPosition = new Vector2(0f, canvasRect.height * .075f + height * .5f);
     speaker.rectTransform.sizeDelta = new Vector2(textWidth, 45f);
     speaker.rectTransform.anchoredPosition = new Vector2(0f, height * .5f - 28f);
     body.rectTransform.sizeDelta = new Vector2(textWidth, bodyHeight);
     body.rectTransform.anchoredPosition = new Vector2(0f, height * .5f - 54f - bodyHeight * .5f);
     ((RectTransform)nextButton.transform).anchoredPosition = new Vector2(0f, -height * .5f + 35f);
 }

 void FrameJupiterDialogue(bool guardianSpeaks)
 {
     if (!camera) return;
     Vector3 axis = Vector3.ProjectOnPlane(jupiterDialogueGuardian.position - actor.position, Vector3.up);
     if (axis.sqrMagnitude < .1f) axis = actor.forward;
     axis.Normalize();
     Vector3 side = Vector3.Cross(Vector3.up, axis);
     bool wide = !guardianSpeaks && voiceTurnIndex == voicedTurns.Count - 1;
     camera.fieldOfView = wide ? 51f : 45f;
     Vector3 offset;
     if (wide)
     {
         shotFocus = Vector3.Lerp(actor.position, jupiterDialogueGuardian.position, .5f) + Vector3.up * 3.08f;
         offset = side * Mathf.Max(9.4f, Vector3.Distance(actor.position, jupiterDialogueGuardian.position) * 1.18f)
             - axis * 2.3f + Vector3.up * 1.15f;
     }
     else if (guardianSpeaks)
     {
         shotFocus = jupiterDialogueGuardian.position + Vector3.up * 3.82f;
         offset = -axis * 4.45f + side * .94f + Vector3.up * .68f;
     }
     else
     {
         shotFocus = actor.position + Vector3.up * 1.25f;
         offset = axis * 2.9f + side * 1.5f + Vector3.up * .35f;
     }
     shotFrom = FindJupiterDialogueEye(offset, wide, guardianSpeaks);
     Vector3 driftEnd = Vector3.Lerp(shotFrom, shotFocus, .1f) + side * .25f;
     shotTo = CanSeeJupiterDialogue(driftEnd, wide, guardianSpeaks)
         && !Physics.CheckSphere(driftEnd, .24f, ~0, QueryTriggerInteraction.Ignore) ? driftEnd : shotFrom;
     camera.transform.position = shotFrom;
     camera.transform.LookAt(shotFocus);
 }

 Vector3 FindJupiterDialogueEye(Vector3 offset, bool wide, bool guardianSpeaks)
 {
     // Keep the arena pillars out of the sight lines to the speakers.
     for (int i = 0; i < 9; i++)
     {
         int side = (i + 1) / 2 * (i % 2 == 0 ? -1 : 1);
         Vector3 eye = shotFocus + Quaternion.AngleAxis(side * (guardianSpeaks ? 11f : 22.5f), Vector3.up) * offset;
         if (!Physics.CheckSphere(eye, .24f, ~0, QueryTriggerInteraction.Ignore)
             && CanSeeJupiterDialogue(eye, wide, guardianSpeaks)) return eye;
     }
     return ClearDialogueEye(shotFocus, shotFocus + offset);
 }

 bool CanSeeJupiterDialogue(Vector3 eye, bool wide, bool guardianSpeaks)
 {
     return (!wide && guardianSpeaks || HasDialogueSight(eye, actor, 1.35f))
         && (!wide && !guardianSpeaks || HasDialogueSight(eye, jupiterDialogueGuardian, 4.38f));
 }

 static bool HasDialogueSight(Vector3 eye, Transform subject, float height)
 {
     Vector3 focus = subject.position + Vector3.up * height;
     return !Physics.Linecast(eye, focus, out var hit, ~0, QueryTriggerInteraction.Ignore)
         || hit.transform.IsChildOf(subject);
 }

 void UpdateVoicedDialogue()
 {
     if (voicedTurns == null || closing) return;
     double now = AudioSettings.dspTime;
     if (now >= voiceEnd)
     {
         AdvanceVoiceTurn();
         return;
     }
     if (camera && (jupiterDialogueGuardian || earthConversation))
     {
         float drift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((float)((now - voiceStart) / (voiceEnd - voiceStart))));
         camera.transform.position = Vector3.Lerp(shotFrom, shotTo, drift);
         camera.transform.LookAt(shotFocus);
     }
     var cues = voicedTurns[voiceTurnIndex].Cues;
     while (voiceCueIndex + 1 < cues.Count && now - voiceStart >= cues[voiceCueIndex + 1].start)
         body.text = cues[++voiceCueIndex].text;
 }

 void AdvanceVoiceTurn()
 {
     if (++voiceTurnIndex < voicedTurns.Count)
     {
         BeginVoiceTurn();
         return;
     }
     StopVoicedDialogue();
     closing = true;
     if (earthConversation) StartCoroutine(FleeIntoTemple(generation));
     else StartCoroutine(CloseDialogue());
 }

 void StopVoicedDialogue()
 {
     voicedTurns = null;
     jupiterDialogueGuardian = null;
     if (!dialogueVoice) return;
     dialogueVoice.Stop();
     dialogueVoice.clip = null;
 }

 void OpenDialogue(string title, string[] text, Action finished)
 {
     lines = text; line = 0; after = finished; modal = true; closing = false;
     speaker.text = title; body.text = lines[0]; nextLabel.text = lines.Length > 1 ? "Continuar" : "Concluir";
     dialoguePanel.SetActive(true);
 }
 static Vector3 ClearDialogueEye(Vector3 focus,Vector3 desired){var offset=desired-focus;var best=desired;float score=float.NegativeInfinity;for(int i=0;i<16;i++){var candidate=focus+Quaternion.Euler(0,i*22.5f,0)*offset;var delta=candidate-focus;float clearance=delta.magnitude;if(Physics.SphereCast(focus,.2f,delta.normalized,out var hit,clearance,~0,QueryTriggerInteraction.Ignore))clearance=Mathf.Max(.25f,hit.distance-.2f);var eye=focus+delta.normalized*clearance;float value=clearance-Vector3.Distance(candidate,desired)*.12f;if(Physics.CheckSphere(eye,.18f,~0,QueryTriggerInteraction.Ignore))value-=20;if(value>score){score=value;best=eye;}}return best;}
 IEnumerator DialogueCamera(Transform focus){for(float t=0;t<.5f&&modal&&!closing;t+=Time.unscaledDeltaTime){if(camera&&focus){camera.transform.position=Vector3.Lerp(cameraStart,cameraEnd,Mathf.SmoothStep(0,1,t/.5f));camera.transform.LookAt((Vector3.Distance(actor.position,focus.position)>8?focus.position:Vector3.Lerp(actor.position,focus.position,.65f))+Vector3.up*1.25f);}yield return null;}}
 void HandleDialogueInput()
 {
  var keyboard = Keyboard.current;
  if (closing || keyboard == null) return;
  if (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
   Next();
 }

 void Next(){if(marsInput!=null){marsInput(-1);return;}if(!modal||closing)return;if(voicedTurns!=null){AdvanceVoiceTurn();return;}line++;if(line>=lines.Length){closing=true;StartCoroutine(CloseDialogue());}else{body.text=lines[line];nextLabel.text=line==lines.Length-1?(speaker.text==LobbyLegendTitle && !lobbyLegendCollected?"Guardar lenda":(speaker.text==UranusLetterTitle||speaker.text==MarsLetterTitle)?"Guardar carta":letterPose?"Guardar carta":"Concluir"):"Continuar";}}
 IEnumerator CloseDialogue(){dialoguePanel.SetActive(false);float duration=letterPose ? .85f : .36f;if(letterPose)letterPose.Stand();var pos=camera?camera.transform.position:Vector3.zero;var rot=camera?camera.transform.rotation:Quaternion.identity;for(float t=0;t<duration;t+=Time.unscaledDeltaTime){if(camera){camera.transform.position=Vector3.Lerp(pos,cameraStart,t/duration);camera.transform.rotation=Quaternion.Slerp(rot,cameraRotation,t/duration);}yield return null;}Restore();modal=closing=false;var action=after;after=null;action?.Invoke();}
 void Capture(){frozen.Clear();foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))if(canvas!=ui&&canvas.renderMode!=RenderMode.WorldSpace&&canvas.gameObject.scene==SceneManager.GetActiveScene()){frozen[canvas]=canvas.enabled;canvas.enabled=false;}actor=actor?actor:FindActor();camera=Camera.main;originalTimeScale=Time.timeScale;cursorLock=Cursor.lockState;cursorVisible=Cursor.visible;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;if(actor){foreach(var b in actor.GetComponents<Behaviour>())if(b&&(b.GetType().Name=="ThirdPersonController"||b.GetType().Name=="SolPortableController"||b.GetType().Name=="Terra2Dodge"||b.GetType().Name=="SolPortableDodge"||b.GetType().Name=="SolPortablePush")){frozen[b]=b.enabled;b.enabled=false;}var animator=actor.GetComponent<Animator>();if(animator&&animator.parameters.Any(p=>p.name=="Speed"))animator.SetFloat("Speed",0);}if(camera){cameraStart=camera.transform.position;cameraRotation=camera.transform.rotation;cameraFov=camera.fieldOfView;foreach(var b in camera.GetComponents<Behaviour>())if(b&&(b.GetType().Name.Contains("FollowCamera")||b.GetType().Name=="SolPortableCamera"||b.GetType().Name.Contains("CameraCollision")||b.GetType().Name.Contains("CinemachineBrain"))){frozen[b]=b.enabled;b.enabled=false;}}}
 void Restore(){foreach(var item in frozen)if(item.Key)item.Key.enabled=item.Value;frozen.Clear();if(camera){camera.transform.SetPositionAndRotation(cameraStart,cameraRotation);camera.fieldOfView=cameraFov;}Time.timeScale=originalTimeScale>0?originalTimeScale:1;Cursor.lockState=cursorLock;Cursor.visible=cursorVisible;}
 void BuildUI(){var root=new GameObject("História / interface",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));root.transform.SetParent(transform,false);ui=root.GetComponent<Canvas>();ui.renderMode=RenderMode.ScreenSpaceOverlay;ui.sortingOrder=550;var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
  var earthButton = Panel(root.transform,"Ação da Terra",new Vector2(.5f,0),new Vector2(0,82),new Vector2(310,54),new Color(.24f,.16f,.045f,.96f));
  earthActionButton = earthButton.AddComponent<Button>();
  earthActionButton.targetGraphic = earthButton.GetComponent<Image>();
  var earthText = Label(earthButton.transform,"Ação",24,Color.white);
  Inset(earthText.rectTransform,4);
  earthActionButton.onClick.AddListener(() => earthAction?.Invoke());
  earthButton.SetActive(false);
  objectivePanel = (RectTransform)Panel(root.transform, "Objetivo da jornada", Vector2.one,
   new Vector2(-24f, -76f), new Vector2(440f, 140f), new Color(.025f, .02f, .015f, .9f)).transform;
  objectivePanel.pivot = Vector2.one;
  objectivePanel.anchoredPosition = new Vector2(-24f, -76f);
  objective = Label(objectivePanel, "Objetivo", 27, new Color(1f, .92f, .75f));
  objective.alignment = TextAlignmentOptions.TopLeft;
  Inset(objective.rectTransform, 16f);
  hint = Label(root.transform, "Interação", 26, Color.white);
  hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(.5f, 0f);
  hint.rectTransform.anchoredPosition = new Vector2(0f, 125f);
  hint.rectTransform.sizeDelta = new Vector2(1250f, 70f);
  dialoguePanel=Panel(root.transform,"Diálogo da campanha",new Vector2(.5f,0),new Vector2(0,245),new Vector2(1140,430),new Color(.025f,.02f,.015f,.98f));var frame=new GameObject("Moldura",typeof(RectTransform),typeof(CanvasRenderer),typeof(SettingsGoldFrame));frame.transform.SetParent(dialoguePanel.transform,false);Inset((RectTransform)frame.transform,0);frame.GetComponent<SettingsGoldFrame>().Thickness=3;frame.GetComponent<SettingsGoldFrame>().raycastTarget=false;
  speaker=Label(dialoguePanel.transform,"Nome",39,new Color(1,.86f,.58f));speaker.font=GameTypography.FontSdf(GameTypography.Title);speaker.rectTransform.anchoredPosition=new Vector2(0,145);speaker.rectTransform.sizeDelta=new Vector2(1020,64);body=Label(dialoguePanel.transform,"Fala",27,Color.white);body.rectTransform.anchoredPosition=new Vector2(0,10);body.rectTransform.sizeDelta=new Vector2(1020,210);body.alignment=TextAlignmentOptions.TopLeft;
  var button=Panel(dialoguePanel.transform,"Continuar diálogo",new Vector2(.5f,.5f),new Vector2(0,-160),new Vector2(330,56),Color.black);nextButton=button.AddComponent<Button>();nextButton.targetGraphic=button.GetComponent<Image>();nextLabel=Label(button.transform,"Texto",25,Color.white);Inset(nextLabel.rectTransform,4);nextButton.onClick.AddListener(Next);dialoguePanel.SetActive(false);objectivePanel.gameObject.SetActive(false);}
 static void Inset(RectTransform r,float value){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=Vector2.one*value;r.offsetMax=Vector2.one*-value;}
 static GameObject Panel(Transform parent,string name,Vector2 anchor,Vector2 pos,Vector2 size,Color color){var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=anchor;r.anchoredPosition=pos;r.sizeDelta=size;go.GetComponent<Image>().color=color;return go;}
 static TextMeshProUGUI Label(Transform parent, string name, int size, Color color)
 {
  var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
  label.transform.SetParent(parent, false);
  label.font = GameTypography.FontSdf(GameTypography.Body);
  label.fontSize = size;
  label.color = color;
  label.alignment = TextAlignmentOptions.Center;
  label.textWrappingMode = TextWrappingModes.Normal;
  label.raycastTarget = false;
  return label;
 }
 static GameObject Model(string resource,Vector3 pos){var prefab=Resources.Load<GameObject>("Campaign26/"+resource);if(!prefab){Debug.LogError("Modelo da campanha ausente: "+resource);return new GameObject(resource){transform={position=pos}};}return Instantiate(prefab,pos,Quaternion.identity);}
 const string MarsLetterTitle = "CARTA DE MARTE";
 static readonly string[] MarsPages = {
  "Há milênios, antes do surgimento da Lei da Órbita, os reinos e astros vagavam livremente pelo Universo, sem quaisquer limites. Porém, após uma maldição lançada pelas más escolhas da própria família real, Lactarys foi aprisionado dentro de suas fronteiras, condenado pela gravidade, pelo espaço e pelo tempo.",
  "Para quebrar essa maldição, existia uma chave secreta, dividida em três artefatos. Contudo, os objetos foram saqueados e desapareceram. Restaram apenas enigmas que revelam suas localizações, todos escondidos pelo reino de Lactarys. Encontrá-los e posicioná-los no altar da família real abrirá o portal para os limites do universo.",
  "“Não tenho passado, presente ou futuro, pois carrego os três em meu interior. Cada grão que cai é um instante perdido, uma lembrança que jamais retornará. Posso ser virado, mas nunca voltar atrás. Para me encontrar, siga até onde o calor domina os horizontes e onde não se encontra uma lua sequer.”",
  "“Mesmo invisível, sou capaz de governar tudo aquilo que existe. Mantenho os astros em seus caminhos e impeço que o mundo se perca no vazio. Dizem que foi revelada através de uma simples queda, quando um fruto despencou de seu abrigo e despertou a curiosidade de um grande pensador. Procure onde o conhecimento floresceu e onde uma descoberta mudou para sempre a forma de compreender o Universo.”",
  "“Círculos infinitos me rodeiam, cada órbita representa um caminho, sou retratado como o espaço, mas meu destino não está entre as estrelas. Siga até o maior dos planetas, onde tempestades eternas dançam sob uma imensidão de nuvens e dezenas de luas.”"
 };
 internal static string[] StoredMarsLetter => CampaignProgress26.Data.stage>=4 ? MarsPages : null;
 public static bool ReturningWithMarsLetter {get;private set;}
 [UnityEngine.Scripting.Preserve]
 void MarsDeliveryFinished(){
  if(sceneName!="FaseMarte"||marsOffered||modal||busy)return;
  marsOffered=true;
  GiveMarsLetter();
 }
 void GiveMarsLetter(){
  Dialogue(MarsLetterTitle,MarsPages,()=>{
   var d=CampaignProgress26.Data;
   d.stage=Mathf.Max(4,d.stage);
   CampaignProgress26.Save();
   ReturningWithMarsLetter=true;
   LobbyReturnArrival.PrepareReturn("FaseMarte");
   PlayerPrefs.SetString("ProximaCena",CampaignProgress26.ArtifactLobby);
   PlayerPrefs.Save();
   Time.timeScale=1;
   busy=true;
   SceneManager.LoadSceneAsync(Application.CanStreamedLevelBeLoaded("Loading")?"Loading":CampaignProgress26.ArtifactLobby);
  });
 }
 IEnumerator ShowRoyalAltar(Vector3 center,int token){
  yield return null;
  while(token==generation&&(LobbyOpening.IsActive||LobbyReturnArrival.IsActive||busy||modal))yield return null;
  if(token!=generation)yield break;
  busy=true;Capture();
  if(camera){
   var target=center+Vector3.up*1.08f;
   var axis=Vector3.ProjectOnPlane(cameraStart-center,Vector3.up);
   if(axis.sqrMagnitude<.1f)axis=Vector3.back;
   axis.Normalize();
   var side=Vector3.Cross(Vector3.up,axis);
   for(float elapsed=0;elapsed<4.6f&&token==generation;elapsed+=Time.unscaledDeltaTime){
    float blend=Mathf.SmoothStep(0,1,elapsed/.85f)*(1-Mathf.SmoothStep(0,1,(elapsed-3.55f)/1.05f));
    var eye=target+axis*9.5f+Vector3.up*5.6f+side*Mathf.Lerp(-2,2,elapsed/4.6f);
    camera.transform.SetPositionAndRotation(Vector3.Lerp(cameraStart,eye,blend),
     Quaternion.Slerp(cameraRotation,Quaternion.LookRotation(target-eye),blend));
    camera.fieldOfView=Mathf.Lerp(cameraFov,46,blend);
    yield return null;
   }
  }
  if(token!=generation)yield break;
  Restore();busy=false;
  Notify("Carta de Marte guardada. Pressione B para reler os enigmas.");
 }

 bool OnRelicVisit => CampaignProgress26.Data.stage >= 4 &&
   (sceneName=="FaseVenus" || sceneName.StartsWith("Venus_") ||
    sceneName=="TerraCorrigida" || sceneName=="Jupiter_Arena" || sceneName=="FaseJupiter");
 string SearchHint(){
  var d=CampaignProgress26.Data;
  if(OnRelicVisit){
   int index=sceneName=="TerraCorrigida"?1:sceneName.Contains("Venus")?0:2;
   string goal=Has(d.artifacts,1<<index) ? "Artefato recolhido." :
    index==1 ? "Procure a maçã perto da chegada." : "Procure a esfera na arena em trégua.";
   return goal+"\n[L] Voltar ao lobby dos artefatos";
  }
  return d.artifacts==7 ? "Leve os três artefatos ao altar da família real no lobby.\nPosicionados: "+Count(d.placed)+" / 3"
   : "Releia a carta de Marte [B] e siga os enigmas.\nEncontrados: "+Count(d.artifacts)+" / 3     No altar: "+Count(d.placed)+" / 3";
 }
 static readonly string[] RelicModels={"ReliquiaTempo","ReliquiaGravidade","ArmilarAberta"};
 static readonly Color[] RelicColors={new Color(1,.55f,.15f),new Color(1,.8f,.18f),new Color(.36f,.82f,1)};
 static GameObject Artifact(int index,Vector3 floor,float scale=1f){
  var root=new GameObject(CampaignProgress26.ArtifactName(index));
  root.transform.position=floor+Vector3.up*(.81f*scale);
  var model=Model(RelicModels[index],root.transform.position);
  model.transform.SetParent(root.transform,true);
  // Only the gameplay camera and the pickup's own light should render the relic.
  foreach(var view in model.GetComponentsInChildren<Camera>(true)) view.enabled=false;
  foreach(var lamp in model.GetComponentsInChildren<Light>(true)) lamp.enabled=false;
  // The Maya export includes a large construction cube around the apple.
  if(index==1){
   foreach(var r in model.GetComponentsInChildren<MeshRenderer>(true)){
    if(r.name=="pCube1" || (r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh && mf.sharedMesh.name=="pCube1")){
     r.enabled=false;
     continue;
    }
    r.gameObject.SetActive(true);
    r.enabled=true;
   }
  }
  var meshes=model.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled).ToArray();
  if(meshes.Length==0){Debug.LogError("Sem geometria: "+model.name);return root;}
  Bounds bounds=meshes[0].bounds;
  foreach(var r in meshes)bounds.Encapsulate(r.bounds);
  float factor=(index==1?.76f:1.08f)*scale/Mathf.Max(.001f,bounds.size.x,bounds.size.y,bounds.size.z);
  model.transform.localScale*=factor;
  model.transform.position=root.transform.position-(bounds.center-root.transform.position)*factor;
  var tint=RelicColors[index];
  var gold=Resources.Load<Material>("Campaign26/Ouro-do-eclipse");
  var blue=Resources.Load<Material>("Campaign26/Esfera-celeste");
  foreach(var r in meshes){
   var mats=r.sharedMaterials;
   for(int k=0;k<mats.Length;k++){
    string id=mats[k]?mats[k].name.ToLowerInvariant():"";
    Material source=index==2?blue:gold;
    if(index==0&&id.Contains("lambert2"))source=Resources.Load<Material>("Campaign26/Vidro");
    if(index==1&&(id.Contains("blinn2")||r.name=="polySurface2"))source=Resources.Load<Material>("Campaign26/Folha-dourada");
    if(!source)continue;
    var m=new Material(source);
    if(m.HasProperty("_EmissionColor")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",tint*.52f);}
    mats[k]=m;
   }
   r.sharedMaterials=mats;
  }
  var light=root.AddComponent<Light>();
  light.type=LightType.Point;light.color=tint;light.range=3.6f*scale;light.intensity=2.5f;light.shadows=LightShadows.None;
  return root;
 }
 GameObject pickup;
 Vector3 pickupOrigin;
 float pickupScale;
 void PlacePickup(int index,Vector3 floor){
  var d=CampaignProgress26.Data;
  int bit=1<<index;
  if(d.stage!=4||Has(d.artifacts,bit)||pickup)return;
  pickupScale=index==1?Mathf.Max(1,actor.lossyScale.y):1;
  pickup=Artifact(index,floor,pickupScale);
  pickupOrigin=pickup.transform.position;
  var item=pickup;
  Add(item,()=>Collect(index,item),"[E] Recolher artefato",()=>!Has(d.artifacts,bit));
 }
 void AnimatePickup(){
  if(!pickup||!pickup.activeSelf)return;
  float t=Time.time;
  pickup.transform.position=pickupOrigin+Vector3.up*(.10f*pickupScale*Mathf.Sin(2*t));
  pickup.transform.rotation=Quaternion.Euler(0,32*t,0);
  pickup.GetComponent<Light>().intensity=3f+Mathf.Sin(t*3f);
 }
 Vector3 RelicNearArrival(){
  float unit=Mathf.Max(1f, actor.lossyScale.y);
  Vector3 forward=Vector3.ProjectOnPlane(actor.forward,Vector3.up).normalized;
  foreach(float angle in new[]{0f,35f,-35f,70f,-70f,180f}){
   Vector3 dir=Quaternion.Euler(0,angle,0)*forward;
   Vector3 origin=actor.position+Vector3.up*unit;
   if(Physics.Raycast(origin,dir,4.5f*unit,~0,QueryTriggerInteraction.Ignore))continue;
   if(Physics.Raycast(origin+dir*(4.5f*unit),Vector3.down,out var hit,2f*unit,~0,QueryTriggerInteraction.Ignore)
      && hit.normal.y>.75f && Mathf.Abs(hit.point.y-actor.position.y)<.5f*unit)
    return hit.point;
  }
  return actor.position+forward*(1.6f*unit);
 }

 IEnumerator LocateRelic(int token){
  int index=sceneName switch{
   "FaseVenus" or "Venus_TorreCentral" => 0,
   "TerraCorrigida" => 1,
   "Jupiter_Arena" => 2,
   _ => -1
  };
  if(index<0 || Has(CampaignProgress26.Data.artifacts,1<<index))yield break;
  while(token==generation && (Terra2IntroCutscene.IsActive || !HasActiveLocomotion(actor))){
   yield return null;
   if(token==generation && !actor)actor=FindActor();
  }
  if(token!=generation)yield break;
  if(sceneName=="Venus_TorreCentral"){
   var seq=UnityEngine.Object.FindAnyObjectByType<VenusCoreSequence19>();
   if(seq && seq.standPoint){PlacePickup(0,seq.standPoint.position);yield break;}
  }
  if(index==2){
   var arena=UnityEngine.Object.FindAnyObjectByType<JupiterArenaBoss>();
   if(arena && arena.RelicReady){PlacePickup(2,arena.RelicPoint);yield break;}
  }
  PlacePickup(index,RelicNearArrival());
 }
 static GameObject NPC(Vector3 pos,string name){var g=Model("Plutao",pos);g.name=name;var anim=g.GetComponentInChildren<Animator>();if(anim){anim.applyRootMotion=false;foreach(var parameter in anim.parameters){if(parameter.name=="MotionSpeed")anim.SetFloat("MotionSpeed",1);if(parameter.name=="Speed")anim.SetFloat("Speed",0);if(parameter.name=="Grounded")anim.SetBool("Grounded",true);}}NormalizeNPC(g);WorldLabel(g.transform,name,new Vector3(0,2.2f,0));return g;}
 static void NormalizeNPC(GameObject g){var model=g.transform.Find("Personagem");if(!model)return;foreach(var a in model.GetComponentsInChildren<Animator>())a.Update(0);var bounds=new Bounds();bool found=false;foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>()){if(!r.enabled)continue;var mesh=new Mesh();r.BakeMesh(mesh);foreach(var vertex in mesh.vertices){var point=r.transform.TransformPoint(vertex);if(!found){bounds=new Bounds(point,Vector3.zero);found=true;}else bounds.Encapsulate(point);}Destroy(mesh);}if(!found||bounds.size.y<.1f)return;var wrapper=new GameObject("Escala de Plutao").transform;wrapper.SetParent(g.transform,false);model.SetParent(wrapper,true);float scale=1.85f/bounds.size.y;wrapper.localScale=Vector3.one*scale;wrapper.localPosition=Vector3.up*((g.transform.position.y-bounds.min.y)*scale);}
 static GameObject Paper(Vector3 pos)
 {
     Transform marker = Marker("Carta");
     if (marker && marker.childCount > 0) return marker.GetChild(0).gameObject;
     if (Physics.Raycast(pos + Vector3.up * .45f, Vector3.down, out var hit, 2f, ~0, QueryTriggerInteraction.Ignore))
         pos = hit.point + Vector3.up * .015f;
     return Model("Carta", pos);
 }
 static GameObject Pedestal(Vector3 pos,int index){var g=Model("Pedestal",pos);g.name="Altar "+(index+1);WorldLabel(g.transform,new[]{"Tempo","Gravidade","Espaço"}[index],new Vector3(0,2.35f,0));return g;}
 static GameObject Seal(Vector3 pos,int i){var g=Model("SeloOrbital",pos);g.name="Selo orbital "+(i+1);WorldLabel(g.transform,"SELO "+(i+1),new Vector3(0,1.8f,0));return g;}
 static void WorldLabel(Transform parent,string text,Vector3 offset){var go=new GameObject("Identificação",typeof(TextMesh));go.transform.SetParent(parent,false);go.transform.localPosition=offset;var label=go.GetComponent<TextMesh>();label.text=text;label.font=GameTypography.Subtitle;label.fontSize=44;label.characterSize=.035f;label.anchor=TextAnchor.MiddleCenter;label.color=new Color(1,.88f,.6f);if(label.font)label.GetComponent<MeshRenderer>().sharedMaterial=label.font.material;}
 void LateUpdate(){PoseShove();if(camera==null)camera=Camera.main;if(camera&&pluto)foreach(var label in pluto.GetComponentsInChildren<TextMesh>())label.transform.rotation=Quaternion.LookRotation(label.transform.position-camera.transform.position);if(camera)foreach(var item in interactables)if(item.go)foreach(var text in item.go.GetComponentsInChildren<TextMesh>())text.transform.rotation=Quaternion.LookRotation(text.transform.position-camera.transform.position);}
}

static class CampaignBitExtension26{public static bool Has(this int value,int bit)=>(value&bit)!=0;}
