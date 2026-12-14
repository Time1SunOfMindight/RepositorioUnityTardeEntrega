using System.Collections;
using UnityEngine;

/// <summary>Opens the stone gate and walks the arena guardian out once per scene load.</summary>
public sealed class ArenaBossEmergence : MonoBehaviour
{
    public ArenaEntranceCinematic cinematic;
    public Transform player, gate, visual, leftArm, rightArm, leftLeg, rightLeg;
    public ParticleSystem entranceDebris;
    public Collider bodyCollider;
    public Vector3 insidePosition, standingPosition;
    public float gateLift = 13f, openingSeconds = 1.8f, walkSeconds = 4.8f;
    public bool HasEmerged { get; private set; }
    public bool IsEmerging { get; private set; }
    public bool HasStarted { get; private set; }
    [Header("Comportamento apos a entrada")]
    public float detectionRange = 80f, moveSpeed = 3.5f, attackRange = 4.5f;
    public float attackWindup = .9f, attackRecovery = 1.2f, knockbackSpeed = 10f;
    [Header("Alcance e tempo de reação")]
    [Min(1f)] public float attackReachMultiplier=1.25f;
    [Min(1f)] public float windupMultiplier=1.45f;
    [Min(0f)] public float extraPerfectDodgeTime=.08f;
    public float EffectivePerfectDodgeWindow => perfectDodgeWindow+extraPerfectDodgeTime;
    float EffectiveAttackRange => attackRange*attackReachMultiplier;
    [Header("Fluidez e esquiva perfeita")]
    [Min(.02f)] public float strikeSeconds=.16f;
    [Min(.01f)] public float perfectDodgeWindow=.36f;
    [Min(1)] public int perfectDodgesToEmpty=24;
    [Min(.1f)] public float acceleration=7f;
    public int PerfectDodgeCount { get; private set; }
    public int DodgesPerSegment => Mathf.Max(1,Mathf.CeilToInt(perfectDodgesToEmpty/3f));
    public float SegmentRemaining => Mathf.Clamp01(1f-(float)PerfectDodgeCount/(DodgesPerSegment*3));
    public bool SegmentDialoguePending => calming!=null&&!calming.IsPacified&&calming.CalmedStages<3&&PerfectDodgeCount>=(calming.CalmedStages+1)*DodgesPerSegment;
    public bool IsSegmentReadyForDialogue => SegmentDialoguePending&&SegmentFill(displayedSegment,2-calming.CalmedStages)<=.0001f;
    // Consume the right segment completely, then the middle, then the left.
    public float GetSegmentRemaining(int index) => SegmentFill(SegmentRemaining,index);
    static float SegmentFill(float remaining,int index)
    {
        if(index<0||index>2)return 0;
        float fill=remaining*3f-index;
        return fill<.0001f?0:fill>.9999f?1:fill;
    }
    public enum AttackKind { Sweep, Slam, Charge, Spin, Cleave }
    public AttackKind CurrentAttack {get;private set;}
    bool RadialAttack => CurrentAttack==AttackKind.Slam||CurrentAttack==AttackKind.Spin;
    bool LineAttack => CurrentAttack==AttackKind.Charge||CurrentAttack==AttackKind.Cleave;
    float RadialReach => (attackRange+(CurrentAttack==AttackKind.Spin?2f:1.2f))*attackReachMultiplier;
    float LineReach => CurrentAttack==AttackKind.Cleave?8f*attackReachMultiplier:plannedTravel+2.5f;
    float LineHalfWidth => (CurrentAttack==AttackKind.Cleave?1.1f:1.55f)*attackReachMultiplier;
    public string AttackLabel => CurrentAttack==AttackKind.Spin?"GIRO DO GUARDIÃO":CurrentAttack==AttackKind.Cleave?"FENDA DE PEDRA": CurrentAttack==AttackKind.Slam?"IMPACTO NO CHÃO":CurrentAttack==AttackKind.Charge?"INVESTIDA":"VARREDURA";
    public bool IsAngry => calming!=null&&calming.IsAngry;
    public bool IsPacified => calming!=null&&calming.IsPacified;
    public float CurrentWindup {
        get {
            if(!rhythmicCombat)return Mathf.Max(.95f,attackWindup*windupMultiplier);
            float beat=CurrentAttack==AttackKind.Sweep?.72f:CurrentAttack==AttackKind.Slam?1.38f:CurrentAttack==AttackKind.Spin?.88f:CurrentAttack==AttackKind.Charge?.94f:1.14f;
            // A visible held pose precedes delayed heavy attacks; their timing stays fixed once committed.
            if((CurrentAttack==AttackKind.Slam||CurrentAttack==AttackKind.Cleave)&&phraseSerial%3==2)beat+=.34f;
            if(comboStep>0&&CurrentAttack==AttackKind.Sweep)beat=.64f;
            return Mathf.Max(.56f,beat*Mathf.Clamp(attackWindup/.9f*windupMultiplier/1.45f,.8f,1.4f)*(IsAngry?.94f:1)*(1-CombatPhase*.035f));
        }
    }
    public float CurrentStrikeSeconds => rhythmicCombat?(CurrentAttack==AttackKind.Charge?.5f:CurrentAttack==AttackKind.Spin?.36f:CurrentAttack==AttackKind.Sweep?.24f:.3f):Mathf.Max(.18f,strikeSeconds);
    public float CurrentRecovery => rhythmicCombat?(comboRemaining>0?.44f:CurrentAttack==AttackKind.Slam?1.75f:CurrentAttack==AttackKind.Cleave?1.5f:CurrentAttack==AttackKind.Charge?1.4f:1.12f)+(lastPerfect?.16f:0):Mathf.Max(.65f,attackRecovery);
    public float GetAttackDamage(AttackKind kind){float amount=kind==AttackKind.Slam?26:kind==AttackKind.Cleave?22:kind==AttackKind.Charge?20:kind==AttackKind.Spin?16:14;return amount*(IsAngry?1.12f:1);}    public float AttackProgress => State==CombatState.Windup?Mathf.Clamp01(combatTime/CurrentWindup):State==CombatState.Striking?1:0;
    public float SecondsUntilImpact => CurrentAttack==AttackKind.Charge && player!=null && (State==CombatState.Striking || State==CombatState.Windup) ? (State==CombatState.Windup ? Mathf.Max(0f,CurrentWindup-combatTime) : 0f) + Mathf.Max(0f,Vector3.ProjectOnPlane(player.position-transform.position,Vector3.up).magnitude-ChargeContact)/ChargeSpeed : State==CombatState.Windup?Mathf.Max(0,CurrentWindup-combatTime)+CurrentStrikeSeconds:State==CombatState.Striking?Mathf.Max(0,CurrentStrikeSeconds-combatTime):float.PositiveInfinity;
    public bool DodgeCueVisible {get;private set;}
    public bool PerfectDodgeCueVisible => DodgeCueVisible&&SecondsUntilImpact<=Mathf.Max(.01f,EffectivePerfectDodgeWindow-.06f);
    public bool IsDodgeBarDrained => SegmentRemaining<=0&&displayedSegment<=.001f;
    public event System.Action PerfectDodge;
    GuardianCalmingDialogue calming;
    GuardianFightBriefing briefing;
    public bool BriefingOpen => briefing!=null&&briefing.IsOpen;
    readonly float[] attackReadyTimes=new float[5];
    AttackKind previousAttack=AttackKind.Charge;
    Vector3 lastObservedPosition,playerVelocity;
    bool observedPlayer;
    public enum CombatState { Waiting, Chasing, Windup, Recovery, Striking, Repositioning }
    float barVelocity,barTrail=1,trailVelocity;
    [Min(.05f)] public float barSlideSeconds=.24f;
    float chaseSpeed, stridePhase, displayedSegment=1, perfectUntil, impactUntil;
    int rewardedDodge=-1;
    Vector3 attackOrigin,attackForward,repositionDirection;
    Quaternion visualRotationRest;
    float plannedTravel,actualTravel,readyAt,nextChargeAt,repositionTime;
    bool lastPerfect;
    int sweepSerial;float sweepSide=1;
    AttackKind lastAttack=AttackKind.Slam;
    CharacterController playerBody;
    SolPortableDodge playerDodge;
    Transform cachedPlayer;
    ArenaGuardianCombatFX combatFX;
    readonly RaycastHit[] groundHits=new RaycastHit[16];
    LineRenderer attackArc;
    Material attackMaterial;
    Texture2D barGradient,barGlow;
    readonly Color amber=new Color(1,.55f,.12f), cyan=new Color(.35f,1,1);
    public CombatState State { get; private set; }
    public int AttackCount { get; private set; }
    public int HitCount { get; private set; }
    public bool rhythmicCombat=true;
    public int CombatPhase => Mathf.Clamp(calming!=null?calming.CalmedStages:0,0,2);
    public int ComboStep => comboStep;
    public bool IsComboFinisher => comboRemaining==0;
    int comboRemaining,comboStep,phraseSerial;
    bool continuingCombo;
    Quaternion recoveryBody,recoveryLeftArm,recoveryRightArm,recoveryLeftLeg,recoveryRightLeg; Vector3 recoveryPosition;
    readonly int[] lastUsedAt={-5,-5,-5,-5,-5};
    GuardianEncounterVitality vitality;
    float combatTime, pushTime;
    Vector3 pushDirection;
    Vector3 gateClosed, visualRest;
    Quaternion gateRotation;
    Coroutine entrance;
    float idleTime, bannerUntil;
    bool cached;
    MarsAttackMotion authoredMotion;
    float attackSample, recoverySample;
    void Awake()
    {
        if(gate!=null){gateClosed=gate.localPosition;gateRotation=gate.localRotation;}
        if(visual!=null){visual.localScale *= 1.25f; visualRest=visual.localPosition;visualRotationRest=visual.localRotation;visual.gameObject.SetActive(false);}
        if(bodyCollider!=null)bodyCollider.enabled=false;
        foreach(var line in GetComponentsInChildren<LineRenderer>(true))if(line.name.Contains("Aviso do golpe"))line.enabled=false;
        calming=GetComponent<GuardianCalmingDialogue>();
        if(calming==null)calming=gameObject.AddComponent<GuardianCalmingDialogue>();

        combatFX=gameObject.AddComponent<ArenaGuardianCombatFX>();combatFX.boss=this;
        briefing=GetComponent<GuardianFightBriefing>();if(briefing==null)briefing=gameObject.AddComponent<GuardianFightBriefing>();briefing.Initialize(this);
        if (visual && rightArm && leftArm && rightLeg && leftLeg)
        {
            authoredMotion = gameObject.AddComponent<MarsAttackMotion>();
            authoredMotion.Initialize(this);
        }
        CachePlayer();cached=true;
    }
    void Update()
    {
        if(!HasStarted){
            if (cinematic && cinematic.isActiveAndEnabled && !cinematic.HasPlayed && !cinematic.IsPlaying &&
                cinematic.entrancePuzzle && cinematic.entrancePuzzle.IsOpen && player &&
                Vector3.Distance(player.position,standingPosition)<70f)
                cinematic.TryPlay();
            bool cinematicReveal=cinematic!=null&&cinematic.IsPlaying&&cinematic.CurrentShot?.StartsWith("Boss")==true;
            bool skippedOrFinished=cinematic!=null&&cinematic.HasPlayed&&!cinematic.IsPlaying;
            bool approached=player!=null&&Vector3.Distance(player.position,standingPosition)<70&&(cinematic==null||!cinematic.isActiveAndEnabled);
            if(cinematicReveal||skippedOrFinished||approached)TryStartEmergence();
        }
        if(HasEmerged&&visual!=null)UpdateCombat();
        displayedSegment=Mathf.SmoothDamp(displayedSegment,SegmentRemaining,ref barVelocity,barSlideSeconds,Mathf.Infinity,Time.unscaledDeltaTime);
        if(Mathf.Abs(displayedSegment-SegmentRemaining)<.00003f){displayedSegment=SegmentRemaining;barVelocity=0;}
        barTrail=Mathf.SmoothDamp(barTrail,displayedSegment,ref trailVelocity,barSlideSeconds*2.8f,Mathf.Infinity,Time.unscaledDeltaTime);
        if(Mathf.Abs(barTrail-displayedSegment)<.00003f){barTrail=displayedSegment;trailVelocity=0;}
        DodgeCueVisible=HasEmerged&&player!=null&&player.gameObject.activeInHierarchy&&
            !BriefingOpen&&(cinematic==null||!cinematic.IsPlaying)&&(calming==null||(!calming.IsOpen&&!calming.IsPacified))&&
            !SegmentDialoguePending&&SegmentRemaining>0&&(State==CombatState.Windup||State==CombatState.Striking)&&Threatens(player.position);
        UpdateAttackArc();
    }
    bool CombatSuspended => (vitality!=null&&vitality.IsDown)||BriefingOpen||player==null||!player.gameObject.activeInHierarchy||(cinematic!=null&&cinematic.IsPlaying)||(calming!=null&&(calming.IsOpen||calming.IsPacified))||SegmentDialoguePending||SegmentRemaining<=0;
    void CachePlayer()
    {
        if(cachedPlayer==player)return;cachedPlayer=player;
        if(player!=null){vitality=player.GetComponent<GuardianEncounterVitality>();if(vitality==null)vitality=player.gameObject.AddComponent<GuardianEncounterVitality>();vitality.Initialize(this);}
        playerBody=player!=null?player.GetComponent<CharacterController>():null;
        playerDodge=player!=null?player.GetComponent<SolPortableDodge>():null;
    }
    void UpdateCombat()
    {
        if(Time.deltaTime<=0)return;CachePlayer();
        if(CombatSuspended){State=CombatState.Waiting;combatTime=pushTime=chaseSpeed=0;comboRemaining=comboStep=0;RestPose();return;}
        if(pushTime>0){
            if(playerBody!=null&&playerBody.enabled&&(playerDodge==null||!playerDodge.IsInvulnerable))playerBody.Move(pushDirection*knockbackSpeed*Mathf.Min(Time.deltaTime,pushTime));
            pushTime=Mathf.Max(0,pushTime-Time.deltaTime);
        }
        Vector3 delta=player.position-transform.position;delta.y=0;float distance=delta.magnitude;
        Vector3 sample=observedPlayer?(player.position-lastObservedPosition)/Mathf.Max(.001f,Time.deltaTime):Vector3.zero;sample.y=0;playerVelocity=Vector3.Lerp(playerVelocity,Vector3.ClampMagnitude(sample,15),1-Mathf.Exp(-8*Time.deltaTime));lastObservedPosition=player.position;observedPlayer=true;
        if(State==CombatState.Windup){
            combatTime+=Time.deltaTime;chaseSpeed=0;
            float u=Mathf.Clamp01(combatTime/CurrentWindup);
            // Commit early enough for the player to read the complete danger area.
            if(u<(rhythmicCombat?.36f:.55f)&&distance>.01f){transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(delta),Time.deltaTime*115);attackForward=transform.forward;if(CurrentAttack==AttackKind.Charge)PlanCharge(distance);}
            float anticipation=(CurrentAttack==AttackKind.Slam||CurrentAttack==AttackKind.Cleave)?Mathf.Clamp01(u/.68f):u;
            AttackPose(Mathf.SmoothStep(0,1,anticipation),false);
            if(u>=1){
                if(CurrentAttack==AttackKind.Charge && distance>.01f){
                    attackForward=delta.normalized;
                    transform.rotation=Quaternion.LookRotation(attackForward);
                    PlanCharge(distance);
                }
                combatTime=Mathf.Max(0,combatTime-CurrentWindup);
                State=CombatState.Striking;
            }
            return;
        }
        if(State==CombatState.Striking){
            combatTime+=Time.deltaTime;float u=Mathf.Clamp01(combatTime/CurrentStrikeSeconds);
            if(CurrentAttack==AttackKind.Charge){ UpdateCharge(); return; }
            AttackPose(u,true);
            if(u>=1)ResolveImpact();return;
        }
        if(State==CombatState.Recovery){
            combatTime+=Time.deltaTime;float u=Mathf.Clamp01(combatTime/CurrentRecovery);
            bool sampledRecovery = authoredMotion && authoredMotion.ModelAttack(CurrentAttack, u, false, recovering: true);
            if (!sampledRecovery && authoredMotion && (CurrentAttack == AttackKind.Charge || CurrentAttack == AttackKind.Slam))
            {
                const float followThrough = .70f;
                if (u < followThrough)
                    sampledRecovery = authoredMotion.Sample(CurrentAttack,
                        Mathf.Lerp(recoverySample, 1f, u / followThrough), 1f);
                else
                {
                    RestPose();
                    sampledRecovery = true;
                }
            }
            if (!sampledRecovery)
            {
                float settle=Mathf.SmoothStep(0,1,Mathf.Clamp01((u-.13f)/.87f));
                visual.localPosition=Vector3.Lerp(recoveryPosition,visualRest,settle);
                Quaternion rest=visualRotationRest*Quaternion.Euler(lastPerfect?-7*Mathf.Sin(u*Mathf.PI):0,0,0);
                visual.localRotation=Quaternion.Slerp(recoveryBody,rest,settle);
                if(leftArm!=null)leftArm.localRotation=Quaternion.Slerp(recoveryLeftArm,Quaternion.identity,settle);
                if(rightArm!=null)rightArm.localRotation=Quaternion.Slerp(recoveryRightArm,Quaternion.identity,settle);
                if(leftLeg!=null)leftLeg.localRotation=Quaternion.Slerp(recoveryLeftLeg,Quaternion.identity,settle);
                if(rightLeg!=null)rightLeg.localRotation=Quaternion.Slerp(recoveryRightLeg,Quaternion.identity,settle);
            }
            if(u>=1){
                if(rhythmicCombat && !lastPerfect && comboRemaining>0 && TryComboFollowup(distance))return;
                comboRemaining=comboStep=0;State=CombatState.Repositioning;combatTime=0;
                repositionTime=CurrentAttack==AttackKind.Slam?.82f:.52f+(phraseSerial%3)*.14f;
                float side=Mathf.Abs(Vector3.Dot(playerVelocity,transform.right))>1?-Mathf.Sign(Vector3.Dot(playerVelocity,transform.right)):(phraseSerial%2==0?1:-1);
                repositionDirection=CurrentAttack==AttackKind.Slam?-transform.forward*.8f+transform.right*side*.35f:transform.right*side*.9f+transform.forward*(distance>6?.3f:-.3f);
                if (CombatPhase > 0 && !lastPerfect)
                {
                    // Close from a flank after a light hit, then disengage after a heavy one.
                    bool heavy = CurrentAttack == AttackKind.Slam || CurrentAttack == AttackKind.Cleave;
                    repositionDirection = transform.right * side + transform.forward * (heavy ? -1.4f : .65f);
                    repositionTime = heavy ? .85f : .48f;
                }
            }
            return;
        }
        if(distance>detectionRange||Mathf.Abs(player.position.y-transform.position.y)>6){State=CombatState.Waiting;RestPose();return;}
        if(distance>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(delta),Time.deltaTime*125);
        if(State==CombatState.Repositioning){
            combatTime+=Time.deltaTime;
            Vector3 before=transform.position;MoveWithAvoidance(repositionDirection.normalized*Mathf.Max(0,moveSpeed)*(1.55f+.3f*CombatPhase)*Time.deltaTime);WalkPose(Vector3.Distance(before,transform.position));
            if(combatTime>=repositionTime||distance>8){State=CombatState.Waiting;combatTime=0;readyAt=Time.time+(rhythmicCombat?.2f+(phraseSerial%3)*.09f:.08f);}return;
        }
                if(Time.time>=readyAt&&TryChooseAttack(distance,out AttackKind selected)&&TryStartAttack(selected)){
            phraseSerial++;
            if(rhythmicCombat&&selected!=AttackKind.Charge&&selected!=AttackKind.Slam){
                comboRemaining=selected==AttackKind.Sweep?(CombatPhase>=1&&phraseSerial%2==0?2:1):(CombatPhase>=1?1:0);
            }
            return;
        }
        if(distance<=EffectiveAttackRange*.9f){
            State=CombatState.Chasing;
            float side=phraseSerial%2==0?1f:-1f;
            Vector3 before=transform.position;
            SafeMove(transform.right*side*moveSpeed*.6f*Time.deltaTime);
            WalkPose(Vector3.Distance(before,transform.position));
            return;
        }
        State=CombatState.Chasing;
        float speed=moveSpeed*1.18f*(IsAngry?1.12f:1)*(1-(calming!=null?calming.CalmedStages:0)*.04f),stop=EffectiveAttackRange*.88f;
        chaseSpeed=Mathf.MoveTowards(chaseSpeed,Mathf.Min(Mathf.Max(0,speed),Mathf.Sqrt(2*acceleration*Mathf.Max(0,distance-stop))),acceleration*Time.deltaTime);
        float orbit=distance<EffectiveAttackRange+3?.52f*(phraseSerial%2==0?1:-1):0;
        Vector3 direction=(delta.normalized+Vector3.Cross(Vector3.up,delta.normalized)*orbit).normalized;
        Vector3 oldPosition=transform.position;MoveWithAvoidance(direction*Mathf.Min(chaseSpeed*Time.deltaTime,Mathf.Max(0,distance-stop)));WalkPose(Vector3.Distance(oldPosition,transform.position));
    }
    bool TryChooseAttack(float distance,out AttackKind selected)
    {
        selected=AttackKind.Sweep;
        if(Blocked(transform.position+Vector3.up*2,player.position+Vector3.up,0))return false;
        if (AttackCount == 0) { selected = AttackKind.Charge; return true; }
        if (AttackCount == 1) { selected = AttackKind.Slam; return distance <= (attackRange + 1.2f) * attackReachMultiplier; }
        float best=float.NegativeInfinity;
        Vector3 toward=player.position-transform.position;toward.y=0;
        float sideSpeed=Mathf.Abs(Vector3.Dot(playerVelocity,transform.right));
        bool behind=toward.sqrMagnitude>.01f&&Vector3.Dot(transform.forward,toward.normalized)<.35f;
        for(int i=0;i<5;i++){
            var kind=(AttackKind)i;if(Time.time<attackReadyTimes[i])continue;
            bool near=distance<=EffectiveAttackRange+.1f;
            if(kind==AttackKind.Charge&&(distance<6*attackReachMultiplier||Time.time<nextChargeAt))continue;
            if(kind==AttackKind.Cleave&&(distance<EffectiveAttackRange*.75f||distance>8*attackReachMultiplier))continue;
            if((kind==AttackKind.Sweep||kind==AttackKind.Slam||kind==AttackKind.Spin)&&!near)continue;
            float score=kind==AttackKind.Sweep?1.1f:kind==AttackKind.Slam?1:kind==AttackKind.Spin?.95f:kind==AttackKind.Cleave?1.15f:1.3f;
            if(kind==lastAttack)score-=1.4f;else if(kind==previousAttack)score-=.45f;
            if(kind==AttackKind.Spin&&(behind||sideSpeed>3))score+=.65f;
            if(kind==AttackKind.Sweep&&sideSpeed>2)score+=.3f;
            if(kind==AttackKind.Charge&&Vector3.Dot(playerVelocity,toward.normalized)>1.5f)score+=.4f;
                        score+=Mathf.Clamp((AttackCount-lastUsedAt[i])*.12f,0,.65f);
            if(CombatPhase==1&&kind==AttackKind.Spin)score+=.25f;
            if(CombatPhase==2&&kind==AttackKind.Cleave)score+=.35f;
            score+=.2f*Mathf.Sin((phraseSerial+1)*(i+2)*1.7f);
            if(score>best){best=score;selected=kind;}
        }
        return !float.IsNegativeInfinity(best);
    }
    bool TryComboFollowup(float distance){
                if(CombatSuspended)return false;
        if(distance>EffectiveAttackRange+1.2f){
            if(CombatPhase<2 || distance<8f || Time.time<nextChargeAt ||
               Blocked(transform.position+Vector3.up*2,player.position+Vector3.up,0))return false;
            State=CombatState.Waiting;
            if(TryStartAttack(AttackKind.Charge))return true;
            State=CombatState.Recovery;
            return false;
        }
                // Distinct musical phrases: alternating hands, sweep–cleave and turn–slam.
        AttackKind next=CurrentAttack==AttackKind.Sweep?
            (comboRemaining>1?AttackKind.Sweep:phraseSerial%2==0?AttackKind.Cleave:AttackKind.Slam):
            CurrentAttack==AttackKind.Spin?(phraseSerial%2==0?AttackKind.Slam:AttackKind.Cleave):AttackKind.Sweep;
        int remaining=comboRemaining-1,step=comboStep+1;
        State=CombatState.Waiting;continuingCombo=true;
        bool started=TryStartAttack(next);continuingCombo=false;
        if(started){comboRemaining=remaining;comboStep=step;return true;}
        State=CombatState.Recovery;return false;
    }
    public void ApplyConversationPose(float calm,bool angry){
        if(visual==null)return;BodyPose(angry?-5:Mathf.Lerp(2,7,calm),0,0);
        Pose(leftArm,angry?-32:Mathf.Lerp(-16,4,calm));Pose(rightArm,angry?-28:Mathf.Lerp(-12,6,calm));
    }
    public void ResetEncounterAfterDefeat(){
        if(calming!=null)calming.ResetEncounter();
        ResetDodgeBar();comboRemaining=comboStep=0;rewardedDodge=-1;observedPlayer=false;
        transform.position=standingPosition;State=CombatState.Waiting;readyAt=Time.time+3;
        if(attackArc!=null)attackArc.enabled=false;
    }
    void MoveWithAvoidance(Vector3 step)
    {
        if(SafeMove(step)||step.sqrMagnitude<.000001f)return;
        float preferred=AttackCount%2==0?1:-1;
        for(int i=0;i<4;i++){float angle=(i/2+1)*35*(i%2==0?preferred:-preferred);if(SafeMove(Quaternion.AngleAxis(angle,Vector3.up)*step*.8f))return;}
    }
    public void HoldForBriefing(){State=CombatState.Waiting;combatTime=pushTime=chaseSpeed=0;impactUntil=0;DodgeCueVisible=false;observedPlayer=false;}
    public void ContinueAfterBriefing(){HoldForBriefing();readyAt=Time.time+2.2f;}
    public bool TryStartAttack(AttackKind kind)
    {
        if(!isActiveAndEnabled||!HasEmerged||CombatSuspended||State==CombatState.Windup||State==CombatState.Striking||State==CombatState.Recovery)return false;
        Vector3 delta=player.position-transform.position;delta.y=0;float distance=delta.magnitude;
        if(distance>(kind==AttackKind.Charge?MaxChargeTravel+ChargeContact:kind==AttackKind.Cleave?8f*attackReachMultiplier:kind==AttackKind.Spin?(attackRange+2f)*attackReachMultiplier:kind==AttackKind.Slam?(attackRange+1.2f)*attackReachMultiplier:(attackRange+.5f)*attackReachMultiplier))return false;
        if(!continuingCombo){comboRemaining=comboStep=0;}
        if(kind==AttackKind.Sweep)sweepSide=sweepSerial++%2==0?1:-1;
        CurrentAttack=kind;attackOrigin=transform.position;
        if(delta.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(delta);
        chargeBraking=false;attackForward=transform.forward;actualTravel=0;lastPerfect=false;combatTime=chaseSpeed=0;
        if(kind==AttackKind.Charge)PlanCharge(distance);
        State=CombatState.Windup;if(combatFX!=null)combatFX.Prepare(kind);return true;
    }
    const float ChargeContact = 2.3f;
    const float ChargeSpeed = 26f;
    const float MaxChargeTravel = 18f;
    bool chargeBraking;
    float brakeRemaining;

    bool ChargeTouches(Vector3 point)
    {
        Vector3 offset = point - transform.position;
        if (Mathf.Abs(offset.y) >= 3.2f) return false;
        offset.y = 0;
        return offset.sqrMagnitude <= ChargeContact * ChargeContact &&
            !Blocked(transform.position + Vector3.up * 2, point + Vector3.up, 0);
    }

    void UpdateCharge()
    {
        // The locked endpoint applies to both a miss and perfect-dodge braking.
        float remaining = Mathf.Max(0f, plannedTravel - actualTravel);
        float brakingDistance = chargeBraking ? Mathf.Min(remaining, brakeRemaining) : remaining;
        float speed = Mathf.Clamp(Mathf.Sqrt(2f * 130f * brakingDistance), 8f, ChargeSpeed);
        if (chargeBraking) speed = Mathf.Min(speed, 16f);
        float travel = speed * Time.deltaTime;
        float progress = actualTravel / Mathf.Max(.1f, plannedTravel);
        AttackPose(Mathf.Clamp01(progress), true);

        while (true)
        {
            if (!chargeBraking)
            {
                bool contact = ChargeTouches(player.position);
                bool perfect = playerDodge != null && playerDodge.IsDodging &&
                    playerDodge.DodgeAge <= EffectivePerfectDodgeWindow &&
                    playerDodge.DodgeCount != rewardedDodge &&
                    (contact || ChargeTouches(playerDodge.DodgeStartPosition));
                if (perfect)
                {
                    chargeBraking = true;
                    brakeRemaining = Mathf.Min(3f, remaining);
                    travel = Mathf.Min(travel, 16f * Time.deltaTime);
                }
                else if (contact && (playerDodge == null || !playerDodge.IsInvulnerable))
                {
                    ResolveImpact();
                    return;
                }
            }

            float available = chargeBraking ? Mathf.Min(remaining, brakeRemaining) : remaining;
            if (available <= .001f)
            {
                ResolveImpact(chargeBraking, allowDamage: false);
                return;
            }
            if (travel <= .0001f) return;

            float step = Mathf.Min(.5f, Mathf.Min(available, travel));
            if (!SafeMove(attackForward * step))
            {
                ResolveImpact(chargeBraking, allowDamage: false);
                return;
            }
            travel -= step;
            remaining -= step;
            actualTravel += step;
            if (chargeBraking) brakeRemaining -= step;
        }
    }

    void PlanCharge(float distance)
    {
        plannedTravel = Mathf.Clamp(distance - ChargeContact + .05f, 0f, MaxChargeTravel);
        var hits = Physics.SphereCastAll(attackOrigin + Vector3.up * 2f, 1.2f, attackForward, plannedTravel,
            ~0, QueryTriggerInteraction.Ignore);
        foreach (var hit in hits)
            if (!hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(player))
                plannedTravel = Mathf.Min(plannedTravel, Mathf.Max(0f, hit.distance - .12f));
    }
    bool SafeMove(Vector3 step)
    {
        if(step.sqrMagnitude<.0000001f)return false;
        Vector3 next=transform.position+step;
        if(Blocked(transform.position+Vector3.up*2,next+Vector3.up*2,1.2f))return false;
        int count=Physics.RaycastNonAlloc(next+Vector3.up*2,Vector3.down,groundHits,4f,~0,QueryTriggerInteraction.Ignore);
        bool found=false;float level=float.NegativeInfinity;
        for(int i=0;i<count;i++){var hit=groundHits[i];if(hit.transform.IsChildOf(transform)||player!=null&&hit.transform.IsChildOf(player)||hit.normal.y<.7f||Mathf.Abs(hit.point.y+.03f-transform.position.y)>.6f)continue;if(hit.point.y>level){level=hit.point.y;found=true;}}
        if(!found)return false;next.y=Mathf.Lerp(transform.position.y,level+.03f,1-Mathf.Exp(-16*Time.deltaTime));transform.position=next;return true;
    }
    void WalkPose(float travelled)
    {
        stridePhase+=travelled*1.65f;float amplitude=Mathf.Clamp01(travelled/Mathf.Max(.0001f,moveSpeed*Time.deltaTime));float stride=Mathf.Sin(stridePhase)*amplitude;
        visual.localPosition=Vector3.Lerp(visual.localPosition,visualRest+Vector3.up*Mathf.Abs(stride)*.09f,1-Mathf.Exp(-12*Time.deltaTime));
        visual.localRotation=Quaternion.Slerp(visual.localRotation,visualRotationRest*Quaternion.Euler(amplitude*4,0,-stride*2),1-Mathf.Exp(-12*Time.deltaTime));
        Pose3(leftArm,stride*20,0,-6);Pose3(rightArm,-stride*20,0,6);
        Pose3(leftLeg,-stride*21,0,-3);Pose3(rightLeg,stride*21,0,3);
        if (authoredMotion) authoredMotion.Walk(stridePhase, amplitude);
    }
    void AttackPose(float u,bool striking)
    {
        if (authoredMotion && authoredMotion.ModelAttack(CurrentAttack,
            striking ? u : Mathf.Clamp01(combatTime / CurrentWindup), striking)) return;
        if (authoredMotion && (CurrentAttack == AttackKind.Charge || CurrentAttack == AttackKind.Slam))
        {
            bool leap = CurrentAttack == AttackKind.Slam;
            float progress = striking ? u : Mathf.Clamp01(combatTime / CurrentWindup);
            // Jump take reaches its apex at sample 40 and strikes the floor at sample 60.
            float apex = leap ? 40f / 120f : .34f;
            float impact = leap ? .50f : .67f;
            float sample = striking ? Mathf.Lerp(apex, impact, progress)
                : apex * progress;
            attackSample = sample;
            if (authoredMotion.Sample(CurrentAttack, sample, striking ? 1f : Mathf.Clamp01(progress * 8f))) return;
        }
        float side=sweepSide;
        // Preparation, held tension, explosive release and follow-through share continuous end poses.
        float release=Mathf.SmoothStep(0,1,Mathf.Clamp01((u-.12f)/.88f));
        if(CurrentAttack==AttackKind.Spin){
            float turn=striking?Mathf.Lerp(-58,302,release):-58*u;
            Pose3(leftArm,-18,0,-76);Pose3(rightArm,-18,0,76);
            Pose3(leftLeg,9,0,-6);Pose3(rightLeg,-9,0,6);BodyPose(7,turn,-.18f);
        }else if(CurrentAttack==AttackKind.Cleave){
            float angle=striking?Mathf.Lerp(-164,68,release):-164*u;
            Pose3(rightArm,angle,-12,12);Pose3(leftArm,angle*.83f,15,-10);
            Pose3(leftLeg,-13,0,-5);Pose3(rightLeg,16,0,5);
            BodyPose(striking?Mathf.Lerp(-13,23,release):-13*u,striking?Mathf.Lerp(-12,14,release):-12*u,-.19f);
        }else if(CurrentAttack==AttackKind.Slam){
            float swing=striking?Mathf.Pow(release,1.35f):u;
            float angle=striking?Mathf.Lerp(-158,61,swing):-158*u;
            Pose3(leftArm,angle,0,-12);Pose3(rightArm,angle,0,12);
            Pose3(leftLeg,striking?Mathf.Lerp(13,-9,swing):13*u,0,-7);
            Pose3(rightLeg,striking?Mathf.Lerp(13,-9,swing):13*u,0,7);
            BodyPose(striking?Mathf.Lerp(-12,25,swing):-12*u,0,striking?Mathf.Lerp(-.28f,-.43f,swing):-.28f*u);
        }else if(CurrentAttack==AttackKind.Charge){
            float drive=striking?release:u;float angle=striking?Mathf.Lerp(-64,35,drive):-64*u;
            Pose3(leftArm,angle,0,-14);Pose3(rightArm,angle,0,14);
            float stride=striking?Mathf.Sin(u*Mathf.PI*4)*22:12*u;
            Pose(leftLeg,stride);Pose(rightLeg,-stride);BodyPose(striking?Mathf.Lerp(20,11,drive):20*u,0,-.19f);
        }else{
            var active=side>0?rightArm:leftArm;var other=side>0?leftArm:rightArm;
            Pose3(active,striking?Mathf.Lerp(-42,37,release):-42*u,
                (striking?Mathf.Lerp(-32,61,release):-32*u)*side,
                (striking?Mathf.Lerp(-86,58,release):-86*u)*side);
            Pose3(other,-16,0,15*side);
            Pose3(leftLeg,side*10,0,-5);Pose3(rightLeg,-side*10,0,5);
            BodyPose(7,(striking?Mathf.Lerp(-28,30,release):-28*u)*side,-.12f);
        }
    }    void BodyPose(float pitch,float yaw,float drop){visual.localPosition=Vector3.Lerp(visual.localPosition,visualRest+Vector3.up*drop,1-Mathf.Exp(-18*Time.deltaTime));visual.localRotation=Quaternion.Slerp(visual.localRotation,visualRotationRest*Quaternion.Euler(pitch,yaw,0),1-Mathf.Exp(-18*Time.deltaTime));}
    void Pose3(Transform limb, float x, float y, float z)
    {
        if (limb == null) return;
        bool combatArm = authoredMotion && authoredMotion.HasModelRig &&
            (State == CombatState.Windup || State == CombatState.Striking) &&
            (limb == rightArm || limb == leftArm);
        if (combatArm)
        {
            x = Mathf.Clamp(x, -143f, 56f);
            y = Mathf.Clamp(y, -22f, 22f);
            z = Mathf.Clamp(z, -55f, 55f);
        }
        var target = Quaternion.Slerp(limb.localRotation, Quaternion.Euler(x, y, z),
            1f - Mathf.Exp(-24f * Time.deltaTime));
        limb.localRotation = combatArm
            ? Quaternion.RotateTowards(limb.localRotation, target, 470f * Time.deltaTime)
            : target;
    }
    void ResolveImpact(bool chargeDodged = false, bool allowDamage = true)
    {
        recoverySample = attackSample;
        AttackCount++;impactUntil=Time.time+.45f;
        bool actualThreat=(CurrentAttack==AttackKind.Charge ? ChargeTouches(player.position) : Threatens(player.position))&&playerBody!=null&&playerBody.enabled;
        bool avoided=chargeDodged || CurrentAttack!=AttackKind.Charge && playerDodge!=null&&playerDodge.IsDodging&&playerDodge.DodgeAge<=EffectivePerfectDodgeWindow&&playerDodge.DodgeCount!=rewardedDodge&&playerBody!=null&&playerBody.enabled&&(actualThreat||Threatens(playerDodge.DodgeStartPosition));
        bool hit=false;
        if(avoided){rewardedDodge=playerDodge.DodgeCount;PerfectDodgeCount++;perfectUntil=Time.unscaledTime+1f;lastPerfect=true;PerfectDodge?.Invoke();}
        else if(allowDamage&&actualThreat&&(playerDodge==null||!playerDodge.IsInvulnerable)){HitCount++;hit=true;if(vitality!=null)vitality.TakeDamage(GetAttackDamage(CurrentAttack));Vector3 delta=player.position-transform.position;delta.y=0;pushDirection=delta.sqrMagnitude>.01f?delta.normalized:attackForward;pushTime=CurrentAttack==AttackKind.Slam?.35f:.28f;}
        if(combatFX!=null)combatFX.Impact(CurrentAttack,CurrentAttack==AttackKind.Slam?transform.position:transform.position+attackForward*1.7f,avoided,hit);
        lastUsedAt[(int)CurrentAttack]=AttackCount;previousAttack=lastAttack;lastAttack=CurrentAttack;attackReadyTimes[(int)CurrentAttack]=Time.time+(CurrentAttack==AttackKind.Spin?7:CurrentAttack==AttackKind.Slam?5:3.5f);if(CurrentAttack==AttackKind.Charge)nextChargeAt=Time.time+5;
        recoveryPosition=visual.localPosition;recoveryBody=visual.localRotation;
        recoveryLeftArm=leftArm!=null?leftArm.localRotation:Quaternion.identity;recoveryRightArm=rightArm!=null?rightArm.localRotation:Quaternion.identity;
        recoveryLeftLeg=leftLeg!=null?leftLeg.localRotation:Quaternion.identity;recoveryRightLeg=rightLeg!=null?rightLeg.localRotation:Quaternion.identity;
        State=CombatState.Recovery;combatTime=0;
    }
    bool Blocked(Vector3 from,Vector3 to,float radius)
    {
        var delta=to-from;if(delta.sqrMagnitude<.000001f)return false;
        var hits=radius>0?Physics.SphereCastAll(from,radius,delta.normalized,delta.magnitude,~0,QueryTriggerInteraction.Ignore):
            Physics.RaycastAll(from,delta.normalized,delta.magnitude,~0,QueryTriggerInteraction.Ignore);
        foreach(var hit in hits)if(!hit.transform.IsChildOf(transform)&&!hit.transform.IsChildOf(player))return true;
        return false;
    }
    void RestPose()
    {
        chaseSpeed=0;RestBody();
        Pose(leftArm,0);Pose(rightArm,0);Pose(leftLeg,0);Pose(rightLeg,0);
    }
    void RestBody(){visual.localRotation=Quaternion.Slerp(visual.localRotation,visualRotationRest,1-Mathf.Exp(-12*Time.deltaTime));visual.localPosition=Vector3.Lerp(visual.localPosition,visualRest+Vector3.up*(Mathf.Sin(Time.time*1.5f)*.045f),1-Mathf.Exp(-12*Time.deltaTime));}
    bool Threatens(Vector3 position)
    {
        Vector3 delta=position-attackOrigin;float height=Mathf.Abs(delta.y);delta.y=0;
        if(height>=3.2f)return false;
        Vector3 from=attackOrigin;
        if(RadialAttack){if(delta.magnitude>RadialReach)return false;}
        else if(LineAttack){float forward=Vector3.Dot(delta,attackForward),side=Mathf.Abs(Vector3.Dot(delta,Vector3.Cross(Vector3.up,attackForward)));float reach=plannedTravel+ChargeContact;if(CurrentAttack==AttackKind.Cleave)reach=LineReach;if(forward<0||forward>reach||side>LineHalfWidth)return false;if(CurrentAttack==AttackKind.Charge)from=attackOrigin+attackForward*Mathf.Clamp(forward,0,actualTravel);}
        else if(delta.magnitude>(attackRange+.5f)*attackReachMultiplier||delta.sqrMagnitude>.001f&&Vector3.Dot(attackForward,delta.normalized)<.09f)return false;
        return !Blocked(from+Vector3.up*2,position+Vector3.up,0);
    }
    void CreateAttackArc()
    {
        var go=new GameObject("Aviso do golpe - ambar");go.transform.SetParent(transform,false);
        attackArc=go.AddComponent<LineRenderer>();attackArc.useWorldSpace=true;attackArc.positionCount=41;
        attackArc.widthMultiplier=.07f;attackArc.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        attackArc.receiveShadows=false;
        attackMaterial=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        attackMaterial.SetFloat("_Surface",1);attackMaterial.SetFloat("_ZWrite",0);
        attackMaterial.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        attackMaterial.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        attackMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");attackMaterial.renderQueue=3000;
        attackArc.sharedMaterial=attackMaterial;attackArc.enabled=false;
    }
    void UpdateAttackArc(){if(attackArc!=null)attackArc.enabled=false;}
    public void ResetDodgeBar()
    {
        PerfectDodgeCount=0;perfectUntil=impactUntil=0;readyAt=Time.time+2.6f;
        State=CombatState.Recovery;combatTime=pushTime=chaseSpeed=0;
    }
    public void ContinueAfterDialogue()
    {
        perfectUntil=impactUntil=0;readyAt=Time.time+2.6f;
        State=CombatState.Recovery;combatTime=pushTime=chaseSpeed=0;
    }
    public bool TryStartEmergence()
    {
        if(!isActiveAndEnabled||HasStarted||gate==null||visual==null)return false;
        HasStarted=true;IsEmerging=true;entrance=StartCoroutine(Emerge());return true;
    }
    internal static IEnumerator RaiseGate(Transform door, Vector3 closed, float height, float seconds)
    {
        Vector3 lift = Vector3.up * height;
        if (door.parent != null) lift = door.parent.InverseTransformVector(lift);
        float duration = Mathf.Max(.1f, seconds * 1.18f);
        for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = elapsed / duration;
            float progress = t * t * t * (10f + t * (-15f + 6f * t));
            door.localPosition = closed + lift * progress;
            yield return null;
        }
        door.localPosition = closed + lift;
    }

    IEnumerator SwingBossGate()
    {
        // Use only referenced faces: the separated door mesh also stores unused facade vertices.
        var filter = gate.GetComponent<MeshFilter>();
        var mesh = filter != null ? filter.sharedMesh : null;
        if (mesh == null || !mesh.isReadable)
        {
            yield return RaiseGate(gate, gateClosed, gateLift, openingSeconds);
            yield break;
        }
        Vector3 outward = Vector3.ProjectOnPlane(standingPosition - insidePosition, Vector3.up).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, outward);
        Vector3 start = gate.position;
        Quaternion facing = gate.rotation;
        float left = float.PositiveInfinity;
        float depth = 0f;
        var vertices = mesh.vertices;
        foreach (int index in mesh.triangles)
        {
            Vector3 offset = gate.TransformPoint(vertices[index]) - start;
            float side = Vector3.Dot(offset, right);
            if (side >= left) continue;
            left = side;
            depth = Vector3.Dot(offset, outward);
        }
        if (float.IsInfinity(left)) yield break;
        Vector3 hinge = start + right * left + outward * depth;
        float seconds = Mathf.Max(.2f, openingSeconds * 1.18f);
        for (float elapsed = 0f; ; elapsed += Time.deltaTime)
        {
            float t = Mathf.Clamp01(elapsed / seconds);
            float eased = t*t*t*(10f+t*(-15f+6f*t));
            Quaternion turn = Quaternion.AngleAxis(96f * eased, Vector3.up);
            gate.SetPositionAndRotation(hinge + turn * (start - hinge), turn * facing);
            if (t >= 1f) break;
            yield return null;
        }
    }

    public float EntranceWalkDuration => Mathf.Max(walkSeconds, Vector3.Distance(insidePosition, standingPosition) / 4.4f);

    IEnumerator Emerge()
    {
        transform.position=insidePosition;
        transform.rotation=Quaternion.LookRotation((standingPosition-insidePosition).normalized);
        if(entranceDebris!=null)entranceDebris.Play();
        yield return SwingBossGate();
        visual.gameObject.SetActive(true);bannerUntil=Time.unscaledTime+EntranceWalkDuration+2f;
        stridePhase = 0f;
        float pathLength = Vector3.Distance(insidePosition, standingPosition);
        float duration = EntranceWalkDuration;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float time = elapsed / duration;
            // Nearly constant speed, with a short ease in and out.
            const float ramp = .08f;
            float progress = time < ramp ? time * time / (2f * ramp)
                : time > 1f - ramp ? 1f - ramp - (1f - time) * (1f - time) / (2f * ramp)
                : time - ramp * .5f;
            progress /= 1f - ramp;
            var previous = transform.position;
            transform.position = Vector3.Lerp(insidePosition, standingPosition, progress);
            float pace = Mathf.Clamp01(Mathf.Min(time, 1f - time) / ramp);
            if (!authoredMotion || !authoredMotion.EntranceWalk(pathLength * progress, pace))
                WalkPose(Vector3.Distance(previous, transform.position));
            yield return null;
        }
        transform.position = standingPosition;
        if (!authoredMotion || !authoredMotion.EntranceWalk(pathLength, 0f))
            RestPose();
        if(bodyCollider!=null)bodyCollider.enabled=true;
        HasEmerged=true;readyAt=Mathf.Max(readyAt,Time.time+1.8f);IsEmerging=false;entrance=null;
    }
    static void Pose(Transform limb,float angle){if(limb!=null)limb.localRotation=Quaternion.Slerp(limb.localRotation,Quaternion.Euler(angle,0,0),1-Mathf.Exp(-24*Time.deltaTime));}
    void OnDisable()
    {
        if(entrance!=null)StopCoroutine(entrance);entrance=null;
        if(!cached)return;
        if(gate!=null){gate.localPosition=gateClosed;gate.localRotation=gateRotation;}
        if(visual!=null){visual.localPosition=visualRest;visual.localRotation=visualRotationRest;visual.gameObject.SetActive(false);}
        if(bodyCollider!=null)bodyCollider.enabled=false;
        HasStarted=HasEmerged=IsEmerging=false;
        State=CombatState.Waiting;combatTime=pushTime=chaseSpeed=0;
        DodgeCueVisible=false;PerfectDodgeCount=0;displayedSegment=barTrail=1;barVelocity=trailVelocity=0;rewardedDodge=-1;perfectUntil=impactUntil=readyAt=nextChargeAt=0;actualTravel=plannedTravel=0;lastPerfect=false;
        if(attackArc!=null)attackArc.enabled=false;
        System.Array.Clear(attackReadyTimes,0,attackReadyTimes.Length);observedPlayer=false;playerVelocity=Vector3.zero;
        if(visual!=null)RestPose();
    }
    void DrawDodgeBar(){
        if(!HasEmerged||player==null||vitality!=null&&vitality.IsDown||cinematic!=null&&cinematic.IsPlaying||Vector3.Distance(player.position,transform.position)>detectionRange)return;
        float scale=GuardianHealthBars.Scale;Rect r=GuardianHealthBars.BossRect;
        GuardianPresentation.GlowingTitle(new Rect(r.x,r.y-39*scale,r.width,35*scale),IsPacified?"Guardião acalmado":"Guardião da Arena",Mathf.RoundToInt(28*scale));
        GuardianHealthBars.Draw(r,displayedSegment,false,barTrail);
    }    void OnDestroy(){if(attackMaterial!=null)Destroy(attackMaterial);if(barGradient!=null)Destroy(barGradient);if(barGlow!=null)Destroy(barGlow);}
    void OnGUI()
    {
        if(BriefingOpen||calming!=null&&calming.IsOpen)return;
        DrawDodgeBar();

    }
}
