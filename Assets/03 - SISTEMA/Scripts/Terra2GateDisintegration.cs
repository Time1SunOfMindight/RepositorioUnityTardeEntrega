using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using StarterAssets;

public sealed class Terra2GateDisintegration : MonoBehaviour
{
    public bool IsOpening { get; private set; }
    public bool IsComplete { get; private set; }
    public float Progress { get; private set; }
    public static bool CinematicActive => activeShot != null;
    static Terra2GateDisintegration activeShot;

    Camera shotCamera;
    ThirdPersonController player;
    SimpleFollowCamera follow;
    Terra2CameraCollision collision;
    Vector3 cameraPosition, gatePosition;
    Transform[] movingParts; Vector3[] partPositions, partScales; float[] partHeights;
    Quaternion cameraRotation;
    bool moveEnabled, followEnabled, collisionEnabled;
    GameObject caption;

    public static Terra2GateDisintegration Open(GameObject gate)
    {
        if (!gate || !gate.activeInHierarchy) return null;
        var effect = gate.GetComponent<Terra2GateDisintegration>();
        if (!effect) effect = gate.AddComponent<Terra2GateDisintegration>();
        if (!effect.IsOpening && !effect.IsComplete) effect.StartCoroutine(effect.LowerGate());
        return effect;
    }

    IEnumerator LowerGate()
    {
        IsOpening = true;
        gatePosition = transform.position;
        var renderers = GetComponentsInChildren<Renderer>();
        var bounds = new Bounds(gatePosition, Vector3.one);
        if (renderers.Length > 0)
        {
            bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        }

        player = FindAnyObjectByType<ThirdPersonController>();
        var candidate = Camera.main;
        Vector3 approach = player ? bounds.center - player.transform.position : transform.forward;
        approach.y = 0;
        if (approach.sqrMagnitude < .01f) approach = transform.forward;
        approach.Normalize();
        float width = Mathf.Clamp(Mathf.Max(bounds.size.x, bounds.size.z), 3, 18);
        float height = Mathf.Clamp(bounds.size.y, 2, 14);
        Vector3 side = Vector3.Cross(Vector3.up, approach);
        Vector3 center = bounds.center;
        Vector3 viewPosition = center - approach * (width * .95f + 4f) + side * (width * .22f) + Vector3.up * (height * .33f + 1f);
        Vector3 reveal = center + approach * (width * .75f + 4f) - Vector3.up * height * .24f;
        if (candidate && player && !CinematicActive)
        {
            shotCamera = candidate;
            activeShot = this;
            CaptureView();
        }

        movingParts = System.Array.ConvertAll(renderers, r => r.transform);
        partPositions = System.Array.ConvertAll(movingParts, t => t.position);
        partScales = System.Array.ConvertAll(movingParts, t => t.localScale);
        partHeights = System.Array.ConvertAll(renderers, r => r.bounds.size.y);
        const float duration = 3.4f;
        float elapsed = 0;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            if (shotCamera && elapsed > .85f && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                elapsed = duration;

            Progress = Mathf.InverseLerp(.55f, 2.15f, elapsed);
            float retract = Smooth(Progress);
            for(int i=0;i<movingParts.Length;i++) { movingParts[i].position=partPositions[i]+Vector3.up*(partHeights[i]*retract*.5f); movingParts[i].localScale=Vector3.Scale(partScales[i],new Vector3(1,Mathf.Max(.001f,1-retract),1)); }
            if (shotCamera)
            {
                Vector3 position = Vector3.Lerp(cameraPosition, viewPosition, Smooth(elapsed / .65f));
                Vector3 aim = Vector3.Lerp(center, reveal, Smooth((elapsed - 1.65f) / 1.05f));
                Quaternion rotation = Quaternion.LookRotation(aim - position);
                float blend = Smooth(elapsed / .65f);
                shotCamera.transform.SetPositionAndRotation(position, Quaternion.Slerp(cameraRotation, rotation, blend));
            }
            yield return null;
        }

        IsOpening = false;
        IsComplete = true;
        RestoreView();
        gameObject.SetActive(false);
    }

    void CaptureView()
    {
        cameraPosition = shotCamera.transform.position;
        cameraRotation = shotCamera.transform.rotation;
        follow = shotCamera.GetComponent<SimpleFollowCamera>();
        collision = shotCamera.GetComponent<Terra2CameraCollision>();
        moveEnabled = player.enabled;
        followEnabled = follow && follow.enabled;
        collisionEnabled = collision && collision.enabled;
        player.ResetInteractionLocomotion();
        player.enabled = false;
        if (follow) follow.enabled = false;
        if (collision) collision.enabled = false;

        caption = new GameObject("Passagem liberada", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = caption.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 325;
        var scaler = caption.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        var band = new GameObject("Faixa inferior", typeof(RectTransform), typeof(Image));
        band.transform.SetParent(caption.transform, false);
        var bandRect = (RectTransform)band.transform;
        bandRect.anchorMin = Vector2.zero;
        bandRect.anchorMax = Vector2.right;
        bandRect.pivot = new Vector2(.5f, 0);
        bandRect.sizeDelta = new Vector2(0, 90);
        band.GetComponent<Image>().color = new Color(0, 0, 0, .8f);
        var label = new GameObject("Legenda", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(band.transform, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        label.font = GameTypography.Subtitle;
        label.fontSize = 25;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.text = "PASSAGEM LIBERADA  ·  Siga pelo portão\nEspaço para pular a cena";
    }

    static float Smooth(float value) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(value));

    void RestoreView()
    {
        if (activeShot != this) return;
        activeShot = null;
        if (shotCamera) shotCamera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
        if (follow) follow.enabled = followEnabled;
        if (collision) collision.enabled = collisionEnabled;
        if (player) player.enabled = moveEnabled;
        if (caption) Destroy(caption);
    }

    void OnDisable()
    {
        if (IsOpening)
        {
            StopAllCoroutines();
            transform.position = gatePosition; if(movingParts!=null) for(int i=0;i<movingParts.Length;i++) if(movingParts[i]) { movingParts[i].position=partPositions[i];movingParts[i].localScale=partScales[i]; }
            IsOpening = false;
            Progress = 0;
        }
        RestoreView();
    }
}

