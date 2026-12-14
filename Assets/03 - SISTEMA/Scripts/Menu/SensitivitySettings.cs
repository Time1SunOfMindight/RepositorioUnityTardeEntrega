using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Shared by the main menu and the settings panel opened during gameplay.
public sealed class SensitivitySettings : MonoBehaviour
{
    Slider slider;
    Text label;
    GamePreferences preferences;
    public static void Install(GameObject panel)
    {
        if (panel == null || panel.GetComponent<SensitivitySettings>() != null) return;
        panel.AddComponent<SensitivitySettings>().Build();
    }
    void Build()
    {
        var template = GetComponentsInChildren<Slider>(true).FirstOrDefault(s => s.name == "Volume");
        if (template == null) return;
        // The settings preview opens on demand.
        foreach (var image in GetComponentsInChildren<Image>(true))
            if (image.name == "Prévia de brilho") image.gameObject.SetActive(false);
        label = SettingsGoldStyle.CreateText(transform, "Valor sensibilidade");
        label.alignment = TextAnchor.MiddleLeft;
        label.fontSize = 20;
        label.rectTransform.anchoredPosition = new Vector2(0, -329);
        label.rectTransform.sizeDelta = new Vector2(850, 36);
        slider = Instantiate(template, transform);
        slider.name = "Sensibilidade da câmera";
        slider.onValueChanged = new Slider.SliderEvent();
        slider.minValue = .1f; slider.maxValue = 1f; slider.wholeNumbers = false;
        var rect = (RectTransform)slider.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(0, -360);
        rect.sizeDelta = new Vector2(850, 34);
        slider.onValueChanged.AddListener(v => { if (GamePreferences.Instance != null) GamePreferences.Instance.SetLookSensitivity(v); });
        WhiteStarSliderHandle.Apply(slider);
        Listen(); Sync();
    }
    void Listen()
    {
        if (!isActiveAndEnabled || preferences != null) return;
        preferences = GamePreferences.Instance;
        if (preferences != null) preferences.Changed += Sync;
    }
    void OnEnable() { Listen(); Sync(); }
    void OnDisable() { if (preferences != null) preferences.Changed -= Sync; preferences = null; }
    void Sync()
    {
        var p = GamePreferences.Instance;
        if (slider == null || p == null) return;
        slider.SetValueWithoutNotify(p.LookSensitivity);
        label.text = "Sensibilidade da câmera  " + Mathf.RoundToInt(p.LookSensitivity * 100) + "%";
    }
}