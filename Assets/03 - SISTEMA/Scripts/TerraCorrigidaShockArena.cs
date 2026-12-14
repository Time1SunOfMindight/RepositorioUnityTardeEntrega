using System.Collections;
using UnityEngine;
using StarterAssets;

public sealed class TerraCorrigidaShockArena : MonoBehaviour
{
    [SerializeField] TerraSimpleChemistryPuzzle chemistry;
    [SerializeField] float radius = 36f;
    const float WarningDuration = 2.6f;
    const float ShockDuration = 0.7f;
    static readonly Color Idle = new Color(.22f,.75f,.85f);
    static readonly Color Warning = new Color(1f,.72f,.18f);
    static readonly Color Shock = new Color(.68f,.94f,1f);
    readonly Transform[] sentinels = new Transform[3];
    readonly Vector3[] homes = new Vector3[3];
    readonly float[] defeatedAt = { -1, -1, -1 };
    readonly LineRenderer[] bolts = new LineRenderer[7];
    ThirdPersonController player;
    Material beamMaterial;
    GameObject golemPrefab;
    LineRenderer ring;
    Light flash;
    float dischargeAt = -1, shockUntil = -1, cooldownUntil, deathNoticeUntil;
    int defeated;
    bool respawning;
    readonly System.Collections.Generic.List<Renderer> puzzleDoors = new();
    readonly System.Collections.Generic.List<Bounds> weapons = new();
    bool doorOpened;
    GUIStyle notice;

    void Start()
    {
        player = FindAnyObjectByType<ThirdPersonController>();
        beamMaterial = MakeMaterial("Universal Render Pipeline/Unlit", Color.white);
        golemPrefab = Resources.Load<GameObject>("ModelosYann/Terra/Golem");
        if (!golemPrefab)
        {
            Debug.LogError("O modelo Golem da Terra não foi importado.", this);
            enabled = false;
            return;
        }
        ring = CreateLine("Limite da zona elétrica", 97, .66f);
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2 / (ring.positionCount - 1);
            ring.SetPosition(i, transform.position + new Vector3(Mathf.Cos(angle)*radius,.4f,Mathf.Sin(angle)*radius));
        }
        for (int i = 0; i < bolts.Length; i++)
        {
            bolts[i] = CreateLine("Raio " + i, 10, 1.05f);
            bolts[i].enabled = false;
        }
        var lightRoot = new GameObject("Luz da descarga");
        lightRoot.transform.SetParent(transform, false);
        lightRoot.transform.localPosition = Vector3.up * 4;
        flash = lightRoot.AddComponent<Light>();
        flash.range = radius * 2;
        flash.color = Shock;
        flash.intensity = 0;
        ConfigureWeaponColliders();
        for (int i = 0; i < sentinels.Length; i++) CreateSentinel(i);
    }

    void FindPuzzleDoor()
    {
        var bridgeGate = new Vector3(-405.90f, -26.73f, -233.06f);
        puzzleDoors.Clear();
        foreach (var surface in FindObjectsByType<Renderer>())
        {
            if (surface.gameObject.scene != gameObject.scene) continue;
            var bounds = surface.bounds;
            bool namedPanel = surface.name.Trim().Equals("porta", System.StringComparison.OrdinalIgnoreCase) ||
                surface.name == "polySurface1882";
            bool inDoorway = HorizontalDistance(bounds.center, bridgeGate) < 9f &&
                Mathf.Abs(bounds.center.y - bridgeGate.y) < 14f &&
                bounds.size.y >= 8f && bounds.size.y <= 36f &&
                Mathf.Max(bounds.size.x, bounds.size.z) < 30f;
            if (inDoorway || (namedPanel && (bounds.ClosestPoint(bridgeGate) - bridgeGate).sqrMagnitude < 625f))
                puzzleDoors.Add(surface);
        }
    }

    public void OpenPuzzleDoor()
    {
        if (doorOpened) return;
        doorOpened = true;
        var gate = GameObject.Find("Passagem 1 / puzzle");
        if (gate) gate.SetActive(false);

        FindPuzzleDoor();
        foreach (var panel in puzzleDoors)
        {
            if (!panel || !panel.gameObject.activeInHierarchy) continue;
            foreach (var collider in panel.GetComponentsInChildren<Collider>())
                collider.enabled = false;
            panel.enabled = false;
        }
        // The imported bridge has a separate collision mesh at the threshold.
        var threshold = new Vector3(-405.90f, -26.73f, -233.06f);
        foreach (var obstacle in Physics.OverlapBox(threshold, new Vector3(12, 12, 12), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
        {
            if (obstacle.gameObject.scene != gameObject.scene) continue;
            var bounds = obstacle.bounds;
            if (bounds.size.y < 10f || bounds.size.y > 60f ||
                Mathf.Max(bounds.size.x, bounds.size.z) > 45f ||
                HorizontalDistance(bounds.center, threshold) > 8f) continue;
            obstacle.enabled = false;
        }
        Physics.SyncTransforms();
    }

    void ConfigureWeaponColliders()
    {
        foreach (var filter in FindObjectsByType<MeshFilter>())
        {
            if (filter.gameObject.scene != gameObject.scene || !filter.sharedMesh) continue;
            if (filter.name != "polySurface1877" && filter.name != "polySurface1878" &&
                filter.name != "polySurface1879" && filter.name != "polySurface1880") continue;
            if (!filter.TryGetComponent<MeshRenderer>(out var renderer) ||
                HorizontalDistance(renderer.bounds.center, transform.position) > 90f) continue;
            var collider = filter.GetComponent<MeshCollider>();
            if (!collider) collider = filter.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = filter.sharedMesh;
            collider.enabled = true;
            weapons.Add(renderer.bounds);
        }
        Physics.SyncTransforms();
    }

    bool ClearOfWeapons(Vector3 position)
    {
        foreach (var weapon in weapons)
        {
            Vector3 flat = position;
            flat.y = weapon.center.y;
            if ((weapon.ClosestPoint(flat) - flat).sqrMagnitude < 7f * 7f) return false;
        }
        return true;
    }

    static Material MakeMaterial(string shaderName, Color color)
    {
        var shader = Shader.Find(shaderName);
        if (!shader) shader = Shader.Find("Sprites/Default");
        var material = new Material(shader);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        return material;
    }

    LineRenderer CreateLine(string title, int count, float width)
    {
        var go = new GameObject(title);
        go.transform.SetParent(transform, false);
        var line = go.AddComponent<LineRenderer>();
        line.sharedMaterial = beamMaterial;
        line.positionCount = count;
        line.widthMultiplier = width;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return line;
    }

    void CreateSentinel(int index)
    {
        float sector = index * Mathf.PI * 2 / sentinels.Length;
        for (int attempt = 0; attempt < 12; attempt++)
        {
            float angle = sector + attempt * .17f;
            var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            homes[index] = transform.position + radial * (radius + 27f);
            if (ClearOfWeapons(homes[index])) break;
        }
        var root = new GameObject("Golem da Terra " + (index + 1));
        root.transform.SetParent(transform, false);
        root.transform.position = homes[index];
        sentinels[index] = root.transform;
        var model = Instantiate(golemPrefab, root.transform, false);
        model.name = "Golem";
        model.transform.localPosition = Vector3.zero;
        var renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            var bounds = renderers[0].bounds;
            foreach (var surface in renderers) bounds.Encapsulate(surface.bounds);
            float scale = 15.5f / Mathf.Max(.01f, bounds.size.y);
            model.transform.localScale *= scale;
            model.transform.localPosition -= (bounds.center - root.transform.position
                - Vector3.up * bounds.extents.y) * scale;
        }
    }

    public bool IsCleared => defeated == sentinels.Length;

    bool Unlocked => chemistry && chemistry.IsComplete;
    bool PlayerNear => player && HorizontalDistance(player.transform.position, transform.position) < radius + 105f && Mathf.Abs(player.transform.position.y-transform.position.y)<55f;
    static float HorizontalDistance(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));
    bool Inside(Vector3 point) => HorizontalDistance(point, transform.position) <= radius && Mathf.Abs(point.y-transform.position.y)<12f;

    void Update()
    {
        if (!player) player = FindAnyObjectByType<ThirdPersonController>();
        float now = Time.time;
        bool near = PlayerNear;
        if (Unlocked) OpenPuzzleDoor();
        bool playerInside = player && !respawning && Inside(player.transform.position);
        bool canChase = Unlocked && !respawning && player &&
            HorizontalDistance(player.transform.position, transform.position) <= radius + 40f &&
            Mathf.Abs(player.transform.position.y - transform.position.y) < 17f;
        bool charging = dischargeAt >= 0;
        bool baited = false;
        for (int i = 0; i < sentinels.Length; i++)
        {
            var enemy = sentinels[i];
            if (!enemy) continue;
            if (defeatedAt[i] >= 0)
            {
                float fall = Mathf.Clamp01((now - defeatedAt[i])/.6f);
                enemy.Rotate(90*Time.deltaTime, 110*Time.deltaTime, 300*Time.deltaTime);
                enemy.localScale = Vector3.one * (1-fall);
                enemy.position += Vector3.down * (10*Time.deltaTime);
                if (fall >= 1 && enemy.gameObject.activeSelf) enemy.gameObject.SetActive(false);
                continue;
            }
            var target = homes[i];
            if (charging && !playerInside)
            {
                target = enemy.position;
            }
            else if (canChase && (playerInside || Inside(enemy.position)))
            {
                target = player.transform.position;
                target.y = transform.position.y;
            }
            var heading = Vector3.ProjectOnPlane(target-enemy.position, Vector3.up);
            if (heading.sqrMagnitude > 4)
            {
                Vector3 step = Vector3.ClampMagnitude(heading, 24 * Time.deltaTime);
                if (ClearOfWeapons(enemy.position + step)) enemy.position += step;
                else
                {
                    Vector3 detour = Vector3.Cross(Vector3.up, step);
                    if (ClearOfWeapons(enemy.position + detour)) enemy.position += detour;
                    else if (ClearOfWeapons(enemy.position - detour)) enemy.position -= detour;
                }
                enemy.rotation = Quaternion.Slerp(enemy.rotation, Quaternion.LookRotation(heading), 6 * Time.deltaTime);
            }
            var p = enemy.position;
            p.y = transform.position.y + Mathf.Sin(now*3+i)*.65f;
            enemy.position = p;
            baited |= Inside(p);
        }

        if (Unlocked && playerInside && baited && defeated < sentinels.Length && !charging && now >= cooldownUntil)
            dischargeAt = now + WarningDuration;
        if (dischargeAt >= 0 && now >= dischargeAt)
        {
            dischargeAt = -1;
            shockUntil = now + ShockDuration;
            cooldownUntil = now + 2.8f;
            for (int i = 0; i < sentinels.Length; i++)
                if (sentinels[i] && defeatedAt[i] < 0 && Inside(sentinels[i].position))
                {
                    defeatedAt[i] = now;
                    defeated++;
                }
        }

        bool active = now < shockUntil;
        if (active && player && !respawning && Inside(player.transform.position)) StartCoroutine(Electrocute());
        RenderField(active, dischargeAt >= 0, now);
    }

    void RenderField(bool active, bool charging, float now)
    {
        var color = active ? Shock : charging ? Warning : Idle;
        ring.startColor = ring.endColor = color;
        ring.widthMultiplier = charging ? 1.1f : .66f;
        if (beamMaterial.HasProperty("_BaseColor")) beamMaterial.SetColor("_BaseColor", color);
        else beamMaterial.color = color;
        flash.intensity = active ? 7 * Mathf.Clamp01((shockUntil-now)/ShockDuration) : charging ? 1.4f : 0;
        for (int i = 0; i < bolts.Length; i++)
        {
            var line = bolts[i];
            line.enabled = active;
            if (!active) continue;
            float angle = i * Mathf.PI / bolts.Length + now * .8f;
            Vector3 edge = new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle)) * radius;
            for (int j = 0; j < line.positionCount; j++)
            {
                var point = transform.position + Vector3.Lerp(edge,-edge,j/(float)(line.positionCount-1));
                point.y += j == 0 || j == line.positionCount-1 ? .3f : 1 + Mathf.Abs(Mathf.Sin(now*39+j*2+i))*7;
                line.SetPosition(j,point);
            }
        }
    }

    IEnumerator Electrocute()
    {
        respawning = true;
        deathNoticeUntil = Time.time + 2.8f;
        var combat = player.GetComponent<Terra2Combat>();
        var safety = player.GetComponent<Terra2Safety>();
        var controller = player.GetComponent<CharacterController>();
        var input = player.GetComponent<StarterAssetsInputs>();
        var dodge = player.GetComponent<Terra2Dodge>();
        bool dodgeWasEnabled = dodge && dodge.enabled;
        if (dodge) dodge.enabled = false;
        if (input) { input.MoveInput(Vector2.zero); input.LookInput(Vector2.zero); }
        player.enabled = false;
        if (combat) combat.health = 0;
        if (PlayerStatusHUD.Instance) PlayerStatusHUD.Instance.TakeDamage(PlayerStatusHUD.Instance.MaxHealth);
        yield return new WaitForSeconds(.8f);
        if (controller) controller.enabled = false;
        player.transform.position = safety ? safety.spawn : homes[0] + Vector3.up;
        Physics.SyncTransforms();
        if (controller) controller.enabled = true;
        if (combat) combat.health = 3;
        if (PlayerStatusHUD.Instance) PlayerStatusHUD.Instance.Heal(PlayerStatusHUD.Instance.MaxHealth);
        if (dodge) dodge.enabled = dodgeWasEnabled;
        player.enabled = true;
        respawning = false;
    }

    void OnGUI()
    {
        if (Time.timeScale == 0 || (!PlayerNear && Time.time >= deathNoticeUntil)) return;
        if (notice == null) notice = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Bold, font = GameTypography.Subtitle, padding = new RectOffset(20, 20, 8, 8) };
        string message;
        if (Time.time < deathNoticeUntil) message = "Você foi atingido pela descarga. Voltando ao ponto seguro.";
        else if (!Unlocked) message = "Zona elétrica bloqueada. Resolva o puzzle na mesa da esquerda.";
        else if (Time.time < shockUntil) message = "DESCARGA! Fique fora do círculo.";
        else if (defeated == sentinels.Length) message = "Zona neutralizada. Siga ao purificador.";
        else if (dischargeAt >= 0) message = $"CHOQUE EM {Mathf.CeilToInt(dischargeAt-Time.time)} s · SAIA DO CÍRCULO";
        else message = $"Entre no círculo para atrair as sentinelas. Saia quando ele ficar amarelo.  ({defeated}/{sentinels.Length})";
        float width = Mathf.Min(Screen.width * .92f, 1080);
        float height = Mathf.Clamp(Screen.height * .12f, 70, 118);
        notice.fontSize = Mathf.Clamp(Screen.height / 29, 20, 38);
        notice.normal.textColor = Time.time < shockUntil ? Shock : Warning;
        GUI.Box(new Rect((Screen.width-width)/2,Screen.height - height - Mathf.Max(20, Screen.height*.07f),width,height), message, notice);
    }

    void OnDestroy()
    {
        if (beamMaterial) Destroy(beamMaterial);
    }
}

