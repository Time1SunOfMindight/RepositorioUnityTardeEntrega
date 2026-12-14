using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class InGameSettingsPanel : MonoBehaviour
{
    Slider audio, effects, brightness, filter;
    Text audioValue, effectsValue, brightnessValue, filterValue, modeValue;
    Image preview;
    Button back, defaults;
    Button[] modes;
    bool bound;
    public void Bind(Action close)
    {
        var sliders=GetComponentsInChildren<Slider>(true);
        audio=sliders.First(s=>s.name=="Volume"); brightness=sliders.First(s=>s.name=="Brilho"); filter=sliders.First(s=>s.name=="Intensidade do filtro");
        var texts=GetComponentsInChildren<Text>(true);
        audioValue=texts.First(t=>t.name=="Valor áudio"); brightnessValue=texts.First(t=>t.name=="Valor brilho"); filterValue=texts.First(t=>t.name=="Valor filtro"); modeValue=texts.First(t=>t.name=="Modo atual");
        var buttons=GetComponentsInChildren<Button>(true);
        back=buttons.First(b=>b.name=="Voltar"); defaults=buttons.First(b=>b.name=="Restaurar padrão"); modes=GamePreferences.ModeNames.Select(n=>buttons.First(b=>b.name==n)).ToArray();
        preview=GetComponentsInChildren<Image>(true).First(i=>i.name=="Prévia de brilho");
        back.onClick.AddListener(()=>close()); defaults.onClick.AddListener(()=>{GamePreferences.Instance.RestoreDefaults(); Sync();});
        audio.onValueChanged.AddListener(v=>{GamePreferences.Instance.SetMusicVolume(v); Sync();});
        brightness.onValueChanged.AddListener(v=>{GamePreferences.Instance.SetBrightness(v); Sync();});
        filter.onValueChanged.AddListener(v=>{GamePreferences.Instance.SetFilterStrength(v); Sync();});
        for(int i=0;i<modes.Length;i++) { int mode=i; modes[i].onClick.AddListener(()=>{GamePreferences.Instance.SetColorMode(mode); Sync();}); }
        FontSizeSettings.Install(gameObject);
        (effects, effectsValue) = SettingsGoldStyle.Install(gameObject, preview);
        effects.onValueChanged.AddListener(v => { GamePreferences.Instance.SetEffectsVolume(v); Sync(); });
        bound=true; Sync();
    }
    public void FocusBack() { UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(back.gameObject); }
    void OnEnable() { if(bound) Sync(); }
    void Sync()
    {
        var p=GamePreferences.Instance; if(p==null) return;
        audio.SetValueWithoutNotify(p.MusicVolume); effects.SetValueWithoutNotify(p.EffectsVolume); brightness.SetValueWithoutNotify(p.Brightness); filter.SetValueWithoutNotify(p.FilterStrength); filter.interactable=p.ColorMode!=0;
        audioValue.text=Mathf.RoundToInt(p.MusicVolume*100)+"%"; effectsValue.text=Mathf.RoundToInt(p.EffectsVolume*100)+"%"; brightnessValue.text=Mathf.RoundToInt(p.Brightness*100)+"%"; filterValue.text=Mathf.RoundToInt(p.FilterStrength*100)+"%";
        modeValue.text="Selecionado: "+GamePreferences.ModeNames[p.ColorMode]+"\nSuas preferências são mantidas entre as cenas.";
        for (int i = 0; i < modes.Length; i++)
            SettingsGoldStyle.SetSelected(modes[i], i == p.ColorMode);
        preview.color=Color.Lerp(new Color(.13f,.21f,.29f),new Color(.53f,.73f,.76f),p.Brightness-.5f);
    }
}
