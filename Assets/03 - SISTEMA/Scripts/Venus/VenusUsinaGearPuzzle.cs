using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public sealed class VenusUsinaGearPuzzle : MonoBehaviour
{
    private const float SpinUpDuration = 2.4f;
    private const float PressureLow = 74f;
    private const float PressureHigh = 92f;
    [Min(5f)] public float timeLimit = 45f;
    public ParticleSystem[] gearSmoke;
    public ParticleSystem failureBurst;
    public Renderer[] wornGears;
    public Material repairedGearMaterial;
    public float SecondsLeft { get; private set; }
    public bool Failed { get; private set; }
    float pressureHold;
    private const float FlashDuration = 2.05f;
    bool clockStarted;
    float briefingOpened, previousTimeScale;
    CursorLockMode previousCursorLock;
    bool previousCursorVisible;
    AudioSource alarm;
    static GUIStyle briefBodyStyle, briefTitleStyle;
    static GUISkin briefSkin;
    AudioClip alarmClip;
    public static bool BriefingActive { get; private set; }
    public bool AwaitingBriefing => !clockStarted && !Solved;
    AudioClip explosionSound;

    public Transform spareGear, socket, handleA, handleB, startLever;
    public GameObject installedGear;
    public Transform[] wheels;
    public Renderer[] indicators;
    public Light[] workLights;
    public Transform[] turbineRotors;
    public TMPro.TMP_Text machineStatus;

    [Header("Estação de refrigeração")]
    public Transform coolingValve, pressureNeedle;
    public Renderer coolingIndicator, starterIndicator;
    public TMPro.TMP_Text pressureReadout;
    public ParticleSystem reliefSteam;

    public bool HasSpare { get; private set; }
    public bool Installed { get; private set; }
    public bool Solved { get; private set; }
    public bool Starting { get; private set; }
    public float Pressure { get; private set; } = 24f;
    public int[] Steps { get; private set; } = new[] { 5, 1, 6 };
    public bool CoolingReady { get; private set; }
    public bool Aligned => Installed && Steps[0] == 0 && Steps[1] == 0 && Steps[2] == 0;

    public string Objective
    {
        get
        {
            if (Solved) return "Usina religada. Retorne pela porta de entrada.";
            if (Failed) return "Falha crítica. Reiniciando a Usina…";
            if (Starting) return "O gerador está ganhando rotação.";
            if (!CoolingReady) return "Bombeie com E até manter o ponteiro na faixa verde.";
            if (!Aligned) return "Alinhe as três marcas amarelas com as referências no topo.";
            return "Pressão e engrenagens prontas. Acione a alavanca de partida.";
        }
    }

    private enum Station { None, Cooling, HandleA, HandleB, Starter }

    private StarterAssets.ThirdPersonController player;
    private float nextLookup, nextAction, noticeUntil;
    private string notice = "";
    private MaterialPropertyBlock block;
    private Quaternion[] rest;
    private Quaternion leverRest, valveRest, needleRest, handleARest, handleBRest;
    private float startAnimation;
    private int turnsA, turnsB;
    private AudioSource source;
    private AudioClip click;

    private void Start()
    {
        block = new MaterialPropertyBlock();
        rest = new Quaternion[wheels.Length];
        for (int i = 0; i < wheels.Length; i++)
            rest[i] = wheels[i].localRotation;
        Installed = true;
        CoolingReady = !coolingValve;
        SecondsLeft = timeLimit;
        if (spareGear) spareGear.gameObject.SetActive(false);
        if (installedGear) installedGear.SetActive(true);
        if (startLever) leverRest = startLever.localRotation;
        if (coolingValve) valveRest = coolingValve.localRotation;
        if (pressureNeedle) needleRest = pressureNeedle.localRotation;
        if (handleA) handleARest = handleA.localRotation;
        if (handleB) handleBRest = handleB.localRotation;

        source = gameObject.AddComponent<AudioSource>();
        GamePreferences.RouteEffects(source);
        source.spatialBlend = .7f;
        source.volume = .22f;
        source.minDistance = 2;
        source.maxDistance = 15;
        const int rate = 22050;
        var data = new float[2205];
        var random = new System.Random(57);
        for (int i = 0; i < data.Length; i++)
        {
            float time = i / (float)rate;
            data[i] = ((float)random.NextDouble() * 2f - 1f) * Mathf.Exp(-time * 70f) * .35f +
                Mathf.Sin(time * 530f) * Mathf.Exp(-time * 45f) * .18f;
        }
        click = AudioClip.Create("Clique mecânico", data.Length, 1, rate, false);
        click.SetData(data, 0);
        if(VenusPuzzleProgress19.IsComplete(VenusPuzzle19.Usina)){clockStarted=true;ApplyRepairedState();}
        Refresh();
    }

    private void FindPlayer()
    {
        if (player || Time.unscaledTime < nextLookup) return;
        nextLookup = Time.unscaledTime + .3f;
        player = FindAnyObjectByType<StarterAssets.ThirdPersonController>();
    }

    private bool Near(Transform target)
    {
        FindPlayer();
        if (!clockStarted || !player || !player.enabled || !target || Time.timeScale <= 0f) return false;
        Vector3 delta = player.transform.position - target.position;
        return new Vector2(delta.x, delta.z).sqrMagnitude < 2.65f * 2.65f && Mathf.Abs(delta.y) < 3.5f;
    }

    private void Notice(string text)
    {
        notice = text;
        noticeUntil = Time.unscaledTime + 2.7f;
    }

    private void Click(float pitch = 1f)
    {
        if (!source || !click) return;
        source.pitch = pitch;
        source.PlayOneShot(click);
    }

    // Kept for the editor scripts that exercised the old collection sequence.
    public bool TryPickup() => false;
    public bool TryInstall() => false;

    public bool AdjustCooling(int direction)
    {
        if (direction <= 0 || Starting || Solved || Failed || CoolingReady || !Near(coolingValve) ||
            Time.unscaledTime < nextAction) return false;

        Pressure = Mathf.Min(100f, Pressure + 9.5f);
        nextAction = Time.unscaledTime + .085f;
        Click(.76f + .006f * Pressure);
        if (Pressure > PressureHigh)
        {
            Pressure = 67f;
            pressureHold = 0f;
            Notice("Pressão excessiva. Espere um pouco entre os toques.");
        }
        Refresh();
        return true;
    }

    public bool RotateHandle(int handle, int direction)
    {
        if (Starting || Solved || Failed || !Installed || handle < 0 || handle > 1 ||
            !Near(handle == 0 ? handleA : handleB) || Time.unscaledTime < nextAction) return false;
        if (!CoolingReady)
        {
            Notice("Estabilize a pressão antes de movimentar as engrenagens.");
            return false;
        }

        int turn = direction < 0 ? -1 : 1;
        int step = turn * (handle == 1 ? 2 : 1);
        Steps[handle] = (Steps[handle] + step + 12) % 12;
        Steps[handle + 1] = (Steps[handle + 1] - step + 12) % 12;
        if (handle == 0) turnsA += turn;
        else turnsB += turn;
        nextAction = Time.unscaledTime + .23f;
        Click();
        Refresh();
        if (Aligned) Notice("As três marcas estão alinhadas. Acione a partida.");
        return true;
    }

    public bool TryStart()
    {
        if (Starting || Solved || Failed || !Near(startLever)) return false;
        if (!Installed || !CoolingReady || !Aligned)
        {
            Notice(!Installed ? "Falta uma engrenagem no mecanismo." :
                !CoolingReady ? "A pressão precisa estar na faixa verde." : "Alinhe as três marcas no topo.");
            return false;
        }

        Starting = true;
        startAnimation = 0f;
        Click(.65f);
        Refresh();
        return true;
    }

    private void FinishStartup()
    {
        Starting = false;
        ApplyRepairedState();
        VenusPuzzleProgress19.Complete(VenusPuzzle19.Usina);
        if (alarm) alarm.Stop();
        Notice("Energia restaurada. A Usina está funcionando.");
        Click(1.25f);
        Refresh();
    }

    private void ApplyRepairedState()
    {
        Solved = true;
        if (gearSmoke != null)
            foreach (var smoke in gearSmoke)
                if (smoke) smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (wornGears != null && repairedGearMaterial)
            foreach (var gear in wornGears)
                if (gear) gear.sharedMaterial = repairedGearMaterial;
        CoolingReady = true;
        Pressure = 83f;
        startAnimation = SpinUpDuration;
    }

    private void Lamp(Renderer indicator, Color color, float emission)
    {
        if (!indicator) return;
        indicator.GetPropertyBlock(block);
        block.SetColor("_BaseColor", color);
        block.SetColor("_EmissionColor", color * emission);
        indicator.SetPropertyBlock(block);
    }

    private void Refresh()
    {
        Color green = new Color(.17f, .62f, .32f);
        Color amber = new Color(.78f, .46f, .10f);
        Color dark = new Color(.21f, .09f, .035f);
        for (int i = 0; i < indicators.Length; i++)
        {
            bool ready = Installed && Steps[i] == 0;
            Lamp(indicators[i], Solved ? green : ready ? amber : dark, ready || Solved ? 1.4f : .12f);
        }

        Lamp(coolingIndicator, CoolingReady ? green : amber, Installed ? 1.25f : .24f);
        bool readyToStart = Aligned && CoolingReady;
        Lamp(starterIndicator, Solved ? green : readyToStart ? amber : dark, readyToStart ? 1.5f : .22f);

        if (machineStatus)
            machineStatus.text = Solved ? "SISTEMA ONLINE" : Starting ? "SUBINDO ROTAÇÃO" :
                !Installed ? "ENGRENAGEM AUSENTE" : !CoolingReady ? "REGULAR PRESSÃO" :
                Aligned ? "PARTIDA LIBERADA" : "ALINHAR MARCAS";
        if (pressureReadout)
        {
            pressureReadout.text = !Installed ? "AGUARDANDO ENGRENAGEM" : CoolingReady ? "PRESSÃO ESTÁVEL" :
                Pressure >= PressureLow ? "MANTENHA NA FAIXA VERDE" : "BOMBEIE · E";
            pressureReadout.color = CoolingReady ? green : amber;
        }

        if (reliefSteam)
        {
            var emission = reliefSteam.emission;
            emission.rateOverTime = Solved ? 0f : Mathf.Lerp(2f, 11f, Pressure / 100f);
        }
    }

    private Station NearestStation()
    {
        Station result = Station.None;
        float best = float.PositiveInfinity;
        void Consider(Station station, Transform target)
        {
            if (!Near(target)) return;
            float distance = (player.transform.position - target.position).sqrMagnitude;
            if (distance >= best) return;
            best = distance;
            result = station;
        }

        Consider(Station.Starter, startLever);
        Consider(Station.Cooling, coolingValve);
        Consider(Station.HandleA, handleA);
        Consider(Station.HandleB, handleB);
        return result;
    }

    private void Update()
    {
        if (Failed) return;
        if (BriefingActive)
        {
            var keys = Keyboard.current;
            var gamepad = Gamepad.current;
            if (keys != null && keys.enterKey.wasPressedThisFrame || gamepad != null && gamepad.buttonSouth.wasPressedThisFrame)
                ConfirmBriefing();
            return;
        }
        if (Time.timeScale <= 0f) { if (alarm && alarm.isPlaying) alarm.Pause(); return; }
        FindPlayer();
        if (AwaitingBriefing && player && player.enabled && Time.timeSinceLevelLoad > .35f)
        {
            OpenBriefing();
            return;
        }
        if (alarm && !alarm.isPlaying && !Solved) alarm.UnPause();
        if (clockStarted && !Solved)
        {
            SecondsLeft = Mathf.Max(0, SecondsLeft - Time.deltaTime);
            if (SecondsLeft <= 0) { StartCoroutine(ExplodeAndRestart()); return; }
        }
        if (!CoolingReady && coolingValve && clockStarted)
        {
            Pressure = Mathf.MoveTowards(Pressure, 0f, 17f * Time.deltaTime);
            if (Pressure >= PressureLow && Pressure <= PressureHigh)
                pressureHold += Time.deltaTime;
            else
                pressureHold = Mathf.MoveTowards(pressureHold, 0, Time.deltaTime * (Pressure >= 69f ? 1.5f : 5f));
            if (pressureHold >= 2.0f)
            {
                CoolingReady = true;
                Pressure = 83f;
                Notice("Pressão estabilizada. Ajuste as manivelas A e B.");
                Click(1.1f);
                Refresh();
            }
        }
        Animate();
        if (Starting || Solved) return;

        var keyboard = Keyboard.current;
        var pad = Gamepad.current;
        bool forward = keyboard != null && keyboard.eKey.wasPressedThisFrame || pad != null && pad.buttonWest.wasPressedThisFrame;
        bool reverse = keyboard != null && keyboard.rKey.wasPressedThisFrame || pad != null && pad.buttonNorth.wasPressedThisFrame;
        if (!forward && !reverse) return;

        int turn = reverse ? -1 : 1;
        switch (NearestStation())
        {
            case Station.Cooling: if (forward) AdjustCooling(1); break;
            case Station.HandleA: RotateHandle(0, turn); break;
            case Station.HandleB: RotateHandle(1, turn); break;
            case Station.Starter: if (forward) TryStart(); break;
        }
    }

    private void Animate()
    {
        float dt = Time.deltaTime;
        if (Starting)
        {
            startAnimation += dt;
            if (startAnimation >= SpinUpDuration) FinishStartup();
        }
        float ramp = Solved ? 1f : Mathf.SmoothStep(0f, 1f, startAnimation / SpinUpDuration);
        for (int i = 0; i < wheels.Length; i++)
        {
            if (!wheels[i]) continue;
            if (Starting || Solved)
                wheels[i].Rotate(Vector3.forward, (i % 2 == 0 ? 1 : -1) * 52f * ramp * dt, Space.Self);
            else
                Aim(wheels[i], rest[i], Steps[i] * 30f, dt);
        }

        if (Starting || Solved)
        {
            if (startLever)
                startLever.localRotation = Quaternion.Slerp(leverRest, leverRest * Quaternion.Euler(-48f, 0f, 0f),
                    Mathf.SmoothStep(0f, 1f, startAnimation / .55f));
            if (turbineRotors != null)
                foreach (var rotor in turbineRotors)
                    if (rotor) rotor.Rotate(Vector3.forward, 90f * ramp * dt, Space.Self);
        }
        float pulse = AlarmPulse();
        for (int i = 0; i < workLights.Length; i++)
        {
            var lamp = workLights[i];
            if (!lamp) continue;
            lamp.color = Color.Lerp(new Color(1f, .53f, .22f), new Color(1f, .25f, .085f), Solved ? 0f : pulse * .38f);
            lamp.intensity = Solved ? 1.35f : Mathf.Lerp(1.25f, SecondsLeft <= 12f ? 2.05f : 1.75f, pulse);
        }

        Aim(handleA, handleARest, turnsA * 30f, dt);
        Aim(handleB, handleBRest, turnsB * 30f, dt);
        Aim(coolingValve, valveRest, (Pressure - 100f) * 1.6f, dt);
        Aim(pressureNeedle, needleRest, (83f - Pressure) * 1.3f, dt);
    }

    private static void Aim(Transform part, Quaternion origin, float angle, float deltaTime)
    {
        if (part)
            part.localRotation = Quaternion.Slerp(part.localRotation, origin * Quaternion.Euler(0f, 0f, angle), deltaTime * 11f);
    }

    private float AlarmPulse()
    {
        float phase = Mathf.Repeat(timeLimit - SecondsLeft, 1.2f);
        return Mathf.SmoothStep(0, 1, Mathf.Clamp01(phase / .15f)) *
            (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((phase - .32f) / .33f)));
    }

    private void DrawCameraAlarm()
    {
        float pulse = AlarmPulse();
        if (pulse <= .001f) return;
        var originalColor = GUI.color;
        GUI.color = new Color(1f, .025f, .025f, pulse * (SecondsLeft <= 12f ? .29f : .22f));
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = originalColor;
    }

    private void OnGUI()
    {
        if (BriefingActive) { DrawBriefing(); return; }
        if (AwaitingBriefing) return;
        if (Time.timeScale <= 0f) return;
        if (clockStarted && !Solved && !Failed && Event.current.type == EventType.Repaint) DrawCameraAlarm();
        string prompt = Starting ? "Aguarde a partida do gerador" : Solved ? "" : NearestStation() switch
        {
            Station.Cooling => CoolingReady ? "Pressão estabilizada" : "Toque [E] repetidamente · mantenha 74–92% por 2 s",
            Station.HandleA or Station.HandleB => "[E] Girar  ·  [R] Girar ao contrário",
            Station.Starter => "[E] Acionar partida",
            _ => ""
        };
        var style = new GUIStyle(GUI.skin.box)
        {
            font = GameTypography.Body,
            fontSize = Mathf.Clamp(Screen.height / 45, 14, 22),
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        if (Failed) return;

        float width = Mathf.Min(540, Screen.width - 20);
        if (!Solved)
        {
            int seconds = Mathf.CeilToInt(SecondsLeft);
            Color previous = GUI.color;
            if (seconds <= 20) GUI.color = new Color(1f,.38f,.27f);
            GUI.Box(new Rect((Screen.width-228)/2,18,228,44), $"COLAPSO EM {seconds/60:00}:{seconds%60:00}", style);
            GUI.color = previous;
        }
        if (!CoolingReady && Near(coolingValve))
        {
            var meter = new Rect((Screen.width-width)/2, Screen.height-137, width, 28);
            GUI.Box(meter, "", style);
            Color previous = GUI.color;
            GUI.color = new Color(.18f,.55f,.25f);
            GUI.DrawTexture(new Rect(meter.x + meter.width*.74f,meter.y+5,meter.width*.18f,18),Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(meter.x + (meter.width-4)*Pressure/100f,meter.y+2,4,24),Texture2D.whiteTexture);
            GUI.color = previous;
        }
        if (prompt.Length > 0) GUI.Box(new Rect((Screen.width - width) / 2, Screen.height - 102, width, 48), prompt, style);
        if (Time.unscaledTime < noticeUntil) GUI.Box(new Rect((Screen.width - width) / 2, Screen.height - 194, width, 52), notice, style);
    }

    private IEnumerator ExplodeAndRestart()
    {
        Failed = true;
        if (alarm) alarm.Stop();
        if (player)
        {
            var dodge = player.GetComponent<Terra2Dodge>();
            if (dodge) dodge.enabled = false;
            player.ResetInteractionLocomotion();
            player.enabled = false;
        }
        foreach (var door in FindObjectsByType<VenusStructureDoor>())
            if (door.gameObject.scene == gameObject.scene) door.enabled = false;
        if (failureBurst)
        {
            failureBurst.Emit(48);
            if (gearSmoke != null)
                foreach (var vent in gearSmoke)
                    if (vent)
                        failureBurst.Emit(new ParticleSystem.EmitParams { position = vent.transform.position }, 12);
        }
        foreach (var lamp in workLights)
            if (lamp) { lamp.color = new Color(1f,.21f,.06f); lamp.intensity = 5f; }
        if (PlayerStatusHUD.Instance) PlayerStatusHUD.Instance.TakeDamage(PlayerStatusHUD.Instance.MaxHealth);
        var flash = CreateFlash();
        explosionSound = BuildFlashAudio();
        source.spatialBlend = 0f;
        source.Stop();
        source.volume = .58f;
        source.pitch = 1f;
        source.PlayOneShot(explosionSound);

        float startedAt = Time.unscaledTime;
        while (Time.unscaledTime - startedAt < FlashDuration)
        {
            float recovery = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.72f, FlashDuration, Time.unscaledTime - startedAt));
            flash.color = new Color(1f, 1f, 1f, 1f - .27f * recovery);
            yield return null;
        }
        Destroy(flash.canvas.gameObject);
        VenusDeathScreen.Respawn(player, null, "Colapso da usina");

    }

    private Image CreateFlash()
    {
        var overlay = new GameObject("Clarão do colapso", typeof(RectTransform), typeof(Canvas));
        overlay.transform.SetParent(transform, false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;
        var white = new GameObject("Tela branca", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        white.transform.SetParent(overlay.transform, false);
        white.rectTransform.anchorMin = Vector2.zero;
        white.rectTransform.anchorMax = Vector2.one;
        white.rectTransform.offsetMin = white.rectTransform.offsetMax = Vector2.zero;
        white.color = Color.white;
        white.raycastTarget = false;
        return white;
    }

    private static AudioClip BuildFlashAudio()
    {
        const int rate = 44100;
        var samples = new float[Mathf.CeilToInt(FlashDuration * rate)];
        var random = new System.Random(64);
        float filtered = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)rate;
            float noise = (float)random.NextDouble() * 2f - 1f;
            filtered += (noise - filtered) * .045f;
            float impact = (Mathf.Sin(t * 365f) * .65f + filtered * .55f) * Mathf.Exp(-t * 11f);
            float transient = noise * .36f * Mathf.Exp(-t * 87f);
            float ringTime = Mathf.Max(0, t - .035f);
            float phase = 2 * Mathf.PI * (2060f * ringTime - 11f * ringTime * ringTime);
            float ringEnvelope = Mathf.Clamp01(ringTime * 38f) * Mathf.Exp(-ringTime * 1.55f);
            float ringing = (Mathf.Sin(phase) * .17f + Mathf.Sin(phase * 1.093f) * .043f) * ringEnvelope;
            float ending = Mathf.Clamp01((FlashDuration - t) * 8f);
            samples[i] = Mathf.Clamp((impact + transient) * Mathf.Clamp01(t * 870f) + ringing, -.92f, .92f) * ending;
        }
        var clip = AudioClip.Create("Impacto abafado e zumbido do colapso", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OpenBriefing()
    {
        previousTimeScale = Time.timeScale;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        briefingOpened = Time.unscaledTime;
        BriefingActive = true;
        player.ResetInteractionLocomotion();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0;
    }

    public bool ConfirmBriefing()
    {
        if (!BriefingActive || Time.unscaledTime - briefingOpened < .65f) return false;
        RestoreBriefing();
        player.ResetInteractionLocomotion();
        clockStarted = true;
        StartAlarm();
        return true;
    }

    private void RestoreBriefing()
    {
        if (!BriefingActive) return;
        BriefingActive = false;
        Time.timeScale = previousTimeScale;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }

    private void StartAlarm()
    {
        var emitter = new GameObject("Alarme de sabotagem");
        emitter.transform.SetParent(transform, false);
        alarm = emitter.AddComponent<AudioSource>();
        GamePreferences.RouteEffects(alarm);
        alarm.playOnAwake = false;
        alarm.loop = true;
        alarm.volume = .34f;
        const int rate = 22050;
        const float cycle = 1.2f;
        var samples = new float[Mathf.RoundToInt(rate * cycle)];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)rate;
            float envelope = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .085f)) *
                (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - .34f) / .29f)));
            float phase = 2f * Mathf.PI * (106f * t - 14f * t * t);
            float motor = Mathf.Sin(phase) * .60f + Mathf.Sin(phase * 2f) * .26f +
                Mathf.Sin(phase * 3f) * .11f + Mathf.Sin(phase * 4f) * .045f;
            samples[i] = envelope * (motor * .86f + .10f * Mathf.Sin(phase * .5f));
        }
        alarmClip = AudioClip.Create("Alarme industrial grave da Usina", samples.Length, 1, rate, false);
        alarmClip.SetData(samples, 0);
        alarm.clip = alarmClip;
        alarm.Play();
    }

    private static GUIStyle BriefText(int size, Color color, bool title = false)
    {
        if (briefSkin != GUI.skin || briefBodyStyle == null || briefTitleStyle == null)
        {
            briefSkin = GUI.skin;
            briefBodyStyle = new GUIStyle(GUI.skin.label) { font = GameTypography.Subtitle, wordWrap = true, padding = new RectOffset(0, 0, 0, 0) };
            briefTitleStyle = new GUIStyle(GUI.skin.label) { font = GameTypography.Title, wordWrap = true, padding = new RectOffset(0, 0, 0, 0) };
        }
        var style = title ? briefTitleStyle : briefBodyStyle;
        style.fontSize = size;
        style.normal.textColor = color;
        return style;
    }

    private static void Paint(Rect rect, Color tint)
    {
        GUI.color = tint;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private void DrawBriefing()
    {
        var matrix = GUI.matrix;
        var color = GUI.color;
        var enabled = GUI.enabled;
        int depth = GUI.depth;
        GUI.depth = -1000;
        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)*.5f,(Screen.height-720*scale)*.5f,0),
            Quaternion.identity,new Vector3(scale,scale,1));
        var copper = new Color(1f,.56f,.29f);
        Paint(new Rect(-Screen.width/scale,-Screen.height/scale,Screen.width/scale*3,Screen.height/scale*3),new Color(.039f,.027f,.029f,.97f));
        GUI.Label(new Rect(58,54,1164,26),"USINA DE VÊNUS  /  PROTOCOLO DE EMERGÊNCIA",BriefText(17,copper));
        GUI.Label(new Rect(58,91,1164,75),"EVITE O COLAPSO",BriefText(53,Color.white,true));
        GUI.Label(new Rect(58,178,1164,42),$"Você terá {timeLimit:0} segundos. O relógio começa ao confirmar.",BriefText(24,Color.white));
        BriefCard(58,"01  /  PRESSÃO","E","Vá ao painel à direita. Toque E repetidamente e mantenha o ponteiro na faixa verde por dois segundos. Segurar E não bombeia.",copper);
        BriefCard(451,"02  /  SINCRONISMO","A  ·  B","Use as manivelas A e B para alinhar as três marcas amarelas no topo. E gira, R volta.",copper);
        BriefCard(844,"03  /  PARTIDA","E","Acione a alavanca de partida. A Usina precisa voltar a funcionar antes de o relógio zerar.",copper);
        GUI.Label(new Rect(58,632,720,35),"Se o tempo acabar, a Usina explode e a tentativa recomeça.",BriefText(17,new Color(.88f,.78f,.72f)));
        GUI.enabled = enabled && Time.unscaledTime - briefingOpened >= .65f;
        if (GUI.Button(new Rect(882,606,340,61),"COMEÇAR  ·  ENTER",GameTypography.ButtonStyle)) ConfirmBriefing();
        GUI.enabled=enabled;GUI.depth=depth;GUI.color=color;GUI.matrix=matrix;
    }

    private static void BriefCard(float x, string heading, string key, string copy, Color copper)
    {
        Paint(new Rect(x,248,378,316),new Color(.113f,.073f,.067f));
        Paint(new Rect(x,248,378,4),copper);
        GUI.Label(new Rect(x+22,270,334,35),heading,BriefText(19,copper));
        GUI.Label(new Rect(x+22,324,334,67),key,BriefText(42,Color.white));
        GUI.Label(new Rect(x+22,402,334,145),copy,BriefText(22,new Color(.92f,.85f,.82f)));
    }

    private void OnDisable() => RestoreBriefing();

    private void OnDestroy()
    {
        if (click) Destroy(click);
        if (explosionSound) Destroy(explosionSound);
        if (alarmClip) Destroy(alarmClip);
    }
}







