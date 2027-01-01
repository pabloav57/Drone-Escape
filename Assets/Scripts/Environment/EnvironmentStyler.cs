using UnityEngine;

public class EnvironmentStyler : MonoBehaviour
{
    public Color skyColor = new Color(0.45f, 0.58f, 0.72f, 1f);
    public Color fogColor = new Color(0.56f, 0.62f, 0.64f, 1f);
    public float fogDensity = 0.008f;
    public Color sunlightColor = new Color(1f, 0.89f, 0.72f, 1f);
    public float sunlightIntensity = 1.45f;
    public float groundFollowStep = 180f;
    public int scorePerBiome = 80;

    private static readonly int SkyTime = Shader.PropertyToID("_SkyTime");
    private static readonly int Storm = Shader.PropertyToID("_Storm");
    private static readonly int CycleSeconds = Shader.PropertyToID("_CycleSeconds");
    private static readonly int Lightning = Shader.PropertyToID("_Lightning");
    internal DisplaySettings Display { get; private set; }
    internal SkySettings Settings { get; private set; }

    private Camera mainCamera;
    private SkyMode mode;
    private SkyMode? randomSky;
    private Material originalSky;
    private Material flightSky;
    private Light sun;
    private float skyTime;
    private float lastStorm = -1f;

    private static readonly int BiomeWeights = Shader.PropertyToID("_Biomes");
    private static readonly int Landscape = Shader.PropertyToID("_Landscape");
    private Vector2 landscape;
    private static readonly int MarkerIntensity = Shader.PropertyToID("_MarkerIntensity");
    private static readonly int GroundTravel = Shader.PropertyToID("_Travel");
    private Renderer groundRenderer;
    private MaterialPropertyBlock groundProperties;
    private BuildingSpawner city;
    private Vector4 weights;
    private Vector4 previousWeights;
    private float transition;
    private Transform followTarget;
    private Vector3 groundBasePosition;
    private GameController gameController;
    private int currentBiomeIndex;

    // El orden coincide con los canales de _Biomes en FlightGround (verde, carretera, desierto, nocturno).
    private readonly GroundBiome[] biomes =
    {
        new GroundBiome(new Color(0.45f, 0.58f, 0.72f, 1f), new Color(0.56f, 0.62f, 0.64f, 1f)),
        new GroundBiome(new Color(0.35f, 0.45f, 0.55f, 1f), new Color(0.38f, 0.43f, 0.45f, 1f)),
        new GroundBiome(new Color(0.58f, 0.56f, 0.48f, 1f), new Color(0.64f, 0.58f, 0.46f, 1f)),
        new GroundBiome(new Color(0.16f, 0.22f, 0.31f, 1f), new Color(0.18f, 0.22f, 0.27f, 1f))
    };

    void Awake()
    {
        Settings = new SkySettings();
        Display = new DisplaySettings();
    }

    void Start()
    {
        ApplyAtmosphere();
        StyleCamera();
        gameController = FindAnyObjectByType<GameController>();
        StyleGround();
        ApplySky(gameController == null ? Settings.Menu : Settings.Game);
    }

    void LateUpdate()
    {
        UpdateGround();
        if (mode == SkyMode.Dynamic && (gameController == null || gameController.IsPlaying))
        {
            UpdateWeather(Time.deltaTime);
        }
    }

    private void ApplyAtmosphere()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.44f, 0.52f, 0.62f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.31f, 0.35f, 0.38f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.18f, 0.2f, 0.18f, 1f);
        RenderSettings.ambientIntensity = 0.85f;
    }

    private void StyleCamera()
    {
        mainCamera = Camera.main;
        if (mainCamera == null)
        {
            return;
        }

        mainCamera.backgroundColor = skyColor;
        originalSky = RenderSettings.skybox;
        if (originalSky == null || !originalSky.HasProperty(SkyTime))
        {
            return;
        }

        // Cada escena anima su propia copia, sin modificar el material del proyecto.
        flightSky = new Material(originalSky);
        RenderSettings.skybox = flightSky;
    }

    internal void ApplySky(SkySettings.Choice choice)
    {
        if (mainCamera == null)
        {
            return;
        }

        mode = choice.Mode;
        if (mode == SkyMode.Random)
        {
            // Un único sorteo por escena, independiente de la generación de obstáculos.
            randomSky ??= (SkyMode)new System.Random().Next((int)SkyMode.Sunset, (int)SkyMode.Storm + 1);
            mode = randomSky.Value;
        }

        if (groundRenderer != null)
        {
            // Menos contraste en las balizas al elegir un fondo liso o desactivar destellos.
            groundProperties.SetFloat(MarkerIntensity, mode == SkyMode.Solid || !Settings.Lightning ? 0.22f : 1f);
            groundRenderer.SetPropertyBlock(groundProperties);
        }

        StyleSunlight();
        if (mode == SkyMode.Solid || flightSky == null)
        {
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = mode == SkyMode.Solid ? SkySettings.Colors[choice.ColorIndex] : skyColor;
            ApplyAtmosphere();
            RenderSettings.fogColor = mainCamera.backgroundColor;
            return;
        }

        mainCamera.clearFlags = CameraClearFlags.Skybox;
        lastStorm = -1f;
        bool animate = mode == SkyMode.Dynamic;
        flightSky.SetFloat(Lightning, animate && Settings.Lightning ? originalSky.GetFloat(Lightning) : 0f);
        if (animate)
        {
            UpdateWeather(0f);
            return;
        }

        flightSky.SetFloat(SkyTime, 0f);
        ApplyWeather(mode == SkyMode.Storm ? 1f : mode == SkyMode.Cloudy ? 0.5f : 0f);
    }

    private void StyleSunlight()
    {
        sun = RenderSettings.sun != null ? RenderSettings.sun : FindAnyObjectByType<Light>();
        if (sun == null)
        {
            return;
        }

        sun.color = sunlightColor;
        sun.intensity = sunlightIntensity;
        // En el fondo liso, la luz lateral evita el reflejo frontal bajo el dron.
        Vector3 direction = mode == SkyMode.Solid
            ? new Vector3(0.65f, -1f, 0.35f)
            : new Vector3(0.125f, -0.3f, -1f);
        sun.transform.rotation = Quaternion.LookRotation(direction);
    }

    private void UpdateWeather(float deltaTime)
    {
        if (flightSky == null || (deltaTime == 0f && lastStorm >= 0f))
        {
            return;
        }

        skyTime += deltaTime;
        flightSky.SetFloat(SkyTime, skyTime);
        float duration = flightSky.GetFloat(CycleSeconds);
        float storm;
        if (duration > 0f)
        {
            // Breve calma al inicio y en mitad del ciclo. El viento no se reinicia al despejar.
            float phase = Mathf.Repeat(skyTime / duration, 1f);
            float progress = Mathf.InverseLerp(0.125f, 0.425f, Mathf.Min(phase, 1f - phase));
            storm = Mathf.SmoothStep(0f, 1f, progress);
        }
        else
        {
            storm = originalSky.GetFloat(Storm);
        }

        ApplyWeather(storm);
    }

    private void ApplyWeather(float storm)
    {
        if (Mathf.Approximately(storm, lastStorm))
        {
            return;
        }

        flightSky.SetFloat(Storm, storm);
        lastStorm = storm;
        GroundBiome biome = biomes[currentBiomeIndex];
        Color horizon = Color.Lerp(new Color(0.96f, 0.644f, 0.5f), new Color(0.37f, 0.48f, 0.61f), storm);
        RenderSettings.fogColor = Color.Lerp(horizon, biome.fogColor, 0.12f);
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.75f, 0.65f, 0.77f), new Color(0.43f, 0.55f, 0.72f), storm);
        RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.fogColor, biome.skyColor, 0.45f);
        if (sun != null)
        {
            sun.color = Color.Lerp(sunlightColor, new Color(0.65f, 0.78f, 1f), storm);
            sun.intensity = sunlightIntensity * Mathf.Lerp(1f, 0.52f, storm);
        }
    }

    private void OnDestroy()
    {
        if (flightSky != null)
        {
            if (RenderSettings.skybox == flightSky)
            {
                RenderSettings.skybox = originalSky;
            }
            Destroy(flightSky);
        }
    }

    private void StyleGround()
    {
        GameObject ground = GameObject.Find("Terrain");
        if (ground == null || !ground.TryGetComponent(out groundRenderer))
        {
            return;
        }

        groundBasePosition = ground.transform.position;
        city = FindAnyObjectByType<BuildingSpawner>();
        followTarget = gameController != null ? gameController.drone : null;
        groundProperties = new MaterialPropertyBlock();
        PreviewGround();
    }

    internal void PreviewGround()
    {
        if (groundRenderer == null) return;

        currentBiomeIndex = Mathf.Max(0, Settings.Ground - 1);
        weights = Vector4.zero;
        weights[currentBiomeIndex] = 1f;
        groundProperties.SetVector(BiomeWeights, weights);
        groundRenderer.SetPropertyBlock(groundProperties);
        transition = 1f;
    }

    private void UpdateGround()
    {
        if (groundRenderer == null || gameController == null || !gameController.IsPlaying)
        {
            return;
        }

        if (followTarget != null)
        {
            float step = Mathf.Max(1f, groundFollowStep);
            float z = Mathf.Round(followTarget.position.z / step) * step;
            Vector3 center = groundBasePosition + Vector3.forward * z;
            if (groundRenderer.transform.position != center)
            {
                groundRenderer.transform.position = center;
            }
        }

        int biome = Settings.Ground == 0
            ? Mathf.Abs(gameController.CurrentScore / Mathf.Max(1, scorePerBiome)) % biomes.Length
            : Settings.Ground - 1;
        if (biome != currentBiomeIndex)
        {
            previousWeights = weights;
            currentBiomeIndex = biome;
            transition = 0f;
            lastStorm = -1f;
        }

        if (transition < 1f)
        {
            transition = Mathf.Min(1f, transition + Time.deltaTime / 2f);
            Vector4 target = Vector4.zero;
            target[currentBiomeIndex] = 1f;
            weights = Vector4.Lerp(previousWeights, target, Mathf.SmoothStep(0f, 1f, transition));
        }

        groundProperties.SetVector(BiomeWeights, weights);
        Vector2 outskirts = gameController.Region switch
        {
            FlightRegion.Countryside => Vector2.right,
            FlightRegion.Mountains => Vector2.up,
            _ => Vector2.zero
        };
        landscape = Vector2.MoveTowards(landscape, outskirts, Time.deltaTime * 0.65f);
        groundProperties.SetVector(Landscape, landscape);
        groundProperties.SetFloat(GroundTravel, city != null ? city.TravelDistance : 0f);
        groundRenderer.SetPropertyBlock(groundProperties);
    }

    private readonly struct GroundBiome
    {
        public readonly Color skyColor;
        public readonly Color fogColor;

        public GroundBiome(Color skyColor, Color fogColor)
        {
            this.skyColor = skyColor;
            this.fogColor = fogColor;
        }
    }
}
