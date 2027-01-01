using System;
using UnityEngine;

/// <summary>Ciclo del modo Persecución: aviso, embestida del perseguidor y tregua.</summary>
public class PursuitDirector : MonoBehaviour
{
    /// <summary>Segundos antes del primer aviso.</summary>
    private const float FirstWarningDelay = 8f;

    /// <summary>Final de la tregua sin drones normales, para que pase el último antes de la embestida.</summary>
    private const float ClearingSeconds = 3.5f;

    [Header("Perseguidor")]
    [Tooltip("Prefab del dron perseguidor. Sin él no hay persecución.")]
    [SerializeField] private GameObject erraticDronePrefab;

    [Tooltip("Segundos de aviso antes de que aparezca el perseguidor.")]
    [SerializeField, Min(0.5f)] private float pursuitWarningSeconds = 2.5f;

    [Tooltip("Segundos que te persigue antes de retirarse.")]
    [SerializeField, Min(1f)] private float pursuitSeconds = 8f;

    [Tooltip("Segundos de descanso entre una persecución y el siguiente aviso.")]
    [SerializeField, Min(1f)] private float respiteSeconds = 5f;

    private Transform drone;
    private GameController gameController;
    private Func<float> approachSpeed;
    private PursuitPhase pursuitPhase;
    private float phaseRemaining;
    private Vector2 warnedPosition;
    private ErraticDroneMovement pursuer;
    private bool active;

    /// <summary>Indica si ahora no deben salir drones normales.</summary>
    public bool HoldsRegularDrones => pursuitPhase == PursuitPhase.Warning || pursuitPhase == PursuitPhase.Active;

    /// <summary>Indica si la tregua está acabando y ya no conviene sacar más drones.</summary>
    public bool IsClearing => pursuitPhase == PursuitPhase.Respite && phaseRemaining < ClearingSeconds;

    /// <summary>Quita los perseguidores puestos en la escena y, en modo Persecución, empieza el ciclo.</summary>
    /// <param name="player">Dron del jugador.</param>
    /// <param name="game">Partida a la que se avisa. Puede ser nula.</param>
    /// <param name="mode">Modo de la partida.</param>
    /// <param name="speed">Velocidad con la que se acerca el perseguidor en cada momento.</param>
    internal void Initialize(Transform player, GameController game, FlightMode mode, Func<float> speed)
    {
        foreach (ErraticDroneMovement placedPursuer in FindObjectsByType<ErraticDroneMovement>(FindObjectsInactive.Include))
        {
            Destroy(placedPursuer.gameObject);
        }

        drone = player;
        gameController = game;
        approachSpeed = speed;
        phaseRemaining = FirstWarningDelay;
        active = mode == FlightMode.Pursuit;
    }

    /// <summary>Cuenta el tiempo de la fase actual y avisa a la partida.</summary>
    void Update()
    {
        if (!active || erraticDronePrefab == null || drone == null ||
            (gameController != null && !gameController.IsPlaying))
        {
            return;
        }

        phaseRemaining -= Time.deltaTime;
        if (phaseRemaining <= 0f)
        {
            AdvancePhase();
        }

        gameController?.SetPursuitStatus(pursuitPhase, phaseRemaining);
    }

    /// <summary>Pasa a la fase siguiente del ciclo.</summary>
    private void AdvancePhase()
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

    /// <summary>Crea el perseguidor a un lado, por delante del jugador.</summary>
    private void SpawnPursuer()
    {
        float side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
        Vector3 position = drone.position + new Vector3(side * 8f, 1.5f, 24f);
        GameObject instance = Instantiate(erraticDronePrefab, position, erraticDronePrefab.transform.rotation);
        pursuer = instance.TryGetComponent(out ErraticDroneMovement movement) ? movement : instance.AddComponent<ErraticDroneMovement>();
        pursuer.BeginPursuit(drone, warnedPosition, side, approachSpeed());
    }
}
