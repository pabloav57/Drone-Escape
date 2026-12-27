using System.Collections.Generic;
using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    private const int LaneCount = 3;
    private const float LaneSpacing = 8f;
    private const float ScoreClearance = 8f;
    private const float RecycleDistance = 18f;

    public GameObject[] obstaclePrefabs;
    public GameObject erraticDronePrefab;
    public Transform drone;
    public GameController gameController;
    public float baseSpawnInterval = 3.2f;
    public float minSpawnInterval = 1.5f;
    public float obstacleDistance = 64f;
    public float baseObstacleSpeed = 15f;
    public float maxObstacleSpeed = 27f;
    public float difficultyRampDuration = 90f;
    public int poolSize = 18;
    [SerializeField, Min(0.5f)] private float pursuitWarningSeconds = 2.5f;
    [SerializeField, Min(1f)] private float pursuitSeconds = 8f;
    [SerializeField, Min(1f)] private float respiteSeconds = 5f;

    private readonly Queue<ObstacleMovement> pool = new Queue<ObstacleMovement>();
    private readonly List<ObstacleMovement> activeObstacles = new List<ObstacleMovement>();
    private FlightMode mode;
    private DroneController pilot;
    private float elapsedTime;
    private float spawnTimer;
    private float lastRowZ = float.NegativeInfinity;
    private float runwayCenterX;
    private int safeLane = 1;
    private int pendingSafeLane = -1;
    private PursuitPhase pursuitPhase;
    private float phaseRemaining;
    private Vector2 warnedPosition;
    private ErraticDroneMovement pursuer;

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

        foreach (ErraticDroneMovement placedPursuer in FindObjectsByType<ErraticDroneMovement>(FindObjectsInactive.Include))
        {
            Destroy(placedPursuer.gameObject);
        }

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
            TrySpawnRandomRow(0f);
        }

        phaseRemaining = 8f;
    }

    private void SpawnTutorialCourse()
    {
        float introY = drone.position.y;
        float closingSpeed = baseObstacleSpeed + (pilot != null ? pilot.forwardSpeed : 8f);
        SpawnObstacle(new Vector3(runwayCenterX, introY, drone.position.z + closingSpeed * 3.6f), 0f);
        lastRowZ = drone.position.z + closingSpeed * 8.6f;
        for (int lane = 0; lane < LaneCount; lane++)
        {
            SpawnObstacle(new Vector3(LaneX(lane), introY, lastRowZ), 0f);
        }
    }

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
        lastRowZ -= speed * step;
        AdvanceObstacles(speed * step, step);

        if (mode == FlightMode.Tutorial || pursuitPhase == PursuitPhase.Warning || pursuitPhase == PursuitPhase.Active)
        {
            return;
        }

        // Leave time for the last regular row to pass before the next pursuer arrives.
        if (pursuitPhase == PursuitPhase.Respite && phaseRemaining < 3.5f)
        {
            return;
        }

        spawnTimer += step;
        if (spawnTimer >= Mathf.Lerp(baseSpawnInterval, minSpawnInterval, ramp) && TrySpawnRandomRow(ramp))
        {
            spawnTimer = 0f;
        }
    }

    private void ConfigureDifficulty()
    {
        float difficulty = 0.8f + RunSettings.Difficulty * 0.2f;
        float modeSpeed = 1f;
        float modeInterval = 1f;
        switch (mode)
        {
            case FlightMode.Zen:
                modeSpeed = 0.76f;
                modeInterval = 1.55f;
                break;
            case FlightMode.Rush:
                modeSpeed = 1.15f;
                modeInterval = 0.78f;
                break;
            case FlightMode.Pursuit:
                modeInterval = 1.1f;
                break;
        }

        baseObstacleSpeed *= difficulty * modeSpeed;
        maxObstacleSpeed = Mathf.Max(baseObstacleSpeed, maxObstacleSpeed * difficulty * modeSpeed);
        baseSpawnInterval *= modeInterval / difficulty;
        minSpawnInterval *= modeInterval / difficulty;
    }

    private bool TrySpawnRandomRow(float ramp)
    {
        // Keep a whole lane open and move the opening by at most one lane per row.
        if (pendingSafeLane < 0)
        {
            pendingSafeLane = Random.Range(Mathf.Max(0, safeLane - 1), Mathf.Min(LaneCount, safeLane + 2));
        }

        float lateralSpeed = pilot != null ? pilot.lateralSpeed : 8f;
        float crossingSeconds = pendingSafeLane == safeLane ? 0f : LaneSpacing / Mathf.Max(0.1f, lateralSpeed);
        // El jugador puede activar el turbo después de generar la fila.
        float closingSpeed = maxObstacleSpeed + (pilot != null ? pilot.MaxForwardSpeed : 8f);
        float rowGap = (crossingSeconds + 0.8f) * closingSpeed + 2f * ScoreClearance;
        float spawnZ = drone.position.z + Mathf.Max(obstacleDistance, closingSpeed * 1.65f);
        if (spawnZ < lastRowZ + rowGap)
        {
            return false;
        }

        lastRowZ = spawnZ;
        safeLane = pendingSafeLane;
        pendingSafeLane = -1;

        // Use the pilot's altitude and a second height in the two lanes outside the opening.
        float minHeight = pilot != null ? pilot.minHeight : 1.5f;
        float maxHeight = pilot != null ? pilot.maxHeight : 18f;
        float playerHeight = Mathf.Clamp(drone.position.y, minHeight, maxHeight);
        float secondHeight = playerHeight + (playerHeight < (minHeight + maxHeight) * 0.5f ? 5f : -5f);
        secondHeight = Mathf.Clamp(secondHeight, minHeight, maxHeight);
        int firstSlot = 2 * Random.Range(0, 2);
        int secondSlot = (firstSlot + Random.Range(1, 4)) % 4;
        float sway = Mathf.Lerp(0.3f, 1f, ramp);
        SpawnInSlot(firstSlot, playerHeight, secondHeight, sway);
        SpawnInSlot(secondSlot, playerHeight, secondHeight, sway);
        if (mode != FlightMode.Zen && ramp >= 0.4f)
        {
            for (int slot = 0; slot < 4; slot++)
            {
                if (slot != firstSlot && slot != secondSlot)
                {
                    SpawnInSlot(slot, playerHeight, secondHeight, sway);
                    break;
                }
            }
        }

        return true;
    }

    private void SpawnInSlot(int slot, float playerHeight, float secondHeight, float sway)
    {
        int lane = slot / 2;
        if (lane >= safeLane)
        {
            lane++;
        }

        float y = slot % 2 == 0 ? playerHeight : secondHeight;
        Vector3 position = new Vector3(LaneX(lane), y, lastRowZ);
        SpawnObstacle(position, sway);
    }

    private float LaneX(int lane)
    {
        return runwayCenterX + (lane - 1) * LaneSpacing;
    }

    private ObstacleMovement CreateObstacle()
    {
        GameObject instance = Instantiate(obstaclePrefabs[Random.Range(0, obstaclePrefabs.Length)]);
        instance.SetActive(false);
        return instance.TryGetComponent(out ObstacleMovement obstacle) ? obstacle : instance.AddComponent<ObstacleMovement>();
    }

    private void SpawnObstacle(Vector3 position, float sway)
    {
        ObstacleMovement obstacle = pool.Count > 0 ? pool.Dequeue() : CreateObstacle();
        obstacle.Place(position, sway);
        activeObstacles.Add(obstacle);
    }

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

    void Update()
    {
        if (mode != FlightMode.Pursuit || erraticDronePrefab == null || drone == null ||
            (gameController != null && !gameController.IsPlaying))
        {
            return;
        }

        phaseRemaining -= Time.deltaTime;
        if (phaseRemaining <= 0f)
        {
            switch (pursuitPhase)
            {
                case PursuitPhase.Waiting:
                case PursuitPhase.Respite:
                    warnedPosition = drone.position;
                    pursuitPhase = PursuitPhase.Warning;
                    phaseRemaining = pursuitWarningSeconds;
                    break;
                case PursuitPhase.Warning:
                    SpawnPursuer();
                    pursuitPhase = PursuitPhase.Active;
                    phaseRemaining = pursuitSeconds;
                    break;
                case PursuitPhase.Active:
                    if (pursuer != null)
                    {
                        pursuer.BeginRetreat();
                        pursuer = null;
                        gameController?.RecordPursuitEscape();
                    }

                    pursuitPhase = PursuitPhase.Respite;
                    phaseRemaining = respiteSeconds;
                    break;
            }
        }

        gameController?.SetPursuitStatus(pursuitPhase, phaseRemaining);
    }

    private void SpawnPursuer()
    {
        float side = Random.value < 0.5f ? -1f : 1f;
        Vector3 position = drone.position + new Vector3(side * 8f, 1.5f, 24f);
        GameObject instance = Instantiate(erraticDronePrefab, position, erraticDronePrefab.transform.rotation);
        pursuer = instance.TryGetComponent(out ErraticDroneMovement movement) ? movement : instance.AddComponent<ErraticDroneMovement>();
        pursuer.BeginPursuit(drone, warnedPosition, side, Mathf.Lerp(baseObstacleSpeed, maxObstacleSpeed, elapsedTime / 100f));
    }
}
