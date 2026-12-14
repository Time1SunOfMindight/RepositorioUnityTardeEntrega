using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(12000)]
public class SimpleFollowCamera : MonoBehaviour
{
    public enum CameraMode { ThirdPerson, FirstPerson }

    [Header("Alvo")]
    public Transform target;

    [Header("Modo de câmera")]
    public CameraMode currentMode = CameraMode.ThirdPerson;

    [Header("Terceira pessoa")]
    public Vector3 thirdPersonOffset = new Vector3(0f, 2f, -4f);
    public float followSmoothness = 10f;

    [Header("Primeira pessoa")]
    public Vector3 firstPersonOffset = new Vector3(0f, 1.6f, 0.15f);
    public bool rotateTargetInFirstPerson = true;
    public bool hideBodyInFirstPerson = true;

    [Header("Rotação com o mouse")]
    public float mouseSensitivity = 150f;
    public float minPitch = -60f;
    public float maxPitch = 75f;

    [Tooltip("Limites usados na terceira pessoa")]
    public float thirdPersonMinPitch = -20f;
    public float thirdPersonMaxPitch = 60f;

    [Header("Colisao da camera")]
    public bool preventWallClipping = true;
    public LayerMask obstructionLayers = ~0;
    [Min(.1f)] public float collisionRadius = .22f;
    [Min(.01f)] public float wallPadding = .06f;
    [Min(.01f)] public float collisionReturnTime = .18f;
    private readonly RaycastHit[] obstructionHits = new RaycastHit[128];
    private Camera viewCamera;
    private Quaternion orbitRotation;
    private bool orbitReady;
    private float cameraDistance, distanceVelocity;
    private CameraMode previousMode;
    private float yaw;
    private float pitch = 15f;

    private Renderer[] targetRenderers;
    private Transform lastTarget;
    private bool[] bodyOriginalVisibility;

    void Start()
    {
        if (!target || gameObject.scene.name != "TerraCorrigida") return;
        yaw = target.eulerAngles.y;
        pitch = 20f;
        UpdateThirdPerson();
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        if (Time.timeScale <= 0f) return;
        HandleToggleInput();
        CacheRenderersIfNeeded();

        Vector2 mouseDelta = Mouse.current != null
            ? Mouse.current.delta.ReadValue()
            : Vector2.zero;

        // Read the saved setting each frame so changes in the pause menu apply immediately.
        float sensitivity = GamePreferences.Instance != null
            ? GamePreferences.Instance.LookSensitivity
            : Mathf.Clamp(PlayerPrefs.GetFloat("Menu.LookSensitivity", 1f), .1f, 1f);
        yaw += mouseDelta.x * mouseSensitivity * sensitivity / 60f;
        pitch -= mouseDelta.y * mouseSensitivity * sensitivity / 60f;

        float minP = currentMode == CameraMode.FirstPerson
            ? minPitch
            : thirdPersonMinPitch;

        float maxP = currentMode == CameraMode.FirstPerson
            ? maxPitch
            : thirdPersonMaxPitch;

        pitch = Mathf.Clamp(pitch, minP, maxP);

        if (currentMode == CameraMode.ThirdPerson)
            UpdateThirdPerson();
        else
            UpdateFirstPerson();
    }

    void HandleToggleInput()
    {
        if (Keyboard.current != null &&
            Keyboard.current.vKey.wasPressedThisFrame)
        {
            currentMode =
                currentMode == CameraMode.ThirdPerson
                ? CameraMode.FirstPerson
                : CameraMode.ThirdPerson;

            SetBodyVisible(
                !(currentMode == CameraMode.FirstPerson &&
                  hideBodyInFirstPerson));
        }
    }

    bool IsObstruction(Collider collider)
    {
        return collider && !collider.isTrigger &&
            collider.gameObject.scene == gameObject.scene &&
            !collider.transform.IsChildOf(target) &&
            !collider.transform.IsChildOf(transform);
    }

    float ProbeRadius()
    {
        if (!viewCamera) viewCamera = GetComponent<Camera>();
        if (!viewCamera) return Mathf.Max(.1f, collisionRadius);
        float halfHeight = viewCamera.nearClipPlane * Mathf.Tan(viewCamera.fieldOfView * Mathf.Deg2Rad * .5f);
        float nearCorner = halfHeight * Mathf.Sqrt(1f + viewCamera.aspect * viewCamera.aspect);
        return Mathf.Max(collisionRadius, nearCorner + .03f);
    }

    float TargetFrameScale()
    {
        if (!target) return 1f;
        var character = target.GetComponent<CharacterController>();
        if (!character) return 1f;
        float worldHeight = character.bounds.size.y;
        return worldHeight > .1f ? Mathf.Clamp(worldHeight / 1.8f, .25f, 20f) : 1f;
    }

    // Resolve the full intended orbit before smoothing the return distance.
    // Never use last frame's collision-corrected position as the follow target.
    public float FindClearDistance(Vector3 origin, Vector3 destination)
    {
        Vector3 delta = destination - origin;
        float distance = delta.magnitude;
        if (!preventWallClipping || distance < .001f) return distance;
        int count = Physics.SphereCastNonAlloc(origin, ProbeRadius(), delta / distance,
            obstructionHits, distance, obstructionLayers, QueryTriggerInteraction.Ignore);
        float clear = distance;
        if (count == obstructionHits.Length)
        {
            foreach (var hit in Physics.SphereCastAll(origin, ProbeRadius(), delta / distance,
                distance, obstructionLayers, QueryTriggerInteraction.Ignore))
                if (IsObstruction(hit.collider)) clear = Mathf.Min(clear, Mathf.Max(0f, hit.distance - wallPadding));
        }
        else
        {
            for (int i = 0; i < count; i++)
                if (IsObstruction(obstructionHits[i].collider))
                    clear = Mathf.Min(clear, Mathf.Max(0f, obstructionHits[i].distance - wallPadding));
        }
        return clear;
    }

    void UpdateThirdPerson()
    {
        Quaternion desiredRotation = Quaternion.Euler(pitch, yaw, 0f);
        if (!orbitReady || previousMode != currentMode)
        {
            orbitRotation = desiredRotation;
            cameraDistance = 0f;
            distanceVelocity = 0f;
            orbitReady = true;
        }
        else orbitRotation = Quaternion.Slerp(orbitRotation, desiredRotation,
            1f - Mathf.Exp(-Mathf.Max(1f, followSmoothness) * Time.deltaTime));
        float frameScale = TargetFrameScale();
        Vector3 origin = target.position + Vector3.up * (1.5f * frameScale);
        Vector3 desired = target.position + orbitRotation * (thirdPersonOffset * frameScale);
        Vector3 delta = desired - origin;
        float clear = FindClearDistance(origin, desired);
        if (cameraDistance <= 0f || clear < cameraDistance)
        {
            cameraDistance = clear;
            distanceVelocity = 0f;
        }
        else cameraDistance = Mathf.Min(clear, Mathf.SmoothDamp(cameraDistance, clear,
            ref distanceVelocity, collisionReturnTime, Mathf.Infinity, Time.deltaTime));
        transform.position = origin + delta.normalized * cameraDistance;
        if (cameraDistance > .001f) transform.rotation = Quaternion.LookRotation(origin - transform.position);
        previousMode = currentMode;
    }

    void UpdateFirstPerson()
    {
        float frameScale = TargetFrameScale();
        Vector3 scaledOffset = firstPersonOffset * frameScale;
        if (rotateTargetInFirstPerson)
        {
            target.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        Vector3 worldOffset =
            target.right * scaledOffset.x +
            target.up * scaledOffset.y +
            target.forward * scaledOffset.z;

        Vector3 head = target.position + target.up * scaledOffset.y;
        Vector3 desired = target.position + worldOffset;
        transform.position = head + (desired - head).normalized * FindClearDistance(head, desired);
        previousMode = currentMode;
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    void CacheRenderersIfNeeded()
    {
        if (target == lastTarget)
            return;

        SetBodyVisible(true);
        lastTarget = target;
        yaw = target.eulerAngles.y;
        orbitReady = false;
        targetRenderers = target.GetComponentsInChildren<Renderer>();
        bodyOriginalVisibility = new bool[targetRenderers.Length];
        for (int i = 0; i < targetRenderers.Length; i++)
            bodyOriginalVisibility[i] = targetRenderers[i].forceRenderingOff;

        SetBodyVisible(
            !(currentMode == CameraMode.FirstPerson &&
              hideBodyInFirstPerson));
    }

    void SetBodyVisible(bool visible)
    {
        if (targetRenderers == null) return;
        for (int i = 0; i < targetRenderers.Length; i++)
        {
            var renderer = targetRenderers[i];
            if (renderer && (renderer is SkinnedMeshRenderer || renderer is MeshRenderer))
                renderer.forceRenderingOff = bodyOriginalVisibility[i] || !visible;
        }
    }

    void OnDestroy() => SetBodyVisible(true);
}
