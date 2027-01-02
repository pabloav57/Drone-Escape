/// <summary>Elige la indicación que se muestra durante el vuelo.</summary>
internal static class FlightInstructions
{
    /// <summary>Paso del tutorial o aviso de embestida; vacío si no hay nada que decir.</summary>
    /// <param name="isPlaying">Indica si se está jugando.</param>
    /// <param name="isTutorial">Indica si es el tutorial.</param>
    /// <param name="elapsedTime">Segundos de vuelo, que marcan el paso del tutorial.</param>
    /// <param name="control">Control elegido.</param>
    /// <param name="pursuitPhase">Fase de la persecución.</param>
    /// <returns>La indicación, o un texto vacío.</returns>
    public static string Get(bool isPlaying, bool isTutorial, float elapsedTime, FlightControl control, PursuitPhase pursuitPhase)
    {
        if (isPlaying && isTutorial)
        {
            bool moveSideways = elapsedTime < RunSettings.TutorialSidewaysDuration;
            return control switch
            {
                FlightControl.Touch => moveSideways ? "Arrastra a un lado" : "Arrastra hacia arriba",
                FlightControl.Gyroscope => moveSideways ? "Inclina a un lado" : "Inclina para subir",
                _ => moveSideways ? "Muévete a un lado · A / D o ← / →" : "Sube · W o ↑"
            };
        }

        if (isPlaying && pursuitPhase == PursuitPhase.Warning)
        {
            return "<color=#FFE27A>¡Embestida! Cambia de trayectoria.</color>";
        }

        return "";
    }
}
