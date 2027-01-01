using System.Collections.Generic;
using UnityEngine;

/// <summary>Genera los obstáculos laterales (edificios, árboles o montañas) por delante del dron y los reutiliza.</summary>
public class BuildingSpawner : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Cubo base de cada obstáculo lateral.")]
    [SerializeField] private GameObject buildingPrefab;
    [Tooltip("Dron del jugador.")]
    [SerializeField] private Transform drone;
    [Header("Distancias")]
    [Tooltip("Distancia por delante del dron hasta la que se construye la ciudad. La niebla oculta lo que aparece tan lejos.")]
    [Min(0f)]
    [SerializeField] private float visibleDistance = 260f;
    [Tooltip("Cuánto debe quedar por detrás del dron un edificio, y también su sombra, para retirarlo. La cámara va a unas 7 unidades.")]
    [Min(0f)]
    [SerializeField] private float removeBehindDistance = 10f;
    [Tooltip("Distancia por delante del dron a la que empiezan los primeros edificios.")]
    [Min(0f)]
    [SerializeField] private float firstBuildingDistance = 20f;
    [Tooltip("Hueco medio entre dos edificios del mismo lado al empezar la partida.")]
    [Min(0f)]
    [SerializeField] private float startGap = 20f;
    [Tooltip("Hueco medio al alcanzar la dificultad máxima.")]
    [Min(0f)]
    [SerializeField] private float minGap = 8f;
    [Header("Velocidad")]
    [Tooltip("Velocidad a la que se acercan al empezar, antes de dificultad y modo.")]
    [Min(0f)]
    [SerializeField] private float buildingSpeed = 5f;
    [Tooltip("Velocidad al alcanzar la dificultad máxima.")]
    [Min(0f)]
    [SerializeField] private float maxBuildingSpeed = 12f;
    [Header("Tamaño y paso central")]
    [Tooltip("Altura mínima de un edificio.")]
    [Min(1f)]
    [SerializeField] private float minHeight = 10f;
    [Tooltip("Altura máxima de un edificio.")]
    [Min(1f)]
    [SerializeField] private float maxHeight = 30f;
    [Tooltip("Ancho mínimo.")]
    [Min(1f)]
    [SerializeField] private float minWidth = 5f;
    [Tooltip("Ancho máximo.")]
    [Min(1f)]
    [SerializeField] private float maxWidth = 15f;
    [Tooltip("Anchura total de la franja donde salen edificios.")]
    [Min(0f)]
    [SerializeField] private float areaWidth = 50f;
    [Tooltip("Paso central libre de edificios.")]
    [Min(0f)]
    [SerializeField] private float centralSafeWidth = 24f;
    [Tooltip("Margen extra entre el paso central y cada edificio.")]
    [Min(0f)]
    [SerializeField] private float safeLaneMargin = 8f;
    [Header("Dificultad y reserva")]
    [Tooltip("Segundos hasta la dificultad máxima.")]
    [Min(1f)]
    [SerializeField] private float difficultyRampDuration = 120f;
    [Tooltip("Edificios creados al empezar.")]
    [Min(0)]
    [SerializeField] private int poolSize = 10;
    [Header("Fachadas")]
    [Tooltip("Márcalo para pintar fachadas con ventanas.")]
    [SerializeField] private bool stylizeBuildings = true;
    [Tooltip("Colores de las fachadas.")]
    [SerializeField] private Color[] buildingPalette =
    {
        new Color(0.28f, 0.36f, 0.44f, 1f),
        new Color(0.38f, 0.43f, 0.48f, 1f),
        new Color(0.30f, 0.39f, 0.48f, 1f),
        new Color(0.44f, 0.40f, 0.36f, 1f)
    };
    [Tooltip("Color de las ventanas encendidas frías.")]
    [SerializeField] private Color windowColor = new Color(0.82f, 0.92f, 1f, 1f);
    [Tooltip("Color de las ventanas encendidas cálidas.")]
    [SerializeField] private Color warmWindowColor = new Color(1f, 0.78f, 0.45f, 1f);

    /// <summary>Metros que han avanzado los obstáculos.</summary>
    public float TravelDistance { get; private set; }

    private GameController gameController;
    private FlightRegion region;
    private FlightScenery scenery;

    private float elapsedTime;
    private readonly Queue<GameObject> buildingPool = new Queue<GameObject>();
    private readonly List<GameObject> activeBuildings = new List<GameObject>();
    private float currentGap;
    private float gapMultiplier = 1f;
    private readonly Transform[] lastBuilding = new Transform[2]; // Izquierda y derecha
    private float currentBuildingSpeed;
    private FlightMode selectedGameMode;
    private BuildingFacades facades;

    /// <summary>Aplica dificultad y modo, prepara los edificios y llena la ciudad.</summary>
    void Start()
    {
        selectedGameMode = RunSettings.Mode;
        if (selectedGameMode == FlightMode.Tutorial)
        {
            enabled = false;
            return;
        }

        gameController = FindAnyObjectByType<GameController>();
        SetDifficulty(RunSettings.Difficulty);
        ApplyGameModeTuning();
        currentGap = startGap * gapMultiplier;
        currentBuildingSpeed = buildingSpeed;
        CreateFacades();
        InitializeBuildingPool();
        FillCity();
    }

    /// <summary>Acelera con el tiempo, mueve los edificios y repone los que faltan.</summary>
    void Update()
    {
        if (drone == null || buildingPrefab == null || Time.timeScale == 0f)
        {
            return;
        }

        elapsedTime += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsedTime / difficultyRampDuration);
        currentGap = Mathf.Lerp(startGap, minGap, progress) * gapMultiplier;
        currentBuildingSpeed = Mathf.Lerp(buildingSpeed, maxBuildingSpeed, progress);

        MoveBuildings();
        FillCity();
    }

    /// <summary>Al cambiar de zona, transforma los obstáculos que aún están lejos.</summary>
    void LateUpdate()
    {
        if (gameController == null || drone == null || buildingPrefab == null || gameController.Region == region)
        {
            return;
        }

        region = gameController.Region;
        scenery ??= new FlightScenery(buildingPrefab);
        // No sustituir un obstáculo junto al jugador. La zona anterior se queda atrás al volar.
        foreach (GameObject item in activeBuildings)
        {
            Vector3 scale = item.transform.localScale;
            if (item.transform.position.z - 0.5f * scale.z > drone.position.z + firstBuildingDistance)
            {
                StyleObstacle(item, Mathf.Clamp(scale.y, minHeight, maxHeight), scale.x);
            }
        }
    }

    /// <summary>Libera la geometría del escenario.</summary>
    private void OnDestroy()
    {
        scenery?.Dispose();
    }

    /// <summary>Ajusta huecos, velocidad y paso central según la dificultad.</summary>
    void SetDifficulty(int difficultyIndex)
    {
        float difficultyMultiplier = DifficultySettings.Current.GetLevel(difficultyIndex).buildings;

        gapMultiplier = 1f / difficultyMultiplier;
        buildingSpeed *= difficultyMultiplier;
        maxBuildingSpeed *= difficultyMultiplier;
        centralSafeWidth = Mathf.Max(DifficultySettings.Current.MinSafeWidth, centralSafeWidth / difficultyMultiplier);
    }

    /// <summary>Ajusta los mismos valores según el modo.</summary>
    void ApplyGameModeTuning()
    {
        DifficultySettings.Mode tuning = DifficultySettings.Current.GetMode(selectedGameMode);
        gapMultiplier *= tuning.buildingGap;
        buildingSpeed *= tuning.buildingSpeed;
        maxBuildingSpeed *= tuning.buildingMaxSpeed;
        centralSafeWidth = Mathf.Max(tuning.minSafeWidth, centralSafeWidth * tuning.safeWidth);
    }

    /// <summary>Crea los edificios que se reutilizarán.</summary>
    void InitializeBuildingPool()
    {
        for (int i = 0; i < poolSize; i++)
        {
            GameObject building = Instantiate(buildingPrefab);
            building.SetActive(false);
            buildingPool.Enqueue(building);
        }
    }

    /// <summary>Añade edificios de uno en uno, detrás del último de cada lado, así que nunca se solapan.</summary>
    void FillCity()
    {
        if (drone == null || buildingPrefab == null)
        {
            return;
        }

        for (int side = 0; side < lastBuilding.Length; side++)
        {
            while (true)
            {
                Transform last = lastBuilding[side];
                float previousEdge = last != null
                    ? last.position.z + (last.localScale.z * 0.5f)
                    : drone.position.z + firstBuildingDistance;

                if (previousEdge >= drone.position.z + visibleDistance)
                {
                    break;
                }

                SpawnBuildingAfter(side, previousEdge);
            }
        }
    }

    /// <summary>Saca un edificio de un lado a partir de un borde.</summary>
    void SpawnBuildingAfter(int side, float previousEdge)
    {
        GameObject building = buildingPool.Count > 0 ? buildingPool.Dequeue() : Instantiate(buildingPrefab);
        building.SetActive(true);

        float width = Random.Range(minWidth, maxWidth);
        float gap = Mathf.Max(0f, currentGap) * Random.Range(0.6f, 1.4f);
        float zPosition = previousEdge + gap + (width * 0.5f);
        SpawnSingleBuilding(building, GetSpawnX(width, side), zPosition, width);
        lastBuilding[side] = building.transform;
    }

    /// <summary>Coloca un edificio con altura al azar y su colisionador.</summary>
    void SpawnSingleBuilding(GameObject building, float xPosition, float zPosition, float width)
    {
        float height = Random.Range(minHeight, maxHeight);

        Vector3 spawnPosition = new Vector3(xPosition, height / 2f, zPosition);
        building.transform.position = spawnPosition;
        building.transform.localScale = new Vector3(width, height, width);

        if (!building.TryGetComponent(out BoxCollider collider))
        {
            collider = building.AddComponent<BoxCollider>();
        }

        collider.size = Vector3.one;
        collider.center = Vector3.zero;
        collider.isTrigger = false;
        StyleObstacle(building, height, width);

        if (!activeBuildings.Contains(building))
        {
            activeBuildings.Add(building);
        }
    }

    /// <summary>Aplica el aspecto de la zona actual.</summary>
    private void StyleObstacle(GameObject item, float height, float width)
    {
        scenery?.Apply(item, region, width, height);
        if (region == FlightRegion.City)
        {
            facades?.Apply(item, height, width);
        }
    }

    /// <summary>Acerca los edificios y retira los que ya no se ven.</summary>
    void MoveBuildings()
    {
        float advance = currentBuildingSpeed * Time.deltaTime;
        TravelDistance += advance;
        float shadowPerMeter = GetForwardShadowPerMeter();

        for (int i = activeBuildings.Count - 1; i >= 0; i--)
        {
            GameObject building = activeBuildings[i];
            building.transform.Translate(Vector3.back * advance, Space.World);

            // La luz proyecta la sombra hacia delante: no se retira mientras pueda seguir en pantalla.
            Vector3 scale = building.transform.localScale;
            float farEdge = building.transform.position.z + (scale.z * 0.5f) + (scale.y * shadowPerMeter);

            if (farEdge < drone.position.z - removeBehindDistance)
            {
                activeBuildings.RemoveAt(i);
                ReturnBuildingToPool(building);
            }
        }
    }

    /// <summary>Cuánto avanza la sombra hacia delante por cada unidad de altura, según la luz principal.</summary>
    private float GetForwardShadowPerMeter()
    {
        Light sun = RenderSettings.sun;
        if (sun == null)
        {
            return 1.5f;
        }

        Vector3 direction = sun.transform.forward;
        return direction.y < -0.1f ? Mathf.Max(0f, direction.z / -direction.y) : 1.5f;
    }

    /// <summary>Desactiva un edificio y lo guarda.</summary>
    void ReturnBuildingToPool(GameObject building)
    {
        building.SetActive(false);
        buildingPool.Enqueue(building);
    }

    /// <summary>Posición lateral al azar que respeta el paso central.</summary>
    float GetSpawnX(float buildingWidth, int side)
    {
        float halfWidth = areaWidth * 0.5f;
        float halfSafeWidth = (centralSafeWidth * 0.5f) + (buildingWidth * 0.5f) + safeLaneMargin;
        halfSafeWidth = Mathf.Min(halfSafeWidth, halfWidth - 1f);

        float distanceFromCenter = Random.Range(halfSafeWidth, halfWidth);
        return side == 0 ? -distanceFromCenter : distanceFromCenter;
    }

    /// <summary>Prepara las fachadas, si están activadas y hay colores.</summary>
    private void CreateFacades()
    {
        if (stylizeBuildings && buildingPalette != null && buildingPalette.Length > 0)
        {
            facades = new BuildingFacades(buildingPalette, windowColor, warmWindowColor);
        }
    }
}
