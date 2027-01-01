/// <summary>Recorrido de la partida: en qué etapa y zona se está y cuál es su meta.</summary>
internal sealed class StageProgress
{
    private static readonly (FlightRegion region, string name, string title)[] Route =
    {
        (FlightRegion.City, "Ciudad", "Supera la ciudad"),
        (FlightRegion.Countryside, "Campo", "Cruza el campo"),
        (FlightRegion.Mountains, "Montaña", "Cruza la montaña")
    };

    private readonly FlightMode mode;
    private readonly int difficulty;
    private RunObjective objective;

    /// <summary>Etapas superadas.</summary>
    public int CompletedStages { get; private set; }

    private int RouteIndex => CompletedStages % Route.Length;

    /// <summary>Zona de la etapa actual.</summary>
    public FlightRegion Region => Route[RouteIndex].region;

    private string StageName => Route[RouteIndex].name;

    /// <summary>Texto con el número y el nombre de la etapa.</summary>
    public string Label => $"Etapa {CompletedStages + 1} · {StageName}";

    /// <summary>Encabezado del panel del objetivo.</summary>
    public string Header => mode == FlightMode.Tutorial ? "OBJETIVO" : $"ETAPA {CompletedStages + 1} · {StageName.ToUpperInvariant()}";

    /// <summary>Nombre de la meta actual.</summary>
    public string Title => objective.Title;

    /// <summary>Indica si la meta actual está cumplida.</summary>
    public bool IsCompleted => objective.IsCompleted;

    /// <summary>Prepara el recorrido y la meta de la primera etapa.</summary>
    public StageProgress(FlightMode mode, int difficulty)
    {
        this.mode = mode;
        this.difficulty = difficulty;
        StartObjective(0, 0f);
    }

    /// <summary>Comprueba si la meta se acaba de cumplir.</summary>
    public bool TryComplete(int score, float elapsedTime)
    {
        return objective.TryComplete(score, elapsedTime);
    }

    /// <summary>Pasa a la etapa siguiente, cuya meta cuenta desde este momento.</summary>
    public void Advance(int score, float elapsedTime)
    {
        CompletedStages++;
        StartObjective(score, elapsedTime);
    }

    /// <summary>Cuenta una persecución superada.</summary>
    public void RecordPursuitEscape()
    {
        objective.RecordPursuitEscape();
    }

    /// <summary>Texto con lo que se lleva conseguido.</summary>
    public string GetProgressText(int score, float elapsedTime)
    {
        return objective.GetProgressText(score, elapsedTime);
    }

    /// <summary>Crea la meta de la etapa actual.</summary>
    private void StartObjective(int score, float elapsedTime)
    {
        objective = new RunObjective(mode, difficulty, Route[RouteIndex].title, score, elapsedTime);
    }
}
