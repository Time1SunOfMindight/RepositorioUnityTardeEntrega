using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using StarterAssets;

public sealed class GameMenuNavigation : MonoBehaviour
{
    GameObject canvas, panel; InGameSettingsPanel settings;
    Button resume, returnButton, settingsButton;
    bool paused, returning;
    float previousTimeScale;
    CursorLockMode previousLock;
    bool previousVisibility;
    readonly Dictionary<MonoBehaviour,Vector2> inputs=new Dictionary<MonoBehaviour,Vector2>();
    readonly List<MonoBehaviour> modalOwners=new List<MonoBehaviour>();
    public bool IsPaused => paused;
    public bool IsSettingsOpen => settings&&settings.gameObject.activeSelf;
    bool MarsModalActive(){foreach(var owner in modalOwners){if(!owner||!owner.isActiveAndEnabled)continue;foreach(var name in new[]{"IsFocused","IsCameraTransitioning","IsPlaying","IsActive"}){var property=owner.GetType().GetProperty(name);if(property!=null&&property.PropertyType==typeof(bool)&&(bool)property.GetValue(owner))return true;}}return false;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        GamePreferences.EnsureInitialized();
        new GameObject("Navegação do jogo").AddComponent<GameMenuNavigation>();
    }
    void Awake() { DontDestroyOnLoad(gameObject); }
    void OnEnable(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;if(Application.isPlaying&&SceneManager.GetActiveScene().isLoaded)Loaded(SceneManager.GetActiveScene(),LoadSceneMode.Single);}
    void OnDisable(){SceneManager.sceneLoaded-=Loaded;}
    void Loaded(Scene scene,LoadSceneMode mode)
    {
        if(mode==LoadSceneMode.Additive) return;
        if(canvas!=null) Destroy(canvas);
        paused=false; returning=false; inputs.Clear(); settings=null;panel=null;modalOwners.Clear();
        foreach(var root in scene.GetRootGameObjects())foreach(var component in root.GetComponentsInChildren<MonoBehaviour>(true))if(component&&(component.GetType().Name=="ArenaEntryPuzzle"||component.GetType().Name=="ArenaEntranceCinematic"||component.GetType().Name=="GuardianFightBriefing"))modalOwners.Add(component);
        if(scene.name=="menu" || scene.name=="Loading") return;
        canvas=new GameObject("Menu da fase",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        var c=canvas.GetComponent<Canvas>(); c.pixelPerfect=true; c.renderMode=RenderMode.ScreenSpaceOverlay; c.sortingOrder=100;
        var scale=canvas.GetComponent<CanvasScaler>(); scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scale.referenceResolution=new Vector2(1600,900);
        var hud=MakeButton("Menu  ·  Esc",canvas.transform,new Vector2(0,0),new Vector2(150,40),TogglePause);
        var rect=hud.GetComponent<RectTransform>(); rect.anchorMin=rect.anchorMax=new Vector2(1,1); rect.pivot=new Vector2(1,1); rect.anchoredPosition=new Vector2(-24,-20);
        if (scene.name is "FaseJupiter" or "Jupiter_Arena")
        {
            rect.anchorMin = rect.anchorMax = new Vector2(.94f, .94f);
            rect.anchoredPosition = new Vector2(-24f, -12f);
        }
        if(CampaignProgress26.IsLobby(scene.name)){
            var direct=MakeButton("Configurações",canvas.transform,Vector2.zero,new Vector2(220,40),ShowLobbySettings);
            var dr=direct.GetComponent<RectTransform>();dr.anchorMin=dr.anchorMax=dr.pivot=Vector2.one;dr.anchoredPosition=new Vector2(-192,-20);
        }
        panel=new GameObject("Pausa",typeof(RectTransform),typeof(Image)); panel.transform.SetParent(canvas.transform,false);
        var pr=panel.GetComponent<RectTransform>(); pr.anchorMin=Vector2.zero; pr.anchorMax=Vector2.one; pr.sizeDelta=Vector2.zero;
        panel.GetComponent<Image>().color=new Color(.018f,.014f,.018f,.72f);
        Label("PAUSA",panel.transform,new Vector2(0,117),41,true);
        Label("Um instante entre as estrelas",panel.transform,new Vector2(0,65),18,false);
        resume=MakeButton("Continuar",panel.transform,new Vector2(0,-3),new Vector2(330,52),TogglePause);
        settingsButton=MakeButton("Configurações",panel.transform,new Vector2(0,-66),new Vector2(330,52),OpenSettings);
        SettingsGoldStyle.AddSun(settingsButton);
        returnButton=MakeButton("Voltar ao menu",panel.transform,new Vector2(0,-129),new Vector2(330,52),ReturnToMenu);
        MenuInputRouting.Ensure();
        var settingsPrefab=Resources.Load<GameObject>("UI/GameSettings");
        if(settingsPrefab!=null) { var settingsObject=Instantiate(settingsPrefab,canvas.transform,false); settings=settingsObject.AddComponent<InGameSettingsPanel>(); settings.Bind(CloseSettings); settingsObject.SetActive(false); }
        settingsButton.interactable=settings!=null;
        panel.SetActive(false);
    }
    public void ShowLobbySettings(){if(returning||!canvas)return;if(!paused)TogglePause();if(paused)OpenSettings();}
    void Update(){if(canvas&&CampaignProgress26.IsLobby(SceneManager.GetActiveScene().name)&&!LobbyOpening.IsActive&&!LobbyReturnArrival.IsActive&&!CampaignFlow26.ModalOpen)canvas.GetComponent<Canvas>().enabled=true;if(Keyboard.current!=null&&Keyboard.current.f1Key.wasPressedThisFrame)ShowLobbySettings();if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)HandleEscape();}
    public void HandleEscape(){if(CampaignFlow26.ModalOpen)return;
        if(MarsModalActive()||VenusUsinaGearPuzzle.BriefingActive||Portal.LobbyLeaving||LobbyOpening.IsActive||LobbyOpening.LastEndFrame==Time.frameCount||Terra2IntroCutscene.IsActive||Terra2GateDisintegration.CinematicActive||Terra2MoleculePuzzle.AnyOpen||Terra2MoleculePuzzle.LastCloseFrame==Time.frameCount)return;
        if(canvas!=null&&!returning){if(settings&&settings.gameObject.activeSelf)CloseSettings();else TogglePause();}
    }
    void LateUpdate() { if(paused) { Cursor.lockState=CursorLockMode.None; Cursor.visible=true; } }
    void TogglePause()
    {
        if(MarsModalActive() || VenusUsinaGearPuzzle.BriefingActive || Portal.LobbyLeaving || returning || panel==null || LobbyOpening.IsActive || Terra2MoleculePuzzle.AnyOpen || Terra2IntroCutscene.IsActive || Terra2GateDisintegration.CinematicActive) return;
        if(settings!=null&&settings.gameObject.activeSelf) { CloseSettings(); return; }
        paused=!paused;
        if(paused)
        {
            previousTimeScale=Time.timeScale; previousLock=Cursor.lockState; previousVisibility=Cursor.visible;
            MenuInputRouting.Ensure();
            inputs.Clear();foreach(var input in FindObjectsByType<MonoBehaviour>()){
                if(!input||(input.GetType().Name!="StarterAssetsInputs"&&input.GetType().Name!="SolPortableInputs"))continue;
                var locked=input.GetType().GetField("cursorLocked");var look=input.GetType().GetField("cursorInputForLook");
                if(locked==null||look==null)continue;
                inputs[input]=new Vector2((bool)locked.GetValue(input)?1:0,(bool)look.GetValue(input)?1:0);
                locked.SetValue(input,false);look.SetValue(input,false);
                var lookInput=input.GetType().GetMethod("LookInput");if(lookInput!=null)lookInput.Invoke(input,new object[]{Vector2.zero});
            }
            Time.timeScale=0; Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
        }
        else
        {
            Time.timeScale=previousTimeScale; Cursor.lockState=previousLock; Cursor.visible=previousVisibility;
            foreach(var pair in inputs) if(pair.Key!=null) { pair.Key.GetType().GetField("cursorLocked").SetValue(pair.Key,pair.Value.x>0);pair.Key.GetType().GetField("cursorInputForLook").SetValue(pair.Key,pair.Value.y>0); }
            inputs.Clear();
        }
        panel.SetActive(paused); EventSystem.current?.SetSelectedGameObject(paused?resume.gameObject:null);
    }
    void OpenSettings() { if(settings==null||!paused) return;MenuInputRouting.Ensure(); panel.SetActive(false); settings.gameObject.SetActive(true); settings.FocusBack(); }
    void CloseSettings() { if(settings!=null) settings.gameObject.SetActive(false); panel.SetActive(true); EventSystem.current?.SetSelectedGameObject(settingsButton.gameObject); }
    void ReturnToMenu()
    {
        if(returning) return;
        returning=true; returnButton.interactable=false; paused=false; Time.timeScale=1;
        Cursor.lockState=CursorLockMode.None; Cursor.visible=true; SceneManager.LoadSceneAsync("menu");
    }
    Button MakeButton(string text,Transform parent,Vector2 pos,Vector2 size,UnityEngine.Events.UnityAction callback)
    {
        var go=new GameObject(text,typeof(RectTransform),typeof(Image),typeof(Button)); go.transform.SetParent(parent,false);
        var r=go.GetComponent<RectTransform>(); r.sizeDelta=size; r.anchoredPosition=pos;
        Label(text,go.transform,Vector2.zero,26,false);
        var button=go.GetComponent<Button>();
        SettingsGoldStyle.PlaceButton(button, pos.x, pos.y, size.x, size.y);
        var surface = go.transform.Find("Área do botão").GetComponent<Image>();
        surface.color = new Color(.045f, .033f, .021f, .86f);
        var label = go.GetComponentInChildren<Text>();
        label.font = GameTypography.Subtitle;
        label.color = new Color(1f, .93f, .77f);
        label.fontSize = size.x < 200 ? 17 : 22;
        button.onClick.AddListener(callback);
        return button;
    }
    void Label(string value,Transform parent,Vector2 pos,int size,bool title)
    {
        var go=new GameObject(value,typeof(RectTransform),typeof(Text)); go.transform.SetParent(parent,false);
        var rect=go.GetComponent<RectTransform>(); rect.sizeDelta=new Vector2(600,70); rect.anchoredPosition=pos;
        var text=go.GetComponent<Text>(); text.text=value; text.font=title ? GameTypography.Title : GameTypography.Body; text.fontSize=size; text.alignment=TextAnchor.MiddleCenter; text.color=Color.white; text.raycastTarget=false;
    }
    void OnDestroy() { SceneManager.sceneLoaded-=Loaded; if(canvas!=null) Destroy(canvas); if(paused) Time.timeScale=previousTimeScale; }
}

