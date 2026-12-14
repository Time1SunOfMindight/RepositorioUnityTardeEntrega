using UnityEngine;
using UnityEngine.InputSystem;
using StarterAssets;

[DefaultExecutionOrder(12000)]
public class SolPortableCamera : MonoBehaviour
{
    public enum CameraMode { ThirdPerson, FirstPerson }

    [Header("Alvo")]
    public Transform target;

    [Header("Modo de câmera")]
    public CameraMode currentMode = CameraMode.ThirdPerson;

    [Header("Terceira pessoa")]
    public Vector3 thirdPersonOffset = new Vector3(0f, 2f, -6.5f);
    public float followSmoothness = 10f;
    public float thirdPersonLookHeight = 2.1f;

    [Header("Sensacao de velocidade")]
    public float sprintFovBoost = 10f;
    [Min(.01f)] public float fovSmoothTime = .22f;
    Camera viewCamera;
    SolPortableInputs movementInputs;
    SolPortableController movement;
    CharacterController body;
    SolPortableDodge dodge;
    float baseFov, fovVelocity;

    void Awake()
    {
        viewCamera=GetComponent<Camera>();
        if(viewCamera!=null)baseFov=viewCamera.fieldOfView;
    }
    void OnDisable()
    {
        // The cinematic takes ownership of the same camera when this component is disabled.
        if(viewCamera!=null)viewCamera.fieldOfView=baseFov;
        fovVelocity=0;
    }
    void UpdateSprintFov()
    {
        if(viewCamera==null||Time.deltaTime<=0)return;
        bool sprinting=movementInputs!=null&&movementInputs.sprint&&movementInputs.move.sqrMagnitude>.01f&&
            movement!=null&&movement.enabled&&body!=null&&
            new Vector2(body.velocity.x,body.velocity.z).magnitude>movement.MoveSpeed+.5f;
        sprinting|=dodge!=null&&dodge.IsDodging&&dodge.IsSprintDash;
        float desired=baseFov+(sprinting?Mathf.Max(0,sprintFovBoost):0);
        viewCamera.fieldOfView=Mathf.SmoothDamp(viewCamera.fieldOfView,Mathf.Clamp(desired,15,100),ref fovVelocity,Mathf.Max(.01f,fovSmoothTime));
    }

    [Header("Zoom da paisagem")]
    public float minZoomDistance = 6f;
    public float maxZoomDistance = 100f;
    public float zoomSensitivity = 0.18f;

    [Header("Primeira pessoa")]
    public Vector3 firstPersonOffset = new Vector3(0f, 1.6f, 0.15f);
    public bool rotateTargetInFirstPerson = true;
    public bool hideBodyInFirstPerson = true;

    [Header("Rotação com o mouse")]
    public float mouseSensitivity = 0.12f;
    [Tooltip("Inclinacao adicional do olhar; negativo olha para cima.")]
    public float verticalLookOffset = -4f;
    public float minPitch = -60f;
    public float maxPitch = 75f;

    [Tooltip("Limites usados na terceira pessoa")]
    public float thirdPersonMinPitch = -20f;
    public float thirdPersonMaxPitch = 60f;

    bool wasReadingLook, skipNextLook=true;
    void OnEnable(){skipNextLook=true;wasReadingLook=false;}
    void OnApplicationFocus(bool focused){skipNextLook=true;wasReadingLook=false;}

    private float yaw;
    private float pitch = 3f;

    private Renderer[] targetRenderers;
    private Transform lastTarget;
    private bool[] bodyOriginalVisibility;

    void LateUpdate()
    {
        if (!target || Time.timeScale <= 0f || !Application.isFocused)
        {
            wasReadingLook = false;
            return;
        }

        CacheRenderersIfNeeded();
        // Gameplay owns look input. Menus and the puzzle explicitly release it.
        bool readLook = !movementInputs || movementInputs.cursorInputForLook;
        if (readLook && movementInputs && movementInputs.cursorLocked &&
            movement && movement.isActiveAndEnabled && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        bool consumeLook=readLook&&wasReadingLook&&!skipNextLook;
        if(readLook)skipNextLook=false;
        wasReadingLook=readLook;
        if(consumeLook)HandleToggleInput();
        if (consumeLook && currentMode == CameraMode.ThirdPerson && Mouse.current != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f && thirdPersonOffset.sqrMagnitude > 0.01f)
            {
                float distance = Mathf.Clamp(thirdPersonOffset.magnitude - scroll * zoomSensitivity,
                    minZoomDistance, maxZoomDistance);
                thirdPersonOffset = thirdPersonOffset.normalized * distance;
            }
        }
        CacheRenderersIfNeeded();

        Vector2 mouseDelta = consumeLook && Mouse.current != null
            ? Mouse.current.delta.ReadValue()
            : Vector2.zero;

        // Mouse delta already represents movement this frame; do not scale it by frame time.
        // Same degrees per mouse unit as SimpleFollowCamera in Terra and Venus.
        float sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("Menu.LookSensitivity", 1f), .1f, 1f);
        float degrees = gameObject.scene.name == "FaseMarte" ? 50f / 60f : mouseSensitivity;
        yaw += mouseDelta.x * degrees * sensitivity;
        pitch -= mouseDelta.y * degrees * sensitivity;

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
        UpdateSprintFov();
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

    void UpdateThirdPerson()
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);

        Vector3 desiredPosition =
            target.position + rotation * thirdPersonOffset;

        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            1f - Mathf.Exp(-followSmoothness * Time.deltaTime));

        transform.LookAt(target.position + Vector3.up * thirdPersonLookHeight);
        transform.rotation *= Quaternion.Euler(verticalLookOffset, 0f, 0f);
    }

    void UpdateFirstPerson()
    {
        if (rotateTargetInFirstPerson)
        {
            target.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        Vector3 worldOffset =
            target.right * firstPersonOffset.x +
            target.up * firstPersonOffset.y +
            target.forward * firstPersonOffset.z;

        transform.position = target.position + worldOffset;
        transform.rotation = Quaternion.Euler(pitch + verticalLookOffset, yaw, 0f);
    }

    void CacheRenderersIfNeeded()
    {
        if (target == lastTarget)
            return;

        SetBodyVisible(true);
        lastTarget = target;
        movementInputs=target.GetComponent<SolPortableInputs>();
        movement=target.GetComponent<SolPortableController>();
        body=target.GetComponent<CharacterController>();
        dodge=target.GetComponent<SolPortableDodge>();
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
