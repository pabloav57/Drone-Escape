using System;
using UnityEngine;

/// <summary>
/// Cuánto cambia el juego con la dificultad y el modo. Se edita en Assets/Resources/DifficultySettings.asset.
/// Los factores multiplican los valores base de ObstacleSpawner y BuildingSpawner.
/// </summary>
[CreateAssetMenu(fileName = "DifficultySettings", menuName = "Drone Escape/Ajustes de dificultad")]
public class DifficultySettings : ScriptableObject
{
    /// <summary>Factores de un nivel de dificultad.</summary>
    [Serializable]
    public class Level
    {
        [Tooltip("Multiplica la velocidad de los drones y divide el tiempo entre oleadas.")]
        [Min(0.1f)] public float drones = 1f;

        [Tooltip("Multiplica la velocidad de los edificios, divide los huecos entre ellos y estrecha el paso central.")]
        [Min(0.1f)] public float buildings = 1f;

        /// <summary>Crea un nivel sin cambios.</summary>
        public Level() { }

        /// <summary>Crea un nivel con sus dos factores.</summary>
        /// <param name="drones">Factor de los drones.</param>
        /// <param name="buildings">Factor de los edificios.</param>
        public Level(float drones, float buildings)
        {
            this.drones = drones;
            this.buildings = buildings;
        }
    }

    /// <summary>Ajustes de un modo de juego.</summary>
    [Serializable]
    public class Mode
    {
        [Header("Drones")]
        [Tooltip("Multiplica la velocidad de los drones.")]
        [Min(0.1f)] public float droneSpeed = 1f;

        [Tooltip("Multiplica el tiempo entre oleadas. Más alto, menos drones.")]
        [Min(0.1f)] public float droneInterval = 1f;

        [Tooltip("Máximo de drones por oleada.")]
        [Range(1, 3)] public int maxWaveSize = 3;

        [Header("Edificios")]
        [Tooltip("Multiplica el hueco entre edificios.")]
        [Min(0.1f)] public float buildingGap = 1f;

        [Tooltip("Multiplica la velocidad inicial de los edificios.")]
        [Min(0.1f)] public float buildingSpeed = 1f;

        [Tooltip("Multiplica la velocidad máxima de los edificios.")]
        [Min(0.1f)] public float buildingMaxSpeed = 1f;

        [Tooltip("Multiplica el ancho del paso central.")]
        [Min(0.1f)] public float safeWidth = 1f;

        [Tooltip("Ancho mínimo del paso central en este modo.")]
        [Min(0f)] public float minSafeWidth;

        [Header("Meta de cada etapa (no se usa en Persecución)")]
        [Tooltip("Obstáculos que hay que superar en la dificultad más baja.")]
        [Min(0)] public int targetScore = 50;

        [Tooltip("Segundos de vuelo con los que también se supera la etapa.")]
        [Min(1f)] public float targetTime = 60f;
    }

    [Header("Niveles de dificultad, del más fácil al más difícil")]
    [Tooltip("Factores de cada nivel, en el mismo orden que el selector de dificultad.")]
    [SerializeField] private Level[] levels =
    {
        new Level(0.8f, 0.85f),
        new Level(1f, 1f),
        new Level(1.2f, 1.15f),
        new Level(1.4f, 1.3f)
    };

    [Header("Modos")]
    [Tooltip("Ajustes del modo Clásico; el tutorial usa estos factores.")]
    [SerializeField] private Mode classic = new Mode();

    [Tooltip("Ajustes del modo Zen.")]
    [SerializeField] private Mode zen = new Mode
    {
        droneSpeed = 0.76f, droneInterval = 1.55f, maxWaveSize = 2,
        buildingGap = 1.35f, buildingSpeed = 0.8f, buildingMaxSpeed = 0.85f, safeWidth = 1.35f,
        targetScore = 40, targetTime = 75f
    };

    [Tooltip("Ajustes del modo Rush.")]
    [SerializeField] private Mode rush = new Mode
    {
        droneSpeed = 1.15f, droneInterval = 0.78f,
        buildingGap = 0.85f, buildingSpeed = 1.15f, buildingMaxSpeed = 1.2f, safeWidth = 0.9f, minSafeWidth = 22f,
        targetScore = 35, targetTime = 45f
    };

    [Tooltip("Ajustes del modo Persecución.")]
    [SerializeField] private Mode pursuit = new Mode
    {
        droneInterval = 1.1f,
        buildingGap = 1.1f, buildingSpeed = 1.05f, buildingMaxSpeed = 1.1f, safeWidth = 1.15f, minSafeWidth = 26f
    };

    [Header("Comunes")]
    [Tooltip("Ancho mínimo del paso central al aplicar la dificultad.")]
    [SerializeField, Min(0f)] private float minSafeWidth = 24f;

    [Tooltip("Obstáculos que se suman a la meta por cada nivel de dificultad.")]
    [SerializeField, Min(0)] private int targetScorePerLevel = 10;

    [Tooltip("Persecuciones que hay que superar en el modo Persecución.")]
    [SerializeField, Min(1)] private int pursuitEscapeTarget = 3;

    private static DifficultySettings current;

    /// <summary>Asset del proyecto. Si no está, se usan los valores iniciales de esta clase.</summary>
    public static DifficultySettings Current
    {
        get
        {
            if (current == null)
            {
                current = Resources.Load<DifficultySettings>("DifficultySettings");
                if (current == null)
                {
                    current = CreateInstance<DifficultySettings>();
                }
            }

            return current;
        }
    }

    /// <summary>Ancho mínimo del paso central al aplicar la dificultad.</summary>
    public float MinSafeWidth => minSafeWidth;

    /// <summary>Obstáculos extra de la meta por nivel.</summary>
    public int TargetScorePerLevel => targetScorePerLevel;

    /// <summary>Persecuciones que hay que superar.</summary>
    public int PursuitEscapeTarget => pursuitEscapeTarget;

    /// <summary>Factores de un nivel; si no existe, se usa el más cercano.</summary>
    /// <param name="difficulty">Nivel de dificultad, desde 0.</param>
    /// <returns>El nivel pedido.</returns>
    public Level GetLevel(int difficulty)
    {
        return levels == null || levels.Length == 0 ? new Level() : levels[Mathf.Clamp(difficulty, 0, levels.Length - 1)];
    }

    /// <summary>Ajustes de un modo. El tutorial no cambia con el modo y recibe los de Clásico.</summary>
    /// <param name="mode">Modo de juego.</param>
    /// <returns>Los ajustes del modo.</returns>
    internal Mode GetMode(FlightMode mode)
    {
        return mode switch
        {
            FlightMode.Zen => zen,
            FlightMode.Rush => rush,
            FlightMode.Pursuit => pursuit,
            _ => classic
        };
    }
}
