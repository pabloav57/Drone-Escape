using System.Collections.Generic;
using UnityEngine;

/// <summary>Saca los drones por oleadas, los mueve, puntúa los esquivados y los reutiliza.</summary>
public class ObstacleSpawner : MonoBehaviour
{
    private const float ScoreClearance = 8f;
    private const float RecycleDistance = 18f;
    private const int MaxWaveSize = 3;
    private const float WaveStagger = 0.55f;
    private const float WavePauseScale = 0.65f;
    private const float FirstDroneDistance = 90f;

    [Header("Referencias")]
    [Tooltip("Drones que pueden aparecer. Se elige uno al azar.")]
    [SerializeField] private GameObject[] obstaclePrefabs;

    [Tooltip("Dron del jugador.")]
    [SerializeField] private Transform drone;

    [Tooltip("Partida a la que se suman los puntos. Si está vacío, se busca al empezar.")]
    [SerializeField] private GameController gameController;

    [Header("Aparición")]
    [Tooltip("Segundos entre oleadas al empezar, antes de aplicar dificultad y modo.")]
    [Min(0.01f)]
    [SerializeField] private float baseSpawnInterval = 3.2f;

    [Tooltip("Segundos entre oleadas al final de la rampa de dificultad.")]
    [Min(0.01f)]
    [SerializeField] private float minSpawnInterval = 1.5f;

    [Tooltip("Distancia mínima a la que aparece un dron.")]
    [Min(0f)]
    [SerializeField] private float obstacleDistance = 64f;

    [Tooltip("Distancia a la que aparecen los drones, lo bastante lejos para que los tape la niebla.")]
    [SerializeField, Min(60f)] private float spawnDistance = 180f;

    [Tooltip("Desviación máxima, a los lados y en altura, respecto a la posición del jugador.")]
    [SerializeField] private Vector2 spawnSpread = new Vector2(4.5f, 1.5f);

    [Header("Velocidad y dificultad")]
    [Tooltip("Velocidad de los drones al empezar.")]
    [Min(0f)]
    [SerializeField] private float baseObstacleSpeed = 15f;

    [Tooltip("Velocidad de los drones al final de la rampa.")]
    [Min(0f)]
    [SerializeField] private float maxObstacleSpeed = 27f;

    [Tooltip("Segundos hasta alcanzar la dificultad máxima.")]
    [Min(1f)]
    [SerializeField] private float difficultyRampDuration = 90f;

    [Tooltip("Drones creados al empezar para reutilizarlos.")]
    [Min(0)]
    [SerializeField] private int poolSize = 18;

    private readonly Queue<ObstacleMovement> pool = new Queue<ObstacleMovement>();
    private readonly List<ObstacleMovement> activeObstacles = new List<ObstacleMovement>();
    private FlightMode mode;
    private DroneController pilot;
    private float elapsedTime;
    private float spawnTimer;
    private float runwayCenterX;
    private int waveRemaining;
    private PursuitDirector pursuit;

    /// <summary>Aplica dificultad y modo, prepara los drones y saca los primeros.</summary>
    void Start()
    {
        if (drone == null || obstaclePrefabs == null || obstaclePrefabs.Length == 0)
        {
            enabled = false;
            return;
        }

        if (gameController == null)
        {
            gameController = FindAnyObjectByType<GameController>();
        }

        pilot = drone.GetComponent<DroneController>();
        mode = RunSettings.Mode;
        if (mode != FlightMode.Tutorial)
        {
            ConfigureDifficulty();
        }

        if (!TryGetComponent(out pursuit))
        {
            pursuit = gameObject.AddComponent<PursuitDirector>();
        }

        pursuit.Initialize(drone, gameController, mode,
            () => Mathf.Lerp(baseObstacleSpeed, maxObstacleSpeed, elapsedTime / 100f));

        for (int i = 0; i < poolSize; i++)
        {
            pool.Enqueue(CreateObstacle());
        }

        runwayCenterX = Mathf.Clamp(drone.position.x, -2f, 2f);
        if (mode == FlightMode.Tutorial)
        {
            SpawnTutorialCourse();
        }
        else
        {
            SpawnAtPlayer(0f, FirstDroneDistance);
        }
    }

    /// <summary>Coloca los drones fijos del tutorial.</summary>
    private void SpawnTutorialCourse()
    {
        float closingSpeed = baseObstacleSpeed + (pilot != null ? pilot.ForwardSpeed : 8f);
        foreach (Vector3 position in TutorialCourse.Positions(drone.position, runwayCenterX, closingSpeed))
        {
            SpawnObstacle(position, 0f);
        }
    }

    /// <summary>Mueve los drones y saca las oleadas nuevas.</summary>
    void FixedUpdate()
    {
        if (drone == null || (gameController != null && !gameController.IsPlaying))
        {
            return;
        }

        float step = Time.fixedDeltaTime;
        elapsedTime += step;
        float ramp = mode == FlightMode.Tutorial ? 0f : Mathf.Clamp01(elapsedTime / Mathf.Max(1f, difficultyRampDuration));
        float speed = Mathf.Lerp(baseObstacleSpeed, maxObstacleSpeed, ramp);
        AdvanceObstacles(speed * step, step);

        if (mode == FlightMode.Tutorial || pursuit.HoldsRegularDrones)
        {
            waveRemaining = 0;
            return;
        }

        // Leave time for the last regular drone to pass before the next pursuer arrives.
        if (pursuit.IsClearing)
        {
            return;
        }

        spawnTimer += step;
        if (waveRemaining > 0)
        {
            if (spawnTimer >= WaveStagger)
            {
                SpawnAtPlayer(ramp, spawnDistance);
                waveRemaining--;
                spawnTimer = 0f;
            }
        }
        else if (spawnTimer >= Mathf.Lerp(baseSpawnInterval, minSpawnInterval, ramp) * WavePauseScale)
        {
            SpawnAtPlayer(ramp, spawnDistance);
            waveRemaining = WaveSize(ramp) - 1;
            spawnTimer = 0f;
        }
    }

    /// <summary>Ajusta velocidad e intervalos según la dificultad y el modo.</summary>
    private void ConfigureDifficulty()
    {
        DifficultySettings settings = DifficultySettings.Current;
        float difficulty = settings.GetLevel(RunSettings.Difficulty).drones;
        float modeSpeed = settings.GetMode(mode).droneSpeed;
        float modeInterval = settings.GetMode(mode).droneInterval;
        baseObstacleSpeed *= difficulty * modeSpeed;
        maxObstacleSpeed = Mathf.Max(baseObstacleSpeed, maxObstacleSpeed * difficulty * modeSpeed);
        baseSpawnInterval *= modeInterval / difficulty;
        minSpawnInterval *= modeInterval / difficulty;
    }

    /// <summary>Drones por oleada: uno al principio y después grupos de dos y tres.</summary>
    private int WaveSize(float ramp)
    {
        int size = ramp < 0.25f ? 1 : ramp < 0.6f ? 2 : MaxWaveSize;
        return Mathf.Min(size, DifficultySettings.Current.GetMode(mode).maxWaveSize);
    }

    /// <summary>Saca un dron cerca de la posición del jugador, no siempre de frente, para que quedarse quieto no sea seguro.</summary>
    private void SpawnAtPlayer(float ramp, float distance)
    {
        // El jugador puede activar el turbo después de generar el dron.
        float closingSpeed = maxObstacleSpeed + (pilot != null ? pilot.MaxForwardSpeed : 8f);
        float minHeight = pilot != null ? pilot.MinHeight : 1.5f;
        float maxHeight = pilot != null ? pilot.MaxHeight : 18f;
        float x = drone.position.x + Random.Range(-spawnSpread.x, spawnSpread.x);
        float y = Mathf.Clamp(drone.position.y + Random.Range(-spawnSpread.y, spawnSpread.y), minHeight, maxHeight);
        float z = drone.position.z + Mathf.Max(distance, obstacleDistance, closingSpeed * 1.65f);
        SpawnObstacle(new Vector3(x, y, z), Mathf.Lerp(0.3f, 1f, ramp));
    }

    /// <summary>Crea un dron desactivado.</summary>
    private ObstacleMovement CreateObstacle()
    {
        GameObject instance = Instantiate(obstaclePrefabs[Random.Range(0, obstaclePrefabs.Length)]);
        instance.SetActive(false);
        return instance.TryGetComponent(out ObstacleMovement obstacle) ? obstacle : instance.AddComponent<ObstacleMovement>();
    }

    /// <summary>Coloca un dron reutilizado o nuevo.</summary>
    private void SpawnObstacle(Vector3 position, float sway)
    {
        ObstacleMovement obstacle = pool.Count > 0 ? pool.Dequeue() : CreateObstacle();
        obstacle.Place(position, sway);
        activeObstacles.Add(obstacle);
    }

    /// <summary>Acerca los drones, suma los esquivados y retira los que quedan atrás.</summary>
    private void AdvanceObstacles(float distance, float step)
    {
        int points = 0;
        float droneZ = drone.position.z;
        for (int i = activeObstacles.Count - 1; i >= 0; i--)
        {
            ObstacleMovement obstacle = activeObstacles[i];
            float distanceBehind = droneZ - obstacle.Z;
            if (distanceBehind > ScoreClearance)
            {
                points += obstacle.TakeScore();
            }

            if (distanceBehind > RecycleDistance)
            {
                obstacle.gameObject.SetActive(false);
                pool.Enqueue(obstacle);
                activeObstacles.RemoveAt(i);
            }
            else
            {
                obstacle.Advance(distance, step);
            }
        }

        if (points > 0)
        {
            gameController?.AddObstaclePoint(points);
        }
    }
}
