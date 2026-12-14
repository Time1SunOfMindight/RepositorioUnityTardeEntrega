using UnityEngine;
using UnityEngine.InputSystem;

public class SolPortableCamera : MonoBehaviour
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

    private float yaw;
    private float pitch = 15f;

    private Renderer[] targetRenderers;
    private Transform lastTarget;
    private bool[] bodyOriginalVisibility;

    void LateUpdate()
    {
        if (target == null)
            return;

        HandleToggleInput();
        CacheRenderersIfNeeded();

        Vector2 mouseDelta = Mouse.current != null
            ? Mouse.current.delta.ReadValue()
            : Vector2.zero;

        // Read the saved setting each frame so changes in the pause menu apply immediately.
        float sensitivity = 1f;
        yaw += mouseDelta.x * mouseSensitivity * sensitivity * Time.deltaTime;
        pitch -= mouseDelta.y * mouseSensitivity * sensitivity * Time.deltaTime;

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

    void UpdateThirdPerson()
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);

        Vector3 desiredPosition =
            target.position + rotation * thirdPersonOffset;

        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            followSmoothness * Time.deltaTime);

        transform.LookAt(target.position + Vector3.up * 1.5f);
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
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    void CacheRenderersIfNeeded()
    {
        if (target == lastTarget)
            return;

        SetBodyVisible(true);
        lastTarget = target;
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
