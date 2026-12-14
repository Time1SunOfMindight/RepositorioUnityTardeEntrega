using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class Portal : MonoBehaviour
{
    public string nomeDaCena;
    public string cenaLoading = "Loading";
    public bool ativarAoAproximar;
    public bool exigirTeclaE;
    public bool ocultarNomeAcima;
    [Tooltip("World-space center of the portal opening; forward points into the portal.")]
    public Transform walkingEntrance;
    private bool carregando;
    private static int lastPortalFrame = -1;

    private static bool lobbyLeaving;
    public static bool LobbyLeaving => lobbyLeaving;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ResetOnSceneChange()
    {
        lobbyLeaving = false;
        SceneManager.sceneLoaded -= ClearTransition;
        SceneManager.sceneLoaded += ClearTransition;
    }

    static void ClearTransition(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) lobbyLeaving = false;
    }

    private void Awake(){
        exigirTeclaE = !CampaignProgress26.IsLobby(gameObject.scene.name);
        if(!exigirTeclaE && nomeDaCena=="FaseJupiter" && (CampaignProgress26.Data.stage>=4 || !Application.CanStreamedLevelBeLoaded(nomeDaCena)))
            nomeDaCena="Jupiter_Arena";
    }
    private readonly HashSet<Collider> jogadores = new HashSet<Collider>();

    private static bool EhJogador(Collider other)
    {
        for (var t = other.transform; t != null; t = t.parent)
            if (t.CompareTag("Player")) return true;
        return false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!EhJogador(other)) return;
        jogadores.Add(other);

    }

    private void OnTriggerStay(Collider other) { OnTriggerEnter(other); }
    private void OnTriggerExit(Collider other) { jogadores.Remove(other); }
    private void OnDisable() { jogadores.Clear(); }

    private bool JogadorNaEntrada()
    {
        jogadores.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
        if (jogadores.Count > 0) return true;
        if (!ativarAoAproximar) return false;

        var player = GameObject.FindGameObjectWithTag("Player");
        var controller = player ? player.GetComponentInChildren<CharacterController>() : null;
        if (!controller) return false;
        foreach (var collider in GetComponents<Collider>())
        {
            if (!collider.enabled) continue;
            var bounds = collider.bounds;
            bounds.Expand(1.6f);
            if (bounds.Intersects(controller.bounds)) return true;
        }
        return false;
    }

    private void Update()
    {
        if (CampaignFlow26.ModalOpen || carregando || lobbyLeaving || Time.timeScale <= 0 || string.IsNullOrWhiteSpace(nomeDaCena)) return;
        if (!exigirTeclaE && (LobbyOpening.IsActive || LobbyReturnArrival.IsActive)) return;
        if (!exigirTeclaE && !Application.CanStreamedLevelBeLoaded(nomeDaCena) && !CampaignFlow26.IsFinalPortal(this)) return;
        if (JogadorNaEntrada() && (!exigirTeclaE || (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)))
            Entrar();
    }

    private void OnGUI()
    {
        if (CampaignFlow26.ModalOpen || !exigirTeclaE || carregando || Time.timeScale <= 0 || !JogadorNaEntrada()) return;
        float scale = Mathf.Clamp(Screen.height / 900f, .65f, 1.5f) * GamePreferences.TextMultiplier;
        float width = Mathf.Min(440 * scale, Screen.width - 40);
        var rect = new Rect((Screen.width - width) / 2, Screen.height - 105 * scale, width, 55 * scale);
        var previous = GUI.color;
        GUI.color = new Color(.035f, .05f, .08f, .94f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
        var style = new GUIStyle(GUI.skin.label) { font = GameTypography.Body, fontSize = Mathf.RoundToInt(22 * scale), alignment = TextAnchor.MiddleCenter };
        style.normal.textColor = Color.white;
        GUI.Label(rect, "Pressione E para entrar no portal", style);
    }

    internal void EnterAfterEncounter()
    {
        if (CampaignFlow26.IsFinalPortal(this)) Entrar();
    }

    private void Entrar()
    {
        if (carregando || lastPortalFrame == Time.frameCount || LobbyReturnArrival.IsActive || string.IsNullOrWhiteSpace(nomeDaCena)) return;
        if (!CampaignFlow26.TryRoute(this,out string campaignTarget)) return; nomeDaCena=campaignTarget;
        if (string.IsNullOrWhiteSpace(nomeDaCena) || !Application.CanStreamedLevelBeLoaded(nomeDaCena) || !Application.CanStreamedLevelBeLoaded(cenaLoading))
        {
            Debug.LogError("Portal: confira as cenas de destino e Loading na lista de cenas.", this);
            return;
        }
        lastPortalFrame = Time.frameCount;
        carregando = true;
        if (CampaignProgress26.IsLobby(gameObject.scene.name))
        {
            lobbyLeaving = true;
            StartCoroutine(CaminharParaDentroDoPortal());
            return;
        }
        CarregarDestino();
    }

    IEnumerator CaminharParaDentroDoPortal()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (!player) { CarregarDestino(); yield break; }
        yield return WalkThrough(player, true);
    }

    public void GetWalkingPath(Vector3 start, out Vector3 plane, out Vector3 destination, out Vector3 direction)
    {
        var surface = GetComponent<Renderer>();
        plane = walkingEntrance ? walkingEntrance.position : (surface ? surface.bounds.center : transform.position);
        direction = walkingEntrance ? walkingEntrance.forward : Vector3.ProjectOnPlane(plane - start, Vector3.up).normalized;
        direction = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
        if (direction.sqrMagnitude < .1f) direction = Vector3.forward;
        // Choose the side from the actual approach, even if an imported marker
        // has its axis reversed. The end point must be beyond the opening.
        if(Vector3.Dot(direction,Vector3.ProjectOnPlane(plane-start,Vector3.up))<0)direction=-direction;
        // Stay at the height at which the player approached. A top-down ray can
        // hit the arch instead of the floor and lift the player onto its stones.
        plane.y = start.y;
        destination = plane + direction * 1.45f;
        destination.y = start.y;
    }
#if UNITY_EDITOR
    public bool EntryPreviewFinished { get; private set; }
    public void PreviewEntryWalk(GameObject player)
    {
        EntryPreviewFinished = false;
        StartCoroutine(WalkThrough(player, false));
    }
#endif
    IEnumerator WalkThrough(GameObject player, bool loadDestination)
    {
        var third = player.GetComponentInChildren<StarterAssets.ThirdPersonController>();
        var portable = player.GetComponentInChildren<StarterAssets.SolPortableController>();
        var dodge = player.GetComponentInChildren<Terra2Dodge>();
        var portableDodge = player.GetComponentInChildren<SolPortableDodge>();
        var input = player.GetComponentInChildren<PlayerInput>();
        var controller = player.GetComponentInChildren<CharacterController>();
        var animator = player.GetComponentInChildren<Animator>();
        bool thirdEnabled=third&&third.enabled, portableEnabled=portable&&portable.enabled;
        bool dodgeEnabled=dodge&&dodge.enabled, portableDodgeEnabled=portableDodge&&portableDodge.enabled;
        bool inputEnabled=input&&input.inputIsActive, controllerEnabled=controller&&controller.enabled;
        bool rootMotion=animator&&animator.applyRootMotion;
        var updateMode=animator?animator.updateMode:AnimatorUpdateMode.Normal;
        GameObject fadeRoot=null;PortalEntryCameraLock cameraLock=null;
        try
        {
            if(third){third.ResetInteractionLocomotion();third.enabled=false;}
            if(portable){portable.ResetInteractionLocomotion();portable.enabled=false;}
            if(dodge)dodge.enabled=false;
            if(portableDodge)portableDodge.enabled=false;
            if(input)input.DeactivateInput();
            if(controller)controller.enabled=false;
            var body=player.GetComponentInChildren<Rigidbody>();
            if(body&&!body.isKinematic)body.linearVelocity=Vector3.zero;
            if(animator){
                animator.applyRootMotion=false;animator.updateMode=AnimatorUpdateMode.UnscaledTime;
                animator.SetBool("Grounded",true);animator.SetBool("Jump",false);animator.SetBool("FreeFall",false);
                animator.SetFloat("MotionSpeed",1f);animator.SetFloat("Speed",2f);
                int locomotion=Animator.StringToHash("Base Layer.Idle Walk Run Blend");
                if(animator.HasState(0,locomotion))animator.CrossFadeInFixedTime(locomotion,.12f);
            }
            var start=player.transform.position;
            GetWalkingPath(start,out var plane,out var target,out var direction);
            if(Camera.main){cameraLock=Camera.main.GetComponent<PortalEntryCameraLock>()??Camera.main.gameObject.AddComponent<PortalEntryCameraLock>();cameraLock.Acquire(start,direction,plane);}
            var startRotation=player.transform.rotation;
            float distance=Vector3.Distance(start,target), travelled=0,elapsed=0;
            float speed=Mathf.Clamp(portable?portable.MoveSpeed:third?third.MoveSpeed:2f,1.5f,2.4f);
            UnityEngine.UI.Image fade=null;
            if(loadDestination){
                fadeRoot=new GameObject("Entrada no portal / transicao",typeof(Canvas));
                var canvas=fadeRoot.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32760;
                var panel=new GameObject("Escurecer ao atravessar",typeof(RectTransform),typeof(UnityEngine.UI.Image));panel.transform.SetParent(fadeRoot.transform,false);
                fade=panel.GetComponent<UnityEngine.UI.Image>();fade.color=Color.clear;fade.raycastTarget=false;
                var rect=fade.rectTransform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            }
            while(travelled<distance){
                float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);elapsed+=dt;
                float currentSpeed=speed*Mathf.Lerp(.55f,1,Mathf.Clamp01(elapsed/.18f));
                travelled=Mathf.Min(distance,travelled+currentSpeed*dt);
                var position=Vector3.Lerp(start,target,travelled/Mathf.Max(.001f,distance));
                player.transform.SetPositionAndRotation(position,Quaternion.Slerp(startRotation,Quaternion.LookRotation(direction),Mathf.SmoothStep(0,1,elapsed/.3f)));
                if(animator){animator.SetFloat("Speed",currentSpeed);animator.SetFloat("MotionSpeed",1f);}
                // The body keeps walking as it crosses the opening; no idle pause.
                if(fade){float signed=Vector3.Dot(position-plane,direction);fade.color=new Color(0,0,0,Mathf.SmoothStep(0,1,(signed+.15f)/1.5f));}
                yield return null;
            }
            if(loadDestination)CarregarDestino();
        }
        finally
        {
            if(animator){animator.applyRootMotion=rootMotion;animator.updateMode=updateMode;}
            if(!loadDestination){
                if(cameraLock){cameraLock.Release(true);Destroy(cameraLock);}
                if(controller)controller.enabled=controllerEnabled;
                if(third)third.enabled=thirdEnabled;
                if(portable)portable.enabled=portableEnabled;
                if(dodge)dodge.enabled=dodgeEnabled;
                if(portableDodge)portableDodge.enabled=portableDodgeEnabled;
                if(input&&inputEnabled)input.ActivateInput();
                if(animator){animator.SetFloat("Speed",0);animator.SetFloat("MotionSpeed",1);}
            }
            if(fadeRoot)Destroy(fadeRoot,loadDestination?2f:0f);
#if UNITY_EDITOR
            EntryPreviewFinished=true;
#endif
        }
    }

    void CarregarDestino()
    {
        if (CampaignProgress26.IsLobby(nomeDaCena)) LobbyReturnArrival.PrepareReturn(gameObject.scene.name);
        else if (nomeDaCena != "Level Boss" && CampaignProgress26.IsLobby(gameObject.scene.name)) Terra2IntroCutscene.PrepareLobbyArrival(this, nomeDaCena);
        if (CampaignProgress26.IsLobby(gameObject.scene.name))
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player)
            {
                var dodge = player.GetComponentInChildren<Terra2Dodge>();
                if (dodge) dodge.enabled = false;
                var movement = player.GetComponentInChildren<StarterAssets.ThirdPersonController>();
                if (movement)
                {
                    movement.ResetInteractionLocomotion();
                    movement.enabled = false;
                }
                var input = player.GetComponentInChildren<UnityEngine.InputSystem.PlayerInput>();
                if (input) input.DeactivateInput();
                var body = player.GetComponentInChildren<Rigidbody>();
                if (body && !body.isKinematic) body.linearVelocity = Vector3.zero;
            }
        }
        Time.timeScale = 1;
        PlayerPrefs.SetString("ProximaCena", nomeDaCena);
        if (TransicaoCena.instance != null && TransicaoCena.instance.fade != null)
            TransicaoCena.instance.TrocarCena(cenaLoading);
        else SceneManager.LoadSceneAsync(cenaLoading);
    }
}
