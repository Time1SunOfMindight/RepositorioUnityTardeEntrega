using System.Collections.Generic;
using StarterAssets;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public sealed class JupiterParkour : MonoBehaviour
{
    readonly HashSet<Collider> ice = new();
    readonly HashSet<Collider> lava = new();
    readonly Dictionary<Collider, MovingPlatform> moving = new();
    readonly List<MovingPlatform> platforms = new();
    readonly List<LaserGate> laserGates = new();
    readonly List<GameObject> airCurrents = new();
    readonly List<(Transform emitter, float groundY, float platformY, Vector3 scale)> groundedEmitters = new();
    Material mistMaterial;
    Texture2D mistTexture;
    Material laserMaterial;
    MaterialPropertyBlock laserTint;
    CharacterController playerCapsule;
    float nextLaserHit;
    Transform checkpoint;
    Vector3 iceVelocity;
    float nextDamage;
    float frost;
    bool onIce;
    Texture2D frostOverlay;
    float fallHeight = float.NegativeInfinity;
    ThirdPersonController movement;

    sealed class LaserGate
    {
        public LineRenderer beam;
        public Vector3 left, right;
        public float offset;
    }

    sealed class MovingPlatform
    {
        public Transform transform;
        public Vector3 origin, travel, delta;
        public float speed, phase;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= SetUp;
        SceneManager.sceneLoaded += SetUp;
    }

    static void SetUp(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Jupiter_Arena") return;
        foreach (var root in scene.GetRootGameObjects())
        {
            var player = root.GetComponentInChildren<ThirdPersonController>();
            if (!player) continue;
            if (!Camera.main)
            {
                var cameraRoot = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                SceneManager.MoveGameObjectToScene(cameraRoot, scene);
                cameraRoot.tag = "MainCamera";
                var camera = cameraRoot.GetComponent<Camera>();
                camera.farClipPlane = 2500f;
                camera.fieldOfView = 55f;
                cameraRoot.transform.SetPositionAndRotation(
                    player.transform.position - player.transform.forward * 4f + Vector3.up * 2f,
                    player.transform.rotation);
                cameraRoot.AddComponent<SimpleFollowCamera>().target = player.transform;
            }
            player.JumpHeight = 1.92f;
            player.gameObject.AddComponent<JupiterParkour>();
            player.gameObject.AddComponent<JupiterArenaBoss>();
            return;
        }
    }

    void Start()
    {
        movement = GetComponent<ThirdPersonController>();
        playerCapsule = GetComponent<CharacterController>();
        checkpoint = GameObject.Find("PlayerSpawn")?.transform;
        var finalStep = GameObject.Find("Etapa 14");
        if (checkpoint && finalStep)
            fallHeight = Mathf.Min(checkpoint.position.y, finalStep.transform.position.y) - 3.5f;
        BuildLaserGates(finalStep ? finalStep.transform.parent : null);
        Material ember = null;
        var renderers = FindObjectsByType<MeshRenderer>();
        foreach (var renderer in renderers)
        {
            if (renderer.gameObject.scene == gameObject.scene && renderer.sharedMaterial && renderer.sharedMaterial.name == "Brasa")
            {
                ember = renderer.sharedMaterial;
                break;
            }
        }
        foreach (var renderer in renderers)
        {
            if (renderer.gameObject.scene != gameObject.scene) continue;
            var material = renderer.sharedMaterial;
            string surface = material ? material.name : "";
            bool aurora = renderer.transform.parent && renderer.transform.parent.name == "Passagem da Aurora";
            bool fireStep = aurora && (renderer.name == "Etapa 12" || renderer.name == "Etapa 13");
            if (fireStep && ember) renderer.sharedMaterial = ember;
            bool slippery = !fireStep && (surface == "Gelo azul" || surface == "Neve" ||
                (aurora && (renderer.name == "Etapa 3" || renderer.name == "Etapa 6")));
            bool hot = fireStep || renderer.name == "Veio de lava" || surface == "Brasa" || surface.Contains("Lava", System.StringComparison.OrdinalIgnoreCase);
            Vector3 travel = renderer.name switch
            {
                "Etapa 4" when aurora => renderer.transform.parent.right * 1.55f,
                "Etapa 7" when aurora => Vector3.up * .85f,
                "Etapa 9" when aurora => renderer.transform.parent.right * 2.25f,
                "Etapa 12" when aurora => renderer.transform.parent.right * 1.75f + Vector3.up * .60f,
                "Salto baixo" when aurora => renderer.transform.parent.right * .85f,
                "03 - Salto" => new Vector3(2.35f, 0, 0),
                "06 - Salto" => new Vector3(0, 1.35f, 0),
                "09 - Salto" => new Vector3(0, 0, 2.4f),
                "12 - Salto" => new Vector3(2.25f, .6f, 0),
                "Salto 3" => new Vector3(0, 0, 1.6f),
                "Salto 7" => new Vector3(1.55f, .35f, 0),
                "Salto 10" => new Vector3(0, .75f, 0),
                _ => Vector3.zero
            };
            if (!slippery && !hot && travel == Vector3.zero) continue;
            if (aurora && (fireStep || renderer.name == "Etapa 3" || renderer.name == "Etapa 6"))
                AddSurfaceLight(renderer, fireStep);
            if (travel != Vector3.zero && renderer.isPartOfStaticBatch)
            {
                if (!renderer.TryGetComponent<MeshFilter>(out var originalMesh) || !originalMesh.sharedMesh) continue;
                var dynamicStep = new GameObject(renderer.name + " / móvel", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
                dynamicStep.transform.SetParent(renderer.transform, false);
                dynamicStep.GetComponent<MeshFilter>().sharedMesh = originalMesh.sharedMesh;
                dynamicStep.GetComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
                dynamicStep.GetComponent<MeshCollider>().sharedMesh = originalMesh.sharedMesh;
                foreach (var originalCollider in renderer.GetComponents<Collider>()) originalCollider.enabled = false;
                renderer.enabled = false;
                var glow = renderer.GetComponentInChildren<Light>();
                if (glow) glow.transform.SetParent(dynamicStep.transform, true);
                var movingCollider = dynamicStep.GetComponent<Collider>();
                if (hot) lava.Add(movingCollider);
                if (aurora) AttachAuroraPlatformPieces(renderer.transform, dynamicStep.transform);
                RegisterMovingPlatform(dynamicStep.transform, movingCollider, travel, slippery);
                continue;
            }
            var collider = renderer.GetComponent<Collider>();
            if (!collider && renderer.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh)
            {
                var meshCollider = renderer.gameObject.AddComponent<MeshCollider>();
                meshCollider.sharedMesh = filter.sharedMesh;
                collider = meshCollider;
            }
            if (!collider) continue;
            if (slippery) ice.Add(collider);
            if (hot) lava.Add(collider);
            if (travel == Vector3.zero) continue;
            if (aurora) AttachAuroraPlatformPieces(renderer.transform, renderer.transform);
            RegisterMovingPlatform(renderer.transform, collider, travel, slippery);
        }
        BuildAirCurrents(finalStep ? finalStep.transform.parent : null);
    }

    void BuildAirCurrents(Transform passage)
    {
        if (!passage) return;
        var particleMaterial = Resources.Load<Material>("Venus/Quaternius/Fogo particulas URP");
        if (!particleMaterial) return;

        mistTexture = CreateMistTexture();
        mistMaterial = new Material(particleMaterial) { name = "Névoa da Passagem da Aurora" };
        mistMaterial.SetTexture("_BaseMap", mistTexture);
        mistMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);

        var ground = GameObject.Find("Chao_Infinito_Jupiter");
        float groundLevel = ground ? ground.transform.position.y : fallHeight;
        if (!float.IsFinite(groundLevel)) groundLevel = passage.position.y - 20f;
        for (int step = 1; step <= 14; step++)
        {
            var platform = passage.Find($"Etapa {step}");
            if (!platform) continue;
            var movingVisual = platform.Find($"{platform.name} / móvel");
            if (movingVisual) platform = movingVisual;
            CreateAirColumn(platform, passage, groundLevel, Vector2.zero, false);
        }

        var lookout = passage.Find("Pedestal de gelo");
        if (lookout)
        {
            CreateAirColumn(lookout, passage, groundLevel, new Vector2(-1.45f, -.95f), true);
            CreateAirColumn(lookout, passage, groundLevel, new Vector2(1.45f, -.95f), true);
            CreateAirColumn(lookout, passage, groundLevel, new Vector2(0f, 1.45f), true);
        }
    }

    void CreateAirColumn(Transform platform, Transform passage, float groundLevel, Vector2 offset, bool wide)
    {
        if (!platform.TryGetComponent<Renderer>(out var surface)) return;
        Bounds bounds = surface.bounds;
        float top = bounds.min.y - .12f;
        Vector3 position = new Vector3(bounds.center.x, top, bounds.center.z)
            + passage.right * offset.x + passage.forward * offset.y;
        float floor = groundLevel;
        foreach (var hit in Physics.RaycastAll(position, Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(passage) || hit.transform.IsChildOf(transform) || hit.normal.y < .55f)
                continue;
            floor = Mathf.Max(floor, hit.point.y);
        }

        float height = Mathf.Max(.25f, top - floor - .10f);
        var air = new GameObject("Coluna de ar do chão à plataforma");
        air.transform.SetPositionAndRotation(new Vector3(position.x, top - height, position.z), Quaternion.identity);
        air.transform.SetParent(platform, true);
        airCurrents.Add(air);
        groundedEmitters.Add((air.transform, top - height, platform.position.y, air.transform.localScale));

        bool warm = bounds.center.y < passage.TransformPoint(new Vector3(0f, -7.7f, 0f)).y;
        AddAirParticles(air.transform, warm, false, height, wide);
        AddAirParticles(air.transform, warm, true, height, wide);
    }

    static Texture2D CreateMistTexture()
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Máscara suave de névoa", wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = x / (size - 1f);
            float v = y / (size - 1f);
            float edge = 1f - Mathf.Clamp01(new Vector2(u - .5f, v - .5f).magnitude * 2f);
            float noise = .68f * Mathf.PerlinNoise(u * 5f, v * 5f) +
                          .32f * Mathf.PerlinNoise(u * 12f + 6f, v * 12f + 4f);
            pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, edge) * noise);
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    void AddAirParticles(Transform anchor, bool warm, bool motes, float height, bool wide)
    {
        var particles = new GameObject(motes ? "Poeira suspensa" : "Névoa ascendente").AddComponent<ParticleSystem>();
        particles.transform.SetParent(anchor, false);
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.loop = true;
        main.prewarm = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = motes ? 44 : 64;
        main.startSpeed = 0f;
        float lifetime = Mathf.Clamp(height / 6f, .8f, 4.5f);
        main.startLifetime = lifetime;
        main.startSize = motes ? new ParticleSystem.MinMaxCurve(.045f, .12f)
            : new ParticleSystem.MinMaxCurve(wide ? 1.3f : .95f, wide ? 2.2f : 1.55f);
        main.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
        main.startColor = warm
            ? new Color(.86f, .70f, .57f, motes ? .66f : .49f)
            : new Color(.76f, .86f, .90f, motes ? .74f : .60f);

        var emission = particles.emission;
        emission.rateOverTime = motes ? 9f : 13f;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = wide ? .95f : motes ? .55f : .42f;
        shape.scale = new Vector3(1f, .23f, 1f);
        var velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(-.23f, .23f);
        velocity.y = new ParticleSystem.MinMaxCurve(height / lifetime * .94f, height / lifetime);
        velocity.z = new ParticleSystem.MinMaxCurve(-.20f, .20f);
        var turbulence = particles.noise;
        turbulence.enabled = true;
        turbulence.strength = motes ? .24f : .17f;
        turbulence.frequency = .72f;
        turbulence.scrollSpeed = .38f;

        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .21f),
                    new GradientAlphaKey(.63f, .7f), new GradientAlphaKey(0f, 1f) });
        var color = particles.colorOverLifetime;
        color.enabled = true;
        color.color = fade;
        var growth = particles.sizeOverLifetime;
        growth.enabled = true;
        growth.size = new ParticleSystem.MinMaxCurve(1f,
            AnimationCurve.EaseInOut(0f, .55f, 1f, motes ? .80f : 1.26f));

        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mistMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        particles.Play();
    }

    void BuildLaserGates(Transform passage)
    {
        if (!passage) return;
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (!shader) return;

        laserMaterial = new Material(shader);
        laserTint = new MaterialPropertyBlock();
        foreach (int step in new[] { 3, 6, 10, 13 })
        {
            var platform = passage.Find($"Etapa {step}");
            if (!platform) continue;

            Transform left = null, right = null;
            foreach (Transform post in passage)
            {
                if (post.name != "Portico" ||
                    Mathf.Abs(post.localPosition.z - platform.localPosition.z) > .1f) continue;
                if (post.localPosition.x < 0f) left = post;
                else right = post;
            }
            if (!left || !right) continue;

            var beam = new GameObject($"Laser / Etapa {step}").AddComponent<LineRenderer>();
            beam.transform.SetParent(passage, false);
            beam.positionCount = 2;
            beam.sharedMaterial = laserMaterial;
            beam.numCapVertices = 4;
            Vector3 a = Vector3.Lerp(left.position, right.position, .06f) - passage.up * .91f;
            Vector3 b = Vector3.Lerp(right.position, left.position, .06f) - passage.up * .91f;
            beam.SetPosition(0, a);
            beam.SetPosition(1, b);
            laserGates.Add(new LaserGate { beam = beam, left = a, right = b, offset = laserGates.Count * .68f });
        }
    }

    void UpdateLaserGates()
    {
        bool canHit = movement && movement.enabled && playerCapsule && playerCapsule.enabled;
        foreach (var gate in laserGates)
        {
            float cycle = Mathf.Repeat(Time.time + gate.offset, 3.4f);
            bool active = cycle >= 2.1f;
            gate.beam.enabled = cycle >= 1.7f;
            if (!gate.beam.enabled) continue;

            gate.beam.widthMultiplier = active ? .12f : .035f + .025f * Mathf.Sin(cycle * 52f);
            var tint = laserTint;
            tint.SetColor("_BaseColor", active ? new Color(2.8f, .23f, .08f) : new Color(1.1f, .65f, .15f));
            gate.beam.SetPropertyBlock(tint);

            if (!active || !canHit || Time.time < nextLaserHit) continue;
            Bounds bounds = playerCapsule.bounds;
            if (gate.left.y < bounds.min.y || gate.left.y > bounds.max.y) continue;
            Vector3 segment = gate.right - gate.left;
            Vector3 player = new Vector3(bounds.center.x, gate.left.y, bounds.center.z);
            float along = Mathf.Clamp01(Vector3.Dot(player - gate.left, segment) / segment.sqrMagnitude);
            float radius = Mathf.Min(bounds.extents.x, bounds.extents.z) + .06f;
            if ((player - (gate.left + segment * along)).sqrMagnitude > radius * radius) continue;

            var hud = PlayerStatusHUD.Instance;
            if (!hud) continue;
            nextLaserHit = Time.time + .9f;
            hud.TakeDamage(12f);
            if (hud.Health <= 0f && checkpoint)
                Respawn("Laser da Passagem da Aurora");
        }
    }

    static void AddSurfaceLight(Renderer renderer, bool fire)
    {
        var light = new GameObject(fire ? "Brilho da lava" : "Brilho do gelo").AddComponent<Light>();
        light.transform.SetParent(renderer.transform, true);
        var bounds = renderer.bounds;
        light.transform.position = new Vector3(bounds.center.x, bounds.max.y + .65f, bounds.center.z);
        light.type = LightType.Point;
        light.color = fire ? new Color(1f, .25f, .06f) : new Color(.29f, .76f, 1f);
        light.range = fire ? 5.3f : 4.5f;
        light.intensity = fire ? 5f : 3.8f;
        light.shadows = LightShadows.None;
    }

    static void AttachAuroraPlatformPieces(Transform step, Transform movingRoot)
    {
        var passage = step.parent;
        var stepPosition = step.localPosition;
        for (int i = passage.childCount - 1; i >= 0; i--)
        {
            var piece = passage.GetChild(i);
            if (piece.name != "Soleira" && piece.name != "Baliza") continue;
            var position = piece.localPosition;
            if (Mathf.Abs(position.z - stepPosition.z) > .01f) continue;

            // The sill was authored on the centerline before some steps were moved sideways.
            if (piece.name == "Soleira")
            {
                position.x = stepPosition.x;
                piece.localPosition = position;
            }

            piece.SetParent(movingRoot, true);
        }
    }

    void RegisterMovingPlatform(Transform step, Collider collider, Vector3 travel, bool slippery)
    {
        var size = step.localScale;
        step.localScale = new Vector3(size.x * .80f, size.y, size.z * .83f);
        var platform = new MovingPlatform
        {
            transform = step,
            origin = step.position,
            travel = travel,
            speed = 1.35f + Mathf.Min(platforms.Count, 8) * .09f,
            phase = platforms.Count * .85f
        };
        if (slippery) ice.Add(collider);
        platforms.Add(platform);
        foreach (var surface in step.GetComponentsInChildren<Collider>())
            moving[surface] = platform;
    }

    void Respawn(string cause)
    {
        if (TryGetComponent<JupiterArenaBoss>(out var arena) && arena.TryRespawn(cause)) return;
        VenusDeathScreen.Respawn(movement, checkpoint, cause);
    }

    void Update()
    {
        UpdateLaserGates();
        float targetFrost = onIce && movement && movement.enabled ? 1f : 0f;
        frost = Mathf.MoveTowards(frost, targetFrost, Time.unscaledDeltaTime * (targetFrost > frost ? 4.8f : 2.6f));
        if (movement && movement.enabled && checkpoint && transform.position.y < fallHeight)
        {
            Respawn("Queda na Passagem da Aurora");
            return;
        }
        foreach (var platform in platforms)
        {
            Vector3 position = platform.origin + platform.travel * Mathf.Sin(Time.time * platform.speed + platform.phase);
            platform.delta = position - platform.transform.position;
            platform.transform.position = position;
        }
        if (platforms.Count > 0) Physics.SyncTransforms();
        foreach (var column in groundedEmitters)
        {
            var emitter = column.emitter;
            var position = emitter.position;
            float drift = position.y - column.groundY;
            if (Mathf.Abs(drift) < .005f) continue;
            float scale = emitter.parent.position.y - column.groundY;
            float initial = column.platformY - column.groundY;
            if (initial > .25f)
                emitter.localScale = Vector3.Scale(column.scale, new Vector3(1f, Mathf.Max(.25f, scale / initial), 1f));
            position.y = column.groundY;
            emitter.position = position;
        }
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || frost <= .001f) return;
        if (!frostOverlay)
        {
            const int size = 96;
            frostOverlay = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Geada de Júpiter",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (size - 1f);
                float v = y / (size - 1f);
                float edge = 2f * Mathf.Max(Mathf.Abs(u - .5f), Mathf.Abs(v - .5f));
                float crystals = Mathf.PerlinNoise(u * 27f, v * 21f);
                float alpha = Mathf.SmoothStep(.025f, .64f, Mathf.InverseLerp(.48f, 1f, edge));
                pixels[y * size + x] = new Color(.62f, .84f, 1f, alpha * Mathf.Lerp(.65f, 1f, crystals));
            }
            frostOverlay.SetPixels32(pixels);
            frostOverlay.Apply(false, true);
        }
        var oldColor = GUI.color;
        var oldDepth = GUI.depth;
        GUI.depth = 20;
        GUI.color = new Color(1f, 1f, 1f, frost);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), frostOverlay);
        GUI.color = oldColor;
        GUI.depth = oldDepth;
    }

    void OnDestroy()
    {
        if (frostOverlay) Destroy(frostOverlay);
        foreach (var current in airCurrents)
            if (current) Destroy(current);
        if (mistMaterial) Destroy(mistMaterial);
        if (mistTexture) Destroy(mistTexture);
        foreach (var gate in laserGates)
            if (gate.beam) Destroy(gate.beam.gameObject);
        if (laserMaterial) Destroy(laserMaterial);
    }

    public Vector3 AdjustMovement(Vector3 velocity, bool grounded, CharacterController controller, bool hasInput)
    {
        // Use the capsule's feet so contact stays accurate if the model uses an offset pivot.
        Bounds capsule = controller.bounds;
        var origin = new Vector3(capsule.center.x, capsule.min.y + .28f, capsule.center.z);
        bool hasFloor = Physics.Raycast(origin, Vector3.down, out var hit,
            grounded ? .52f : .35f, ~0,
            QueryTriggerInteraction.Ignore);
        onIce = hasFloor && ice.Contains(hit.collider);
        if (hasFloor && lava.Contains(hit.collider) && Time.time >= nextDamage)
        {
            var health = PlayerStatusHUD.Instance;
            if (health)
            {
                nextDamage = Time.time + 1.05f;
                health.TakeDamage(8f);
                if (health.Health <= 0)
                {
                    Respawn("Queimadura na lava");
                    iceVelocity = Vector3.zero;
                    return Vector3.zero;
                }
            }
        }

        if (!onIce) iceVelocity = velocity;
        else iceVelocity = Vector3.MoveTowards(iceVelocity, hasInput ? velocity : Vector3.zero,
            (hasInput ? 2.6f : .38f) * Time.deltaTime);
        if (hasFloor && moving.TryGetValue(hit.collider, out var platform))
            controller.Move(platform.delta);
        return iceVelocity;
    }
}
