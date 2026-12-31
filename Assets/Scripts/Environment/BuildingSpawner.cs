using System.Collections.Generic;
using UnityEngine;

public class BuildingSpawner : MonoBehaviour
{
    public GameObject buildingPrefab;
    public Transform drone;
    [Tooltip("Distancia por delante del dron hasta la que se construye la ciudad. La niebla oculta lo que aparece tan lejos.")]
    public float visibleDistance = 260f;
    [Tooltip("Cuánto debe quedar por detrás del dron un edificio, y también su sombra, para retirarlo. La cámara va a unas 7 unidades.")]
    public float removeBehindDistance = 10f;
    [Tooltip("Distancia por delante del dron a la que empiezan los primeros edificios.")]
    public float firstBuildingDistance = 20f;
    [Tooltip("Hueco medio entre dos edificios del mismo lado al empezar la partida.")]
    public float startGap = 20f;
    [Tooltip("Hueco medio al alcanzar la dificultad máxima.")]
    public float minGap = 8f;
    public float buildingSpeed = 5f;
    public float maxBuildingSpeed = 12f;
    public float minHeight = 10f;
    public float maxHeight = 30f;
    public float minWidth = 5f;
    public float maxWidth = 15f;
    public float areaWidth = 50f;
    public float centralSafeWidth = 24f;
    public float safeLaneMargin = 8f;
    public float difficultyRampDuration = 120f;
    public int poolSize = 10;
    public bool stylizeBuildings = true;
    public Color[] buildingPalette =
    {
        new Color(0.28f, 0.36f, 0.44f, 1f),
        new Color(0.38f, 0.43f, 0.48f, 1f),
        new Color(0.30f, 0.39f, 0.48f, 1f),
        new Color(0.44f, 0.40f, 0.36f, 1f)
    };
    public Color windowColor = new Color(0.82f, 0.92f, 1f, 1f);
    public Color warmWindowColor = new Color(1f, 0.78f, 0.45f, 1f);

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
    private float difficultyMultiplier = 1f;
    private FlightMode selectedGameMode;
    private Material[] buildingMaterials;
    private MaterialPropertyBlock facadeProperties;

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
        CreateBuildingMaterials();
        InitializeBuildingPool();
        FillCity();
    }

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

    private void OnDestroy()
    {
        scenery?.Dispose();
    }

    void SetDifficulty(int difficultyIndex)
    {
        switch (difficultyIndex)
        {
            case 0:
                difficultyMultiplier = 0.85f;
                break;
            case 1:
                difficultyMultiplier = 1f;
                break;
            case 2:
                difficultyMultiplier = 1.15f;
                break;
            case 3:
                difficultyMultiplier = 1.3f;
                break;
        }

        gapMultiplier = 1f / difficultyMultiplier;
        buildingSpeed *= difficultyMultiplier;
        maxBuildingSpeed *= difficultyMultiplier;
        centralSafeWidth = Mathf.Max(24f, centralSafeWidth / difficultyMultiplier);
    }

    void ApplyGameModeTuning()
    {
        switch (selectedGameMode)
        {
            case FlightMode.Zen:
                gapMultiplier *= 1.35f;
                buildingSpeed *= 0.8f;
                maxBuildingSpeed *= 0.85f;
                centralSafeWidth *= 1.35f;
                break;
            case FlightMode.Rush:
                gapMultiplier *= 0.85f;
                buildingSpeed *= 1.15f;
                maxBuildingSpeed *= 1.2f;
                centralSafeWidth = Mathf.Max(22f, centralSafeWidth * 0.9f);
                break;
            case FlightMode.Pursuit:
                gapMultiplier *= 1.1f;
                buildingSpeed *= 1.05f;
                maxBuildingSpeed *= 1.1f;
                centralSafeWidth = Mathf.Max(26f, centralSafeWidth * 1.15f);
                break;
        }
    }

    void InitializeBuildingPool()
    {
        for (int i = 0; i < poolSize; i++)
        {
            GameObject building = Instantiate(buildingPrefab);
            building.SetActive(false);
            buildingPool.Enqueue(building);
        }
    }

    // Añade edificios de uno en uno, detrás del último de cada lado, así que nunca se solapan.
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

    private void StyleObstacle(GameObject item, float height, float width)
    {
        scenery?.Apply(item, region, width, height);
        if (region == FlightRegion.City)
        {
            ApplyBuildingStyle(item, height, width);
        }
    }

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

    // Cuánto avanza la sombra hacia delante por cada unidad de altura, según la luz principal.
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

    void ReturnBuildingToPool(GameObject building)
    {
        building.SetActive(false);
        buildingPool.Enqueue(building);
    }

    float GetSpawnX(float buildingWidth, int side)
    {
        float halfWidth = areaWidth * 0.5f;
        float halfSafeWidth = (centralSafeWidth * 0.5f) + (buildingWidth * 0.5f) + safeLaneMargin;
        halfSafeWidth = Mathf.Min(halfSafeWidth, halfWidth - 1f);

        float distanceFromCenter = Random.Range(halfSafeWidth, halfWidth);
        return side == 0 ? -distanceFromCenter : distanceFromCenter;
    }

    private void CreateBuildingMaterials()
    {
        if (!stylizeBuildings || buildingPalette == null || buildingPalette.Length == 0)
        {
            return;
        }

        buildingMaterials = new Material[buildingPalette.Length];
        Shader shader = FindLitShader();

        for (int i = 0; i < buildingPalette.Length; i++)
        {
            Material material = new Material(shader);
            material.name = "Runtime_Building_Facade_" + i;
            material.color = buildingPalette[i];
            material.mainTexture = CreateFacadeTexture(buildingPalette[i], i);
            material.mainTextureScale = new Vector2(1f, 2f);
            buildingMaterials[i] = material;
        }
    }

    private void ApplyBuildingStyle(GameObject building, float height, float width)
    {
        if (!stylizeBuildings)
        {
            return;
        }

        Renderer renderer = building.GetComponentInChildren<Renderer>();
        if (renderer == null)
        {
            return;
        }

        if (buildingMaterials == null || buildingMaterials.Length == 0)
        {
            CreateBuildingMaterials();
        }

        if (buildingMaterials != null && buildingMaterials.Length > 0)
        {
            int materialIndex = Mathf.Abs(Mathf.RoundToInt((building.transform.position.x * 3f) + (building.transform.position.z * 0.1f))) % buildingMaterials.Length;
            renderer.sharedMaterial = buildingMaterials[materialIndex];

            // La escala de la textura va por edificio sin clonar el material (renderer.material crea una copia cada vez).
            Vector4 textureScale = new Vector4(Mathf.Max(1f, width * 0.12f), Mathf.Max(1f, height * 0.18f), 0f, 0f);
            facadeProperties ??= new MaterialPropertyBlock();
            facadeProperties.SetVector("_BaseMap_ST", textureScale); // URP
            facadeProperties.SetVector("_MainTex_ST", textureScale); // Shader Standard
            renderer.SetPropertyBlock(facadeProperties);
        }
    }

    private Texture2D CreateFacadeTexture(Color baseColor, int seed)
    {
        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Point;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool frame = x % 16 == 0 || y % 18 == 0;
                bool window = x % 16 > 4 && x % 16 < 12 && y % 18 > 5 && y % 18 < 13;
                float facadeNoise = Mathf.PerlinNoise((x + seed * 17) * 0.06f, (y + seed * 31) * 0.06f) * 0.12f;
                Color color = Color.Lerp(baseColor * 0.85f, baseColor * 1.15f, facadeNoise);

                if (frame)
                {
                    color = Color.Lerp(color, Color.black, 0.18f);
                }
                else if (window)
                {
                    bool warm = ((x / 16) + (y / 18) + seed) % 5 == 0;
                    bool lit = ((x / 16) * 7 + (y / 18) * 3 + seed) % 4 != 0;
                    color = lit ? Color.Lerp(color, warm ? warmWindowColor : windowColor, 0.72f) : Color.Lerp(color, Color.black, 0.25f);
                }

                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply();
        return texture;
    }

    private Shader FindLitShader()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader != null)
        {
            return shader;
        }

        shader = Shader.Find("Standard");
        return shader != null ? shader : Shader.Find("Sprites/Default");
    }
}
