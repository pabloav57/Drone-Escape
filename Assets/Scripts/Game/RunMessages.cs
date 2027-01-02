/// <summary>Textos de la ventana de pausa y de final de partida. Aquí se cambian sus colores, tamaños y frases.</summary>
internal static class RunMessages
{
    /// <summary>Texto de la pausa.</summary>
    /// <param name="tutorial">Indica si es el tutorial, que no tiene puntuación ni récord.</param>
    /// <param name="stageLabel">Etapa actual.</param>
    /// <param name="score">Obstáculos superados.</param>
    /// <param name="objective">Progreso de la meta.</param>
    /// <param name="best">Récord.</param>
    /// <param name="time">Segundos de vuelo.</param>
    /// <param name="keyboard">Indica si hay que explicar la tecla para reanudar.</param>
    /// <returns>Texto con formato para la ventana.</returns>
    public static string Pause(bool tutorial, string stageLabel, int score, string objective, int best, float time, bool keyboard)
    {
        return
            "<size=54><color=#FFE27A>Pausa</color></size>\n" +
            $"<size=26><color=#AAB6FF>{(tutorial ? "Tutorial" : stageLabel)}</color></size>\n\n" +
            (tutorial ? "" : "<size=34>Obstáculos: <color=#FFFFFF>" + score + "</color></size>\n") +
            "<size=24>Objetivo: <color=#6DFF9C>" + objective + "</color></size>\n" +
            (tutorial ? "" : "<size=28>Récord: <color=#FFE27A>" + best + "</color></size>\n") +
            "<size=24>Tiempo: " + time.ToString("F2") + "s</size>\n\n" +
            (keyboard ? "<size=22><color=#BFC7D8>ESC para reanudar</color></size>" : "");
    }

    /// <summary>Texto del final del tutorial.</summary>
    /// <param name="completed">Indica si se completó el recorrido.</param>
    /// <returns>Texto con formato para la ventana.</returns>
    public static string Tutorial(bool completed)
    {
        return completed
            ? "<size=54><color=#6DFF9C>Tutorial completado</color></size>"
            : "<size=54><color=#FF4D5E>Vuelve a intentarlo</color></size>";
    }

    /// <summary>Texto de Game Over.</summary>
    /// <param name="stageLabel">Etapa en la que se ha chocado.</param>
    /// <param name="newRecord">Indica si se ha batido el récord.</param>
    /// <param name="completedStages">Etapas superadas.</param>
    /// <param name="pursuitProgress">Progreso de las persecuciones; nulo fuera de ese modo.</param>
    /// <param name="score">Obstáculos superados.</param>
    /// <param name="best">Récord.</param>
    /// <param name="time">Segundos de vuelo.</param>
    /// <param name="keyboard">Indica si hay que explicar las teclas para reiniciar.</param>
    /// <returns>Texto con formato para la ventana.</returns>
    public static string GameOver(string stageLabel, bool newRecord, int completedStages, string pursuitProgress,
        int score, int best, float time, bool keyboard)
    {
        return "<size=54><color=#FF4D5E>Game Over</color></size>\n" +
            $"<size=26><color=#AAB6FF>{stageLabel}</color></size>\n" +
            (newRecord ? "<size=28><color=#FFE27A><b>NUEVO RÉCORD</b></color></size>\n" : "") +
            $"<size=24><color=#6DFF9C>Etapas superadas: {completedStages}</color>" +
            (pursuitProgress != null ? " · " + pursuitProgress : "") + "</size>\n" +
            "<size=34>Obstáculos: <color=#FFFFFF>" + score + "</color></size>\n" +
            "<size=28>Récord: <color=#FFE27A>" + best + "</color></size>\n" +
            "<size=24>Tiempo: " + time.ToString("F2") + "s</size>\n\n" +
            (keyboard ? "<size=22><color=#BFC7D8>Espacio o Enter para reiniciar</color></size>" : "");
    }
}
