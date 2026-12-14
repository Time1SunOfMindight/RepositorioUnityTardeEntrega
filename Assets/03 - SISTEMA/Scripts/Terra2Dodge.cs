using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using StarterAssets;

public sealed class Terra2Dodge : MonoBehaviour
{
    public float duration=.46f,speed=13.5f,cooldown=1.3f;
    [Min(1f)] public float sprintDashMultiplier=1.3f;
    public bool IsSprintDash {get;private set;}
    public float CurrentDashSpeed {get;private set;}
    [Header("Animacao do personagem")]
    public AnimationClip dodgeAnimation;
    public string animationState="Base Layer.Esquiva";
    public string locomotionState="Base Layer.Idle Walk Run Blend";
    public bool IsDodging {get;private set;}
    public bool IsInvulnerable => IsDodging||Time.time<safeUntil;
    public float CooldownRemaining => Mathf.Max(0,readyAt-Time.time);
    public int DodgeCount {get;private set;}
    public float DodgeStartedAt {get;private set;} = float.NegativeInfinity;
    public Vector3 DodgeStartPosition {get;private set;}
    public float DodgeAge => IsDodging ? Time.time-DodgeStartedAt : float.PositiveInfinity;
    public bool AnimationAvailable => animator!=null&&animator.enabled&&dodgeAnimation!=null&&animator.HasState(0,Animator.StringToHash(animationState));
    public string LastEntryState {get;private set;}
    public string LastExitState {get;private set;}
    const float EntrySeconds=.09f, ExitSeconds=.08f, EntryEnd=.181f;
    float readyAt,safeUntil;
    ThirdPersonController movement;
    CharacterController controller;
    StarterAssetsInputs inputs;
    Animator animator;
    SolAnimeDash dashEffect;
    bool movementWasEnabled,animated,cancelling,exiting;
    bool usedAirDash, airDashActive;
    bool Moving => inputs!=null&&inputs.move.sqrMagnitude>.0001f;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterSceneDash()
    {
        SceneManager.sceneLoaded -= AddMissingDash;
        SceneManager.sceneLoaded += AddMissingDash;
    }

    static void AddMissingDash(Scene scene, LoadSceneMode mode)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var actor in root.GetComponentsInChildren<ThirdPersonController>(true))
            {
                if (!actor.GetComponent<StarterAssetsInputs>() || actor.GetComponent<Terra2Dodge>()) continue;
                actor.gameObject.AddComponent<Terra2Dodge>();
            }
        }
    }

    void Awake(){movement=GetComponent<ThirdPersonController>();controller=GetComponent<CharacterController>();inputs=GetComponent<StarterAssetsInputs>();animator=GetComponent<Animator>();dashEffect=GetComponent<SolAnimeDash>();if(dashEffect==null)dashEffect=gameObject.AddComponent<SolAnimeDash>();}
    void Update()
    {
        if (!IsDodging && movement && movement.enabled && movement.Grounded)
            usedAirDash = false;
        if(Time.timeScale<=0||Terra2IntroCutscene.IsActive)return;
        bool key=Keyboard.current!=null&&Keyboard.current.qKey.wasPressedThisFrame;
        bool mouse=Mouse.current!=null&&Mouse.current.rightButton.wasPressedThisFrame;
        if(!key&&!mouse)return;
        var direction=inputs!=null?inputs.move:Vector2.zero;var camera=Camera.main;
        Vector3 forward=camera!=null?camera.transform.forward:transform.forward,right=camera!=null?camera.transform.right:transform.right;
        forward.y=right.y=0;Vector3 delta=forward.normalized*direction.y+right.normalized*direction.x;
        TryDodge(delta.sqrMagnitude>.05f?delta:transform.forward);
    }
    public bool TryDodge(Vector3 direction)
    {
        if(!isActiveAndEnabled||IsDodging||Time.time<readyAt||Time.timeScale<=0||movement==null||!movement.enabled||controller==null||!controller.enabled||Terra2MoleculePuzzle.AnyOpen||Terra2IntroCutscene.IsActive)return false;
        direction.y=0;if(direction.sqrMagnitude<.01f)direction=transform.forward;
        bool airborne = !movement.Grounded && !controller.isGrounded;
        if (airborne && usedAirDash) return false;
        if (airborne) usedAirDash = true;
        StartCoroutine(Dash(direction.normalized, airborne));
        return true;
    }
    bool HasState(string state)=>animator!=null&&animator.enabled&&animator.HasState(0,Animator.StringToHash(state));
    void PlayCore(float seconds,float entryTime,float exitTime)
    {
        // Recovery starts at the final pose of this clip, not three quarters through it.
        animator.SetFloat("DodgeSpeed",dodgeAnimation.length*(1-EntryEnd)/Mathf.Max(.02f,seconds-entryTime-exitTime));
        animator.CrossFadeInFixedTime(Animator.StringToHash(animationState),.035f,0,dodgeAnimation.length*EntryEnd);
    }
    IEnumerator Dash(Vector3 direction, bool airborne)
    {
        airDashActive = airborne;
        float liftHeight = .9f * Mathf.Max(.01f, Mathf.Abs(transform.lossyScale.y));
        IsSprintDash=Moving&&inputs.sprint;
        float worldScale=Mathf.Max(.01f,transform.lossyScale.y);
        CurrentDashSpeed=(IsSprintDash?Mathf.Max(speed,movement.SprintSpeed*Mathf.Max(1f,sprintDashMultiplier)):speed)*worldScale;
        DodgeStartedAt=Time.time;DodgeStartPosition=transform.position;IsDodging=true;DodgeCount++;readyAt=Time.time+cooldown;movementWasEnabled=movement.enabled;movement.enabled=false;
        if(inputs!=null)inputs.jump=false;
        float seconds=Mathf.Max(.05f,duration),entryTime=Mathf.Min(EntrySeconds,seconds*.3f),exitTime=Mathf.Min(ExitSeconds,seconds*.25f);
        if(dashEffect!=null){dashEffect.entrySeconds=entryTime;dashEffect.exitSeconds=exitTime;dashEffect.Begin(seconds);}
        exiting=false;
        animated=AnimationAvailable;
        bool entering=false;
        LastEntryState=Moving?"Base Layer.Esquiva entrada caminhada":"Base Layer.Esquiva entrada parado";
        LastExitState=null;
        if(animated){
            animator.SetBool("Jump",false);animator.SetBool("FreeFall",false);
            entering=HasState(LastEntryState);
            if(entering)animator.CrossFadeInFixedTime(Animator.StringToHash(LastEntryState),.045f,0);
            else {animator.SetFloat("DodgeSpeed",dodgeAnimation.length/Mathf.Max(.02f,seconds-exitTime));animator.CrossFadeInFixedTime(Animator.StringToHash(animationState),.045f,0,0);}
        }
        Quaternion initialRotation=transform.rotation,targetRotation=Quaternion.LookRotation(direction);
        var follow=Camera.main!=null?Camera.main.GetComponent<SimpleFollowCamera>():null;
        bool rotate=follow==null||follow.currentMode!=SimpleFollowCamera.CameraMode.FirstPerson;
        float elapsed=0;
        try{
            while(elapsed<seconds){
                float dt=Mathf.Min(Time.deltaTime,Mathf.Max(0,seconds-elapsed));
                if(dt>0){
                    float lift = airborne ? liftHeight *
                        (Mathf.SmoothStep(0, 1, (elapsed + dt) / seconds) -
                         Mathf.SmoothStep(0, 1, elapsed / seconds)) : 0f;
                    // Ease into and out of the burst without changing its total travel distance.
                    float travel=CurrentDashSpeed*seconds*(Mathf.SmoothStep(0,1,(elapsed+dt)/seconds)-Mathf.SmoothStep(0,1,elapsed/seconds));
                    var next=transform.position+direction*travel;
                    if (!airborne && !HasGroundForStep(next, worldScale))
                        travel = 0f;
                    if(rotate)transform.rotation=Quaternion.Slerp(initialRotation,targetRotation,Mathf.SmoothStep(0,1,elapsed/Mathf.Max(.05f,seconds*.4f)));
                    controller.Move(direction * travel + Vector3.up * (airborne ? lift : -.8f * worldScale * dt));elapsed+=dt;
                    if(entering&&elapsed>=entryTime){PlayCore(seconds,entryTime,exitTime);entering=false;}
                    if(!exiting&&elapsed>=seconds-exitTime){
                        exiting=true;if(dashEffect!=null)dashEffect.End();if(!airborne)PlayExit();
                    }
                }
                yield return null;
            }
        }
        finally{Finish();}
    }
    bool HasGroundForStep(Vector3 next, float scale)
    {
        Bounds bounds = controller.bounds;
        float halfHeight = Mathf.Max(bounds.extents.y, controller.height * scale * .5f);
        float radius = Mathf.Max(.08f * scale,
            controller.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z) * .58f);
        Vector3 start = next + Vector3.up * halfHeight;
        float length = bounds.size.y + .35f * scale;
        return Physics.SphereCast(start, radius, Vector3.down, out _, length,
                   movement.GroundLayers, QueryTriggerInteraction.Ignore)
            || Physics.Raycast(start, Vector3.down, length + radius,
                   movement.GroundLayers, QueryTriggerInteraction.Ignore);
    }

    void Finish()
    {
        if(dashEffect!=null)dashEffect.End();
        if(!IsDodging)return;IsDodging=false;IsSprintDash=false;safeUntil=Time.time+.08f;
        if (movement)
        {
            if (airDashActive && !controller.isGrounded) movement.ResumeAfterAirDodge();
            else movement.ResumeAfterDodge();
            movement.enabled = movementWasEnabled;
        }
        if (airDashActive)
        {
            airDashActive = false;
            animated = false;
            return;
        }
        if(!exiting||cancelling)PlayExit();
        animated=false;
    }
    void PlayExit()
    {
        LastExitState=Moving?"Base Layer.Esquiva saida caminhada":"Base Layer.Esquiva saida parado";
        if(animated&&animator!=null&&animator.enabled){
            if(!cancelling&&HasState(LastExitState))animator.CrossFadeInFixedTime(Animator.StringToHash(LastExitState),.06f,0);
            else if(HasState(locomotionState))animator.CrossFadeInFixedTime(Animator.StringToHash(locomotionState),.07f,0);
        }
    }
    void OnDisable(){cancelling=true;StopAllCoroutines();Finish();cancelling=false;}
}
