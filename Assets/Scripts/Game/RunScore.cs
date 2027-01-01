/// <summary>Puntuación de la partida y récord del modo y dificultad.</summary>
internal sealed class RunScore
{
    private readonly FlightMode mode;
    private readonly int difficulty;

    /// <summary>Obstáculos superados en esta partida.</summary>
    public int Current { get; private set; }

    /// <summary>Récord del modo y dificultad. El tutorial no tiene.</summary>
    public int Best { get; private set; }

    /// <summary>Indica si en esta partida se ha batido el récord.</summary>
    public bool ReachedNewRecord { get; private set; }

    /// <summary>Carga el récord guardado.</summary>
    /// <param name="mode">Modo de juego.</param>
    /// <param name="difficulty">Nivel de dificultad, desde 0.</param>
    public RunScore(FlightMode mode, int difficulty)
    {
        this.mode = mode;
        this.difficulty = difficulty;
        if (mode != FlightMode.Tutorial)
        {
            Best = RunSettings.GetBestScore(mode, difficulty);
        }
    }

    /// <summary>Suma puntos y guarda el récord si se supera.</summary>
    /// <returns>Verdadero si la puntuación es un récord nuevo.</returns>
    /// <param name="amount">Puntos que se suman.</param>
    public bool Add(int amount)
    {
        Current += amount;
        if (Current <= Best)
        {
            return false;
        }

        Best = Current;
        ReachedNewRecord = true;
        RunSettings.SaveBestScore(mode, difficulty, Best);
        return true;
    }
}
