using UnityEngine;

/// <summary>Cielo, niebla, luz del sol y suelo de las escenas.</summary>
public class EnvironmentStyler : MonoBehaviour
{
    [Tooltip("Color del cielo si no hay material de cielo.")]
    [SerializeField] private Color skyColor = new Color(0.45f, 0.58f, 0.72f, 1f);
    [Tooltip("Color de la niebla.")]
    [SerializeField] private Color fogColor = new Color(0.56f, 0.62f, 0.64f, 1f);
    [Tooltip("Densidad de la niebla. Más valor, se ve menos lejos.")]
    [SerializeField] private float fogDensity = 0.008f;
    [Tooltip("Color del sol.")]
    [SerializeField] private Color sunlightColor = new Color(1f, 0.89f, 0.72f, 1f);
    [Tooltip("Intensidad del sol.")]
    [SerializeField] private float sunlightIntensity = 1.45f;
    [Tooltip("Cada cuántas unidades el suelo avanza con el dron.")]
    [SerializeField] private float groundFollowStep = 180f;
    [Tooltip("Puntos para cambiar de pista cuando el suelo es «Por puntos».")]
    [SerializeField] private int scorePerBiome = 80;

    private static readonly int SkyTime = Shader.PropertyToID("_SkyTime");
    private static readonly int Storm = Shader.PropertyToID("_Storm");
    private static readonly int CycleSeconds = Shader.PropertyToID("_CycleSeconds");
    private static readonly int Lightning = Shader.PropertyToID("_Lightning");
    /// <summary>Ajustes de imagen.</summary>
    internal DisplaySettings Display { get; private set; }
    /// <summary>Elecciones de cielo y suelo.</summary>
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

    /// <summary>Puntos que hacen falta para cambiar de pista.</summary>
    public int ScorePerBiome => scorePerBiome;

    /// <summary>Carga los ajustes guardados.</summary>
    void Awake()
    {
        Settings = new SkySettings();
        Display = new DisplaySettings();
    }

    /// <summary>Aplica la atmósfera, la cámara, el suelo y el cielo.</summary>
    void Start()
    {
        ApplyAtmosphere();
        StyleCamera();
        gameController = FindAnyObjectByType<GameController>();
        StyleGround();
        ApplySky(gameController == null ? Settings.Menu : Settings.Game);
    }

    /// <summary>Actualiza el suelo y el tiempo atmosférico.</summary>
    void LateUpdate()
    {
        UpdateGround();
        if (mode == SkyMode.Dynamic && (gameController == null || gameController.IsPlaying))
        {
            UpdateWeather(Time.deltaTime);
        }
    }

    /// <summary>Configura la niebla y la luz ambiental.</summary>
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

    /// <summary>Prepara la cámara y la copia del material del cielo.</summary>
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

    /// <summary>Aplica un tipo de cielo.</summary>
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

    /// <summary>Configura el color y la dirección del sol.</summary>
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

    /// <summary>Avanza el ciclo del cielo dinámico.</summary>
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

    /// <summary>Aplica la intensidad de la tormenta.</summary>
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

    /// <summary>Restaura el cielo original y destruye la copia.</summary>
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

    /// <summary>Localiza el suelo y prepara sus propiedades.</summary>
    private void StyleGround()
    {
        GameObject ground = GameObject.Find("Terrain");
        if (ground == null || !ground.TryGetComponent(out groundRenderer))
        {
            return;
        }

        groundBasePosition = ground.transform.position;
        city = FindAnyObjectByType<BuildingSpawner>();
        followTarget = gameController != null ? gameController.Drone : null;
        groundProperties = new MaterialPropertyBlock();
        PreviewGround();
    }

    /// <summary>Muestra al momento el suelo elegido.</summary>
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

    /// <summary>Sigue al dron y mezcla las pistas y el paisaje.</summary>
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

    /// <summary>Colores de cielo y niebla de una pista.</summary>
    private readonly struct GroundBiome
    {
        public readonly Color skyColor;
        public readonly Color fogColor;

        /// <summary>Guarda los dos colores.</summary>
        public GroundBiome(Color skyColor, Color fogColor)
        {
            this.skyColor = skyColor;
            this.fogColor = fogColor;
        }
    }
}
