using UnityEngine;

/// <summary>
/// Meta de una etapa según el modo y la dificultad: qué hay que conseguir, cuánto se lleva y si ya se ha cumplido.
/// Al superar una etapa se crea una nueva, que cuenta desde ese momento.
/// </summary>
internal class RunObjective
{
    /// <summary>Persecuciones que hay que superar en el modo Persecución.</summary>
    private const int PursuitEscapeTarget = 3;

    private readonly FlightMode mode;
    private readonly int scoreTarget;
    private readonly float timeTarget;
    private readonly int startScore;
    private readonly float startTime;
    private int pursuitEscapes;

    /// <summary>Nombre del objetivo que se muestra en pantalla.</summary>
    public string Title { get; }

    /// <summary>Indica si ya se ha cumplido.</summary>
    public bool IsCompleted { get; private set; }

    /// <summary>Define la meta. Para cambiar lo que se pide en cada modo, ajusta estos valores.</summary>
    /// <param name="mode">Modo de juego.</param>
    /// <param name="difficulty">Cada nivel por encima de 0 pide 10 obstáculos más.</param>
    /// <param name="routeTitle">Nombre del objetivo en Clásico, según la zona de la etapa.</param>
    /// <param name="startScore">Puntuación con la que empieza la etapa.</param>
    /// <param name="startTime">Tiempo de vuelo con el que empieza la etapa.</param>
    public RunObjective(FlightMode mode, int difficulty, string routeTitle, int startScore, float startTime)
    {
        this.mode = mode;
        this.startScore = startScore;
        this.startTime = startTime;
        int difficultyBonus = Mathf.Max(0, difficulty) * 10;

        switch (mode)
        {
            case FlightMode.Tutorial:
                timeTarget = RunSettings.TutorialDuration;
                Title = "Completa el recorrido";
                break;
            case FlightMode.Zen:
                scoreTarget = 40 + difficultyBonus;
                timeTarget = 75f;
                Title = "Vuelo limpio";
                break;
            case FlightMode.Rush:
                scoreTarget = 35 + difficultyBonus;
                timeTarget = 45f;
                Title = "Ruta express";
                break;
            case FlightMode.Pursuit:
                Title = "Escapa del perseguidor";
                break;
            default:
                scoreTarget = 50 + difficultyBonus;
                timeTarget = 60f;
                Title = routeTitle;
                break;
        }
    }

    /// <summary>Cuenta una persecución superada.</summary>
    public void RecordPursuitEscape()
    {
        pursuitEscapes++;
    }

    /// <summary>Comprueba si la meta se acaba de cumplir.</summary>
    /// <returns>Verdadero solo la vez en que se cumple.</returns>
    public bool TryComplete(int score, float elapsedTime)
    {
        if (IsCompleted)
        {
            return false;
        }

        score -= startScore;
        elapsedTime -= startTime;
        IsCompleted = mode switch
        {
            FlightMode.Pursuit => pursuitEscapes >= PursuitEscapeTarget,
            FlightMode.Tutorial => elapsedTime >= timeTarget,
            _ => score >= scoreTarget || elapsedTime >= timeTarget
        };

        return IsCompleted;
    }

    /// <summary>Texto con lo que se lleva conseguido.</summary>
    public string GetProgressText(int score, float elapsedTime)
    {
        if (mode == FlightMode.Pursuit)
        {
            return $"{pursuitEscapes}/{PursuitEscapeTarget} persecuciones";
        }

        int shownTime = Mathf.FloorToInt(Mathf.Min(elapsedTime - startTime, timeTarget));
        if (mode == FlightMode.Tutorial)
        {
            return $"{shownTime}/{timeTarget:0} s";
        }

        return $"{score - startScore}/{scoreTarget} obstáculos  o  {shownTime}/{timeTarget:0} s";
    }
}
