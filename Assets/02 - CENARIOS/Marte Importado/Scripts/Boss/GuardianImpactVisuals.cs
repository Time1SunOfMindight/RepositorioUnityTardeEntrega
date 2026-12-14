using UnityEngine;
using UnityEngine.Rendering;
using Attack = ArenaBossEmergence.AttackKind;

// Driven by the attack's existing impact callback, after the final strike pose.
[DisallowMultipleComponent]
public sealed class GuardianImpactVisuals : MonoBehaviour
{
    enum Shape { Dust, Rock, Streak, Ring }

    sealed class Piece
    {
        public MeshRenderer Renderer;
        public MeshFilter Filter;
        public Vector3 Origin, Velocity, Size, Spin;
        public Quaternion Rotation;
        public Color Color;
        public float Started, Duration, Gravity;
        public Shape Shape;
    }

    const int Capacity = 96;
    static readonly int Tint = Shader.PropertyToID("_Tint");
    static readonly Color Sand = new Color(.68f, .36f, .22f, .78f);
    static readonly Color Stone = new Color(.58f, .29f, .18f, 1f);
    static readonly Color Highlight = new Color(1f, .76f, .43f, .92f);
    readonly Piece[] pieces = new Piece[Capacity];
    readonly RaycastHit[] groundHits = new RaycastHit[24];
    readonly System.Random random = new System.Random();
    Material transparent, opaque;
    MaterialPropertyBlock tint;
    Mesh chunk, streak, ring;
    Transform pool;
    ArenaBossEmergence owner;
    Camera viewCamera, shakenCamera;
    Quaternion originalRotation;
    float shakeStarted, shakeDuration, shakeAmplitude;
    int nextPiece;

    public void Play(ArenaBossEmergence boss, Attack attack, Vector3 point, bool perfect, bool hit)
    {
        owner = boss;
        if (!enabled || InCinematic() || !PreparePool())
            return;

        bool groundAttack = attack == Attack.Slam || attack == Attack.Cleave;
        bool slam = attack == Attack.Slam;
        float strength = boss != null ? boss.GetAttackDamage(attack) / 26f : .55f;
        Vector3 forward = boss != null ? boss.transform.forward : transform.forward;
        FindGround(point, out Vector3 ground, out Vector3 normal);
        Vector3 contact = point + Vector3.up * 1.65f;
        if (groundAttack)
            contact = ground + normal * .3f;
        if (hit && !groundAttack && boss != null && boss.player != null)
            contact = boss.player.position + Vector3.up * 1.05f;

        Color flash = perfect ? new Color(.46f, .85f, .95f, .88f) : Highlight;
        int dustCount = slam ? 22 : groundAttack ? 16 : 9;
        for (int i = 0; i < dustCount; i++)
        {
            Vector3 direction = Direction(i, dustCount, normal);
            float size = Range(.25f, .52f) * (slam ? 1.35f : 1f);
            Spawn(Shape.Dust, ground + direction * Range(.25f, .8f) + normal * .17f,
                direction * Range(1.3f, 3.6f) * strength + normal * Range(.45f, 1.6f),
                Vector3.one * size, Quaternion.Euler(Angles(180f)), Angles(110f),
                Sand * Range(.83f, 1.06f), Range(.37f, .68f), .75f);
        }

        int rockCount = slam ? 15 : groundAttack ? 10 : 5;
        for (int i = 0; i < rockCount; i++)
        {
            Vector3 direction = Direction(i, rockCount, normal);
            float size = Range(.11f, .29f) * (groundAttack ? 1.3f : 1f);
            Vector3 origin = groundAttack ? ground + direction * .65f + normal * .24f : contact;
            Spawn(Shape.Rock, origin, direction * Range(2.2f, 5.1f) * strength + normal * Range(1.4f, 3.4f),
                new Vector3(size, size * .76f, size * 1.15f), Quaternion.Euler(Angles(180f)), Angles(720f),
                Stone * Range(.75f, 1.16f), Range(.39f, .68f), 10f);
        }

        int streakCount = slam ? 12 : 7;
        for (int i = 0; i < streakCount; i++)
        {
            Vector3 direction = Direction(i, streakCount, normal);
            direction = (direction + normal * Range(.12f, .75f) + (groundAttack ? Vector3.zero : forward * .38f)).normalized;
            Spawn(Shape.Streak, contact + direction * .3f, direction * Range(3.5f, 7f) * strength,
                new Vector3(Range(.055f, .14f), .1f, Range(.55f, 1.25f)),
                Quaternion.LookRotation(direction), Vector3.zero, flash, Range(.15f, .25f), 0f);
        }

        if (groundAttack)
        {
            Quaternion orientation = Quaternion.FromToRotation(Vector3.up, normal);
            if (!slam)
                orientation *= Quaternion.Euler(0f, boss != null ? boss.transform.eulerAngles.y : 0f, 0f);
            Vector3 extent = slam ? new Vector3(5.7f, 1f, 5.7f) : new Vector3(2.15f, 1f, 4.2f);
            Spawn(Shape.Ring, ground + normal * .075f, slam ? Vector3.zero : forward * 2.2f,
                extent, orientation, Vector3.zero, flash, .48f, 0f);
            flash.a *= .48f;
            Spawn(Shape.Ring, ground + normal * .11f, slam ? Vector3.zero : forward * 1.8f,
                extent * .72f, orientation, Vector3.zero, flash, .36f, 0f);
        }

        viewCamera = boss != null && boss.cinematic != null && boss.cinematic.viewCamera != null
            ? boss.cinematic.viewCamera : Camera.main;
        float distance = viewCamera != null ? Vector3.Distance(viewCamera.transform.position, point) : 0f;
        shakeAmplitude = strength * 1.35f * (1f - Mathf.InverseLerp(8f, 34f, distance));
        shakeStarted = Time.time;
        shakeDuration = Mathf.Lerp(.14f, .34f, strength);
    }

    bool PreparePool()
    {
        if (pool != null)
            return true;
        Shader shader = Resources.Load<Shader>("GuardianImpact");
        if (shader == null || !shader.isSupported)
            return false;

        transparent = new Material(shader);
        opaque = new Material(shader) { renderQueue = (int)RenderQueue.Geometry };
        opaque.SetFloat("_DstBlend", (float)BlendMode.Zero);
        opaque.SetFloat("_ZWrite", 1f);
        tint = new MaterialPropertyBlock();
        chunk = BuildChunk();
        streak = BuildStreak();
        ring = BuildRing();
        pool = new GameObject("Guardião • efeitos de ataque").transform;
        pool.SetParent(transform, true);
        return true;
    }

    void FindGround(Vector3 point, out Vector3 ground, out Vector3 normal)
    {
        ground = point;
        normal = Vector3.up;
        float nearest = 9f;
        int count = Physics.RaycastNonAlloc(point + Vector3.up * 3f, Vector3.down, groundHits,
            nearest, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            RaycastHit sample = groundHits[i];
            if (sample.distance >= nearest || sample.normal.y < .5f || sample.transform.IsChildOf(transform))
                continue;
            if (owner != null && owner.player != null && sample.transform.IsChildOf(owner.player))
                continue;
            nearest = sample.distance;
            ground = sample.point;
            normal = sample.normal;
        }
    }

    Vector3 Direction(int index, int count, Vector3 normal)
    {
        float angle = (index + Range(-.35f, .35f)) * Mathf.PI * 2f / count;
        return Quaternion.FromToRotation(Vector3.up, normal) * new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
    }

    float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
    Vector3 Angles(float span) => new Vector3(Range(-span, span), Range(-span, span), Range(-span, span));

    void Spawn(Shape shape, Vector3 position, Vector3 velocity, Vector3 size, Quaternion rotation,
        Vector3 spin, Color color, float duration, float gravity)
    {
        int index = nextPiece;
        nextPiece = (nextPiece + 1) % Capacity;
        if (pieces[index] == null)
        {
            var instance = new GameObject("Partícula de impacto");
            instance.layer = gameObject.layer;
            instance.transform.SetParent(pool, false);
            var renderer = instance.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            pieces[index] = new Piece { Renderer = renderer, Filter = instance.AddComponent<MeshFilter>() };
        }
        Piece piece = pieces[index];
        piece.Shape = shape;
        piece.Origin = position;
        piece.Velocity = velocity;
        piece.Size = size;
        piece.Rotation = rotation;
        piece.Spin = spin;
        piece.Color = color;
        piece.Started = Time.time;
        piece.Duration = duration;
        piece.Gravity = gravity;
        piece.Filter.sharedMesh = shape == Shape.Ring ? ring : shape == Shape.Streak ? streak : chunk;
        piece.Renderer.sharedMaterial = shape == Shape.Rock ? opaque : transparent;
        piece.Renderer.enabled = true;
        Animate(piece, 0f);
    }

    void LateUpdate()
    {
        if (pool == null)
            return;
        if (InCinematic())
        {
            ClearEffects();
            return;
        }
        foreach (Piece piece in pieces)
            if (piece != null && piece.Renderer.enabled)
                Animate(piece, Time.time - piece.Started);
    }

    void Animate(Piece piece, float age)
    {
        float progress = Mathf.Clamp01(age / piece.Duration);
        if (progress >= 1f)
        {
            piece.Renderer.enabled = false;
            return;
        }

        float remaining = 1f - progress;
        float growth = piece.Shape switch
        {
            Shape.Ring => Mathf.Lerp(.14f, 1f, 1f - remaining * remaining),
            Shape.Dust => Mathf.Lerp(.75f, 1.9f, progress),
            Shape.Rock => Mathf.Lerp(.12f, 1f, Mathf.Min(1f, remaining * 3f)),
            _ => Mathf.Lerp(1f, .2f, progress)
        };
        Transform pose = piece.Renderer.transform;
        pose.SetPositionAndRotation(piece.Origin + piece.Velocity * age - Vector3.up * (.5f * piece.Gravity * age * age),
            piece.Rotation * Quaternion.Euler(piece.Spin * age));
        pose.localScale = piece.Size * growth;
        Color color = piece.Color;
        color.a = piece.Shape == Shape.Rock ? 1f : color.a * remaining * remaining;
        if (tint == null) tint = new MaterialPropertyBlock();
        tint.SetColor(Tint, color);
        piece.Renderer.SetPropertyBlock(tint);
    }

    bool InCinematic()
    {
        if (owner == null)
            return false;
        return owner.BriefingOpen || (owner.cinematic != null && owner.cinematic.IsPlaying) ||
            (owner.TryGetComponent(out GuardianDialogueCinematic dialogue) && dialogue.IsRunning);
    }

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += BeginCamera;
        RenderPipelineManager.endCameraRendering += EndCamera;
    }

    void BeginCamera(ScriptableRenderContext context, Camera camera)
    {
        if (camera != viewCamera || camera.cameraType != CameraType.Game || shakeAmplitude <= 0f || InCinematic())
            return;
        float elapsed = Time.time - shakeStarted;
        if (elapsed >= shakeDuration)
            return;

        float envelope = 1f - elapsed / shakeDuration;
        float magnitude = envelope * envelope * shakeAmplitude;
        float pitch = Mathf.Cos(elapsed * 53f) * magnitude;
        float yaw = Mathf.Sin(elapsed * 41f) * magnitude * .54f;
        shakenCamera = camera;
        originalRotation = camera.transform.localRotation;
        camera.transform.localRotation = originalRotation * Quaternion.Euler(pitch, yaw, yaw * .45f);
    }

    void EndCamera(ScriptableRenderContext context, Camera camera)
    {
        if (camera == shakenCamera)
            RestoreCamera();
    }

    void RestoreCamera()
    {
        if (shakenCamera != null)
            shakenCamera.transform.localRotation = originalRotation;
        shakenCamera = null;
    }

    public void ClearEffects()
    {
        RestoreCamera();
        shakeAmplitude = 0f;
        foreach (Piece piece in pieces)
            if (piece != null && piece.Renderer != null)
                piece.Renderer.enabled = false;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= BeginCamera;
        RenderPipelineManager.endCameraRendering -= EndCamera;
        ClearEffects();
    }

    void OnDestroy()
    {
        Destroy(transparent);
        Destroy(opaque);
        Destroy(chunk);
        Destroy(streak);
        Destroy(ring);
        if (pool != null)
            Destroy(pool.gameObject);
    }

    static Mesh BuildChunk()
    {
        Vector3[] corners =
        {
            new Vector3(.07f, .69f, -.06f), new Vector3(-.62f, -.04f, -.21f),
            new Vector3(-.11f, .04f, .64f), new Vector3(.58f, .1f, .22f),
            new Vector3(.38f, -.09f, -.57f), new Vector3(-.08f, -.56f, .09f)
        };
        int[] faces = { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 1, 5, 2, 1, 5, 3, 2, 5, 4, 3, 5, 1, 4 };
        var vertices = new Vector3[faces.Length];
        var colors = new Color[faces.Length];
        var triangles = new int[faces.Length];
        float[] shades = { 1f, .83f, .96f, .72f, .67f, .61f, .7f, .56f };
        for (int i = 0; i < faces.Length; i++)
        {
            vertices[i] = corners[faces[i]];
            triangles[i] = i;
            float shade = shades[i / 3];
            colors[i] = new Color(shade, shade, shade, 1f);
        }
        return CreateMesh("Pedra facetada", vertices, colors, triangles);
    }

    static Mesh BuildStreak()
    {
        Vector3[] vertices = { Vector3.forward, Vector3.left, Vector3.back * .25f, Vector3.right,
            Vector3.up * .65f, Vector3.down * .65f };
        Color[] colors = { Color.white, Color.white, new Color(1f, 1f, 1f, .2f),
            Color.white, Color.white, Color.white };
        return CreateMesh("Traço de impacto", vertices, colors,
            new[] { 0, 1, 3, 1, 2, 3, 0, 4, 5, 4, 2, 5 });
    }

    static Mesh BuildRing()
    {
        const int segments = 24;
        var vertices = new Vector3[segments * 2];
        var colors = new Color[vertices.Length];
        var triangles = new int[segments * 6];
        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            int outer = i * 2;
            int next = ((i + 1) % segments) * 2;
            vertices[outer] = radial * (i % 3 == 0 ? 1.04f : 1f);
            vertices[outer + 1] = radial * (i % 4 == 0 ? .88f : .955f);
            colors[outer] = Color.white;
            colors[outer + 1] = new Color(1f, 1f, 1f, .24f);
            int triangle = i * 6;
            triangles[triangle] = outer;
            triangles[triangle + 1] = next;
            triangles[triangle + 2] = outer + 1;
            triangles[triangle + 3] = outer + 1;
            triangles[triangle + 4] = next;
            triangles[triangle + 5] = next + 1;
        }
        return CreateMesh("Onda de choque facetada", vertices, colors, triangles);
    }

    static Mesh CreateMesh(string name, Vector3[] vertices, Color[] colors, int[] triangles)
    {
        var mesh = new Mesh { name = name, vertices = vertices, colors = colors, triangles = triangles };
        mesh.RecalculateBounds();
        return mesh;
    }
}
