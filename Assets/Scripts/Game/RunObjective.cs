using UnityEngine;

/// <summary>
/// Meta de una etapa según el modo y la dificultad: qué hay que conseguir, cuánto se lleva y si ya se ha cumplido.
/// Al superar una etapa se crea una nueva, que cuenta desde ese momento.
/// </summary>
internal class RunObjective
{
    private readonly FlightMode mode;
    private readonly int escapeTarget;
    private readonly int scoreTarget;
    private readonly float timeTarget;
    private readonly int startScore;
    private readonly float startTime;
    private int pursuitEscapes;

    /// <summary>Nombre del objetivo que se muestra en pantalla.</summary>
    public string Title { get; }

    /// <summary>Indica si ya se ha cumplido.</summary>
    public bool IsCompleted { get; private set; }

    /// <summary>Define la meta. Las cifras de cada modo están en el asset DifficultySettings.</summary>
    /// <param name="mode">Modo de juego.</param>
    /// <param name="difficulty">Cada nivel por encima de 0 pide más obstáculos.</param>
    /// <param name="routeTitle">Nombre del objetivo en Clásico, según la zona de la etapa.</param>
    /// <param name="startScore">Puntuación con la que empieza la etapa.</param>
    /// <param name="startTime">Tiempo de vuelo con el que empieza la etapa.</param>
    public RunObjective(FlightMode mode, int difficulty, string routeTitle, int startScore, float startTime)
    {
        this.mode = mode;
        this.startScore = startScore;
        this.startTime = startTime;
        DifficultySettings settings = DifficultySettings.Current;
        DifficultySettings.Mode tuning = settings.GetMode(mode);
        escapeTarget = settings.PursuitEscapeTarget;

        if (mode == FlightMode.Tutorial)
        {
            timeTarget = RunSettings.TutorialDuration;
        }
        else if (mode != FlightMode.Pursuit)
        {
            scoreTarget = Mathf.Max(1, tuning.targetScore + Mathf.Max(0, difficulty) * settings.TargetScorePerLevel);
            timeTarget = tuning.targetTime;
        }

        Title = mode switch
        {
            FlightMode.Tutorial => "Completa el recorrido",
            FlightMode.Zen => "Vuelo limpio",
            FlightMode.Rush => "Ruta express",
            FlightMode.Pursuit => "Escapa del perseguidor",
            _ => routeTitle
        };
    }

    /// <summary>Cuenta una persecución superada.</summary>
    public void RecordPursuitEscape()
    {
        pursuitEscapes++;
    }

    /// <summary>Comprueba si la meta se acaba de cumplir.</summary>
    /// <returns>Verdadero solo la vez en que se cumple.</returns>
    /// <param name="score">Obstáculos superados en la partida.</param>
    /// <param name="elapsedTime">Segundos de vuelo.</param>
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
            FlightMode.Pursuit => pursuitEscapes >= escapeTarget,
            FlightMode.Tutorial => elapsedTime >= timeTarget,
            _ => score >= scoreTarget || elapsedTime >= timeTarget
        };

        return IsCompleted;
    }

    /// <summary>Texto con lo que se lleva conseguido.</summary>
    /// <param name="score">Obstáculos superados en la partida.</param>
    /// <param name="elapsedTime">Segundos de vuelo.</param>
    /// <returns>Progreso listo para mostrar.</returns>
    public string GetProgressText(int score, float elapsedTime)
    {
        if (mode == FlightMode.Pursuit)
        {
            return $"{pursuitEscapes}/{escapeTarget} persecuciones";
        }

        int shownTime = Mathf.FloorToInt(Mathf.Min(elapsedTime - startTime, timeTarget));
        if (mode == FlightMode.Tutorial)
        {
            return $"{shownTime}/{timeTarget:0} s";
        }

        return $"{score - startScore}/{scoreTarget} obstáculos  o  {shownTime}/{timeTarget:0} s";
    }
}
