using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(15000)]
public sealed class VenusCoreSequence19 : MonoBehaviour
{
    public Transform leverPivot, grip, standPoint, core;
    public float interactionRadius = 2.4f;
    public static bool Activated { get; private set; }
    public static bool IsCinematic { get; private set; }
    public bool IsPulling { get; private set; }
    public float ContactError { get; private set; }
    public int ContactSamples { get; private set; }
    public bool PuzzlesReady => VenusPuzzleProgress19.AllComplete;
    public const string DomeObjectName = "Torre_T_rmica_V_nus:pSphere1";
    StarterAssets.ThirdPersonController actor;
    Animator animator;
    Transform upper, lower, hand, leftUpper, leftLower, leftHand, chest;
    Quaternion palmFrame;
    Material[] coreMaterials;
    Light coreLight;
    float pullTime;
    bool busy;
    bool professorDemoPermit;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState()
    {
        Activated = VenusPatch30.Restored;IsCinematic=false;
        SceneManager.sceneLoaded -= RestoreExterior;
        SceneManager.sceneLoaded += RestoreExterior;
    }
    public static Renderer FindDome(Scene scene)
    {
        var exact = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == DomeObjectName);
        return exact ? exact.GetComponent<Renderer>() : null;
    }
    static void RestoreExterior(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "FaseVenus") return;
        var dome = FindDome(scene);
        if (dome) { dome.gameObject.SetActive(Activated && !IsCinematic); if (Activated) dome.enabled = true; }
    }
    void Start()
    {
        if (CampaignProgress26.Data.stage >= 4) Activated = true;
        SetCorePower(Activated ? 1 : 0);
        var label = transform.Find("Identificacao da alavanca"); if (label) label.localRotation = Quaternion.identity;
        if (Activated && leverPivot) leverPivot.localRotation = Quaternion.Euler(-55, 0, 0);
    }
    bool InReach(){if(!actor)actor=FindAnyObjectByType<StarterAssets.ThirdPersonController>();return actor&&grip&&standPoint&&Vector3.Distance(actor.transform.position,standPoint.position)<interactionRadius+1f;}
    void Update()
    {
        if (Activated && !IsCinematic) SetCorePower(.97f + Mathf.Sin(Time.time * 2) * .03f);
        if (busy || Activated || Time.timeScale <= 0 || !InReach()) return;
        if ((Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) || (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame)) TryActivate();
    }
    public bool TryActivate()
    {
        // This guard also protects calls from other scripts; the prompt is not the lock.
        if ((!CampaignFlow26.CanActivateVenusCore() && !professorDemoPermit) || (!VenusPuzzleProgress19.AllComplete && !professorDemoPermit) || busy || Activated || IsCinematic || Time.timeScale <= 0 || !core || !leverPivot || !standPoint || !InReach()) return false;
        if (!Application.CanStreamedLevelBeLoaded("FaseVenus")) return false;
        animator = actor.GetComponentInChildren<Animator>();
        if (!animator || !animator.isHuman) return false;
        upper = animator.GetBoneTransform(HumanBodyBones.RightUpperArm); lower = animator.GetBoneTransform(HumanBodyBones.RightLowerArm); hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        leftUpper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm); leftLower = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm); leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        if (!upper || !lower || !hand) return false;
        palmFrame = Quaternion.identity;
        var index = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal); var little = animator.GetBoneTransform(HumanBodyBones.RightLittleProximal);
        if (index && little)
        {
            var fingers = hand.InverseTransformDirection((index.position + little.position) * .5f - hand.position);
            var across = hand.InverseTransformDirection(index.position - little.position);
            if (Vector3.Cross(fingers, across).sqrMagnitude > .0000001f) palmFrame = Quaternion.Inverse(Quaternion.LookRotation(fingers, across));
        }
        busy = IsCinematic = true; ContactError = 0; ContactSamples = 0;
        StartCoroutine(Sequence()); return true;
    }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public bool TryActivateForProfessorDemo()
    {
        if (!actor) actor = FindAnyObjectByType<StarterAssets.ThirdPersonController>();
        if (!actor || !core || !leverPivot || !standPoint || busy || IsCinematic || Time.timeScale <= 0) return false;
        Activated = false;
        foreach (VenusPuzzle19 puzzle in Enum.GetValues(typeof(VenusPuzzle19))) VenusPuzzleProgress19.Complete(puzzle);
        var controller = actor.GetComponent<CharacterController>();
        bool wasEnabled = controller && controller.enabled;
        if (controller) controller.enabled = false;
        actor.transform.SetPositionAndRotation(standPoint.position, standPoint.rotation);
        if (controller) controller.enabled = wasEnabled;
        Physics.SyncTransforms();
        professorDemoPermit = true;
        bool started;
        try { started = TryActivate(); }
        finally { professorDemoPermit = false; }
        return started;
    }
#endif
    void OnGUI()
    {
        if (busy || Activated || Time.timeScale <= 0 || !InReach()) return;
        var style = new GUIStyle(GUI.skin.box) { font = GameTypography.Body, fontSize = 19, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        string text = PuzzlesReady ? "[E / X] Ativar o nucleo de Venus" : "Nucleo bloqueado - resolva os 4 puzzles\nFaltam: " + VenusPuzzleProgress19.MissingPuzzles;
        GUI.Box(new Rect(Screen.width / 2 - 275, Screen.height - 130, 550, 72), text, style);
    }
    void SetCorePower(float power)
    {
        if (!core) return;
        if (coreMaterials == null) coreMaterials = core.GetComponentsInChildren<Renderer>().SelectMany(r => r.materials).ToArray();
        foreach (var material in coreMaterials)
        {
            if (!material) continue;
            var color = Color.Lerp(new Color(.015f, .035f, .04f), new Color(.35f, 1, 1), power);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_EmissionColor")) { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", new Color(.12f, .85f, 1) * (power * 10)); }
        }
        if (!coreLight)
        {
            var lamp = core.Find("Luz do nucleo ativado");
            if (!lamp) { lamp = new GameObject("Luz do nucleo ativado").transform; lamp.SetParent(core, false); }
            coreLight = lamp.GetComponent<Light>(); if (!coreLight) coreLight = lamp.gameObject.AddComponent<Light>();
            coreLight.type = LightType.Point; coreLight.color = new Color(.25f, .85f, 1); coreLight.range = 22;
        }
        coreLight.intensity = power * 12;
    }
    static void SolveArm(Transform root, Transform u, Transform l, Transform h, Vector3 target, float side)
    {
        if (!u || !l || !h) return;
        var shoulder = u.position; float a = Vector3.Distance(shoulder, l.position), b = Vector3.Distance(l.position, h.position);
        var delta = target - shoulder; float distance = Mathf.Clamp(delta.magnitude, .02f, a + b - .001f);
        var direction = delta.sqrMagnitude > .0001f ? delta.normalized : root.forward;
        var pole = Vector3.ProjectOnPlane(root.right * side + Vector3.down * .45f, direction).normalized;
        if (pole.sqrMagnitude < .001f) pole = Vector3.Cross(direction, Vector3.forward).normalized;
        float x = (a * a - b * b + distance * distance) / (2 * distance);
        var elbow = shoulder + direction * x + pole * Mathf.Sqrt(Mathf.Max(0, a * a - x * x));
        u.rotation = Quaternion.FromToRotation(l.position - shoulder, elbow - shoulder) * u.rotation;
        l.rotation = Quaternion.FromToRotation(h.position - l.position, shoulder + direction * distance - l.position) * l.rotation;
    }
    void LateUpdate()
    {
        if (!IsPulling || !actor || !grip || !hand) return;
        float contact = Smooth(.4f, .95f, pullTime) * (1 - Smooth(2.4f, 3.1f, pullTime));
        float pulling = Smooth(1.1f, 2.15f, pullTime);
        if (chest) chest.rotation = Quaternion.AngleAxis((8 - pulling * 12) * contact, actor.transform.right) * chest.rotation;
        // Brace with the free arm while the right hand remains attached to the moving grip.
        var support = transform.TransformPoint(new Vector3(-.2f, 1.05f, -.03f));
        if (leftHand) SolveArm(actor.transform, leftUpper, leftLower, leftHand, Vector3.Lerp(leftHand.position, support, contact * .75f), -1);
        SolveArm(actor.transform, upper, lower, hand, Vector3.Lerp(hand.position, grip.position, contact), 1);
        var wrist = Quaternion.LookRotation(grip.forward, -grip.right) * palmFrame;
        hand.rotation = Quaternion.Slerp(hand.rotation, wrist, contact);
        if (pullTime > 1.1f && pullTime < 2.15f) { ContactError = Mathf.Max(ContactError, Vector3.Distance(hand.position, grip.position)); ContactSamples++; }
    }
    static float Smooth(float from, float to, float time) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, time));
    IEnumerator Sequence()
    {
        bool moveWas = actor.enabled, torchWas = VenusJourneyState.TorchEquipped;
        var input = actor.GetComponent<PlayerInput>(); bool inputWas = input && input.enabled;
        var follow = FindAnyObjectByType<SimpleFollowCamera>(); bool followWas = follow && follow.enabled;
        Camera originalCamera = Camera.main; bool cameraWas = originalCamera && originalCamera.enabled;
        var cc = actor.GetComponent<CharacterController>(); var sourcePosition = actor.transform.position; var sourceRotation = actor.transform.rotation;
        Camera drone = null; bool transitioned = false;
        try
        {
            actor.ResetInteractionLocomotion(); actor.enabled = false; if (input) input.enabled = false; if (follow) follow.enabled = false; VenusJourneyState.EquipTorch(false);
            drone = new GameObject("Camera drone - nucleo de Venus").AddComponent<Camera>();
            if (originalCamera) { drone.CopyFrom(originalCamera); drone.transform.SetPositionAndRotation(originalCamera.transform.position, originalCamera.transform.rotation); originalCamera.enabled = false; }
            drone.enabled = true; drone.nearClipPlane = .08f;
            Vector3 cameraStart = drone.transform.position; Quaternion cameraRotation = drone.transform.rotation;
            IsPulling = true; var pivotRest = leverPivot.localRotation;
            for (float t = 0; t < 3.1f; t += Time.deltaTime)
            {
                pullTime = t; float approach = Smooth(0, .65f, t);
                var desired = Vector3.Lerp(sourcePosition, standPoint.position, approach); desired.y = sourcePosition.y;
                if (cc && cc.enabled) cc.Move(desired - actor.transform.position); else actor.transform.position = desired;
                actor.transform.rotation = Quaternion.Slerp(sourceRotation, standPoint.rotation, approach);
                leverPivot.localRotation = pivotRest * Quaternion.Euler(-55 * Smooth(1.1f, 2.15f, t), 0, 0);
                var eye = standPoint.position - transform.forward * 1.8f + transform.right * 2.2f + Vector3.up * 1.65f;
                drone.transform.position = Vector3.Lerp(cameraStart, eye, Smooth(0, .8f, t));
                var look = Quaternion.LookRotation(transform.position + Vector3.up * 1.25f - drone.transform.position);
                drone.transform.rotation = Quaternion.Slerp(cameraRotation, look, Smooth(0, .8f, t));
                yield return null;
            }
            IsPulling = false; Vector3 start = drone.transform.position; Quaternion startRotation = drone.transform.rotation;
            for (float t = 0; t < 4.5f; t += Time.deltaTime)
            {
                SetCorePower(Smooth(.25f, 2.4f, t)); var center = core.position;
                var eye = center + new Vector3(Mathf.Sin(t * .22f) * 9, 3.5f + t * .45f, -Mathf.Cos(t * .22f) * 9);
                drone.transform.position = Vector3.Lerp(start, eye, Smooth(0, 1.2f, t));
                drone.transform.rotation = Quaternion.Slerp(startRotation, Quaternion.LookRotation(center - drone.transform.position), Smooth(0, 1, t));
                yield return null;
            }
            Activated = true;
            transform.SetParent(null, true); DontDestroyOnLoad(gameObject); DontDestroyOnLoad(drone.gameObject);
            yield return SceneManager.LoadSceneAsync("FaseVenus"); transitioned = true;
            var exterior = SceneManager.GetActiveScene(); actor = FindAnyObjectByType<StarterAssets.ThirdPersonController>();
            if (actor) { moveWas = actor.enabled; actor.enabled = false; input = actor.GetComponent<PlayerInput>(); inputWas = input && input.enabled; if (input) input.enabled = false; }
            follow = FindAnyObjectByType<SimpleFollowCamera>(); followWas = follow && follow.enabled; if (follow) follow.enabled = false;
            originalCamera = Camera.main; cameraWas = originalCamera && originalCamera.enabled; if (originalCamera) originalCamera.enabled = false;
            var all = exterior.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            var marker = all.FirstOrDefault(t => t.name == "Retorno - Venus_TorreCentral");
            if (actor && marker) { var controller = actor.GetComponent<CharacterController>(); bool enabled = controller && controller.enabled; if (controller) controller.enabled = false; actor.transform.SetPositionAndRotation(marker.position, marker.rotation); if (controller) controller.enabled = enabled; }
            var dome = FindDome(exterior); if (!dome) Debug.LogError("Cupula nao encontrada: " + DomeObjectName);
            var tower = all.FirstOrDefault(t => t.name == "Torre central - novo modelo"); var focus = tower ? tower.position + Vector3.up * 14 : new Vector3(0, 18, 5);
            // Activate the exact existing object, in its original position. Keep it enabled afterwards.
            for (float t = 0; t < 5.5f; t += Time.deltaTime)
            {
                if (dome && t >= .85f && !dome.gameObject.activeSelf) { dome.gameObject.SetActive(true); dome.enabled = true; }
                float angle = -.65f + t * .065f;
                drone.transform.position = focus + new Vector3(Mathf.Sin(angle) * 180, 68 + t * 1.5f, -Mathf.Cos(angle) * 180);
                drone.farClipPlane = 1500; drone.transform.LookAt(focus); yield return null;
            }
            if (dome) { dome.gameObject.SetActive(true); dome.enabled = true; }
            VenusPatch30.CompleteRestoration();yield return SceneManager.LoadSceneAsync("Venus_TorreCentral");actor=FindAnyObjectByType<StarterAssets.ThirdPersonController>();if(actor){moveWas=true;actor.enabled=false;input=actor.GetComponent<PlayerInput>();inputWas=true;if(input)input.enabled=false;}follow=FindAnyObjectByType<SimpleFollowCamera>();followWas=follow;originalCamera=Camera.main;cameraWas=true;
        }
        finally
        {
            IsPulling = IsCinematic = busy = false;
            if (drone) Destroy(drone.gameObject); if (originalCamera) originalCamera.enabled = cameraWas;
            if (actor) { actor.ResetInteractionLocomotion(); actor.enabled = moveWas; }
            if (input) input.enabled = inputWas; if (follow) follow.enabled = followWas;
            VenusJourneyState.EquipTorch(torchWas); if (transitioned) Destroy(gameObject);
        }
    }
}
