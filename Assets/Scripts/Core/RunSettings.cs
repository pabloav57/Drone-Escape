using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Preferencias de la partida y récords, guardados en PlayerPrefs.</summary>
internal static class RunSettings
{
    private const string DifficultyKey = "SelectedDifficulty";
    private const string ModeKey = "SelectedGameMode";
    private const string LegacyPursuitKey = "PursuitEnabled";
    private const string ControlKey = "SelectedFlightControl";
    private const string LegacyGyroscopeKey = "UseGyroscope";
    private const string SkinKey = "SelectedSkin";

    public static readonly string[] ModeNames = { "Clásico", "Zen", "Rush", "Persecución", "Tutorial" };
    public const float TutorialSidewaysDuration = 5f;
    public const float TutorialDuration = 12f;

    /// <summary>Dificultad guardada, de 0 a 3.</summary>
    public static int Difficulty => Mathf.Clamp(PlayerPrefs.GetInt(DifficultyKey, 1), 0, 3);
    /// <summary>Modo de juego guardado.</summary>
    public static FlightMode Mode => PlayerPrefs.GetInt(LegacyPursuitKey, 0) == 1
        ? FlightMode.Pursuit
        : (FlightMode)Mathf.Clamp(PlayerPrefs.GetInt(ModeKey, 0), 0, ModeNames.Length - 1);

    /// <summary>Skin guardada, como posición en la lista de skins.</summary>
    public static int Skin => PlayerPrefs.GetInt(SkinKey, 0);

    /// <summary>Indica si hay pantalla táctil.</summary>
    public static bool TouchAvailable => Application.isMobilePlatform || Touchscreen.current != null;
    /// <summary>Indica si la interfaz debe adaptarse a móvil.</summary>
    public static bool UseMobileLayout => Application.isMobilePlatform ||
        (Application.platform == RuntimePlatform.WebGLPlayer && Touchscreen.current != null);
    /// <summary>Indica si hay sensor de inclinación.</summary>
    public static bool GyroscopeAvailable => GravitySensor.current != null ||
        Accelerometer.current != null;

    /// <summary>Control elegido. Si no existe en este dispositivo, devuelve uno que sí.</summary>
    public static FlightControl Control
    {
        get
        {
            FlightControl fallback = TouchAvailable ? FlightControl.Touch : FlightControl.Keyboard;
            FlightControl previous = PlayerPrefs.GetInt(LegacyGyroscopeKey, 0) == 1 ? FlightControl.Gyroscope : fallback;
            FlightControl selected = (FlightControl)PlayerPrefs.GetInt(ControlKey, (int)previous);
            switch (selected)
            {
                case FlightControl.Keyboard:
                    return selected;
                case FlightControl.Touch when TouchAvailable:
                case FlightControl.Gyroscope when GyroscopeAvailable:
                    return selected;
                default:
                    return fallback;
            }
        }
    }

    /// <summary>Guarda el modo de juego.</summary>
    /// <param name="mode">Modo de juego.</param>
    public static void SelectMode(FlightMode mode)
    {
        PlayerPrefs.SetInt(ModeKey, (int)mode);
        PlayerPrefs.SetInt(LegacyPursuitKey, 0);
    }

    /// <summary>Guarda la dificultad.</summary>
    /// <param name="difficulty">Nivel de dificultad, desde 0.</param>
    public static void SelectDifficulty(int difficulty)
    {
        PlayerPrefs.SetInt(DifficultyKey, difficulty);
    }

    /// <summary>Guarda el tipo de control.</summary>
    /// <param name="control">Control elegido.</param>
    public static void SelectControl(FlightControl control)
    {
        PlayerPrefs.SetInt(ControlKey, (int)control);
    }

    /// <summary>Guarda la skin del dron.</summary>
    /// <param name="skin">Posición en la lista de skins.</param>
    public static void SelectSkin(int skin)
    {
        PlayerPrefs.SetInt(SkinKey, skin);
    }

    /// <summary>Récord de un modo y dificultad; 0 si no hay.</summary>
    /// <param name="mode">Modo de juego.</param>
    /// <param name="difficulty">Nivel de dificultad, desde 0.</param>
    /// <returns>El récord guardado, o 0.</returns>
    public static int GetBestScore(FlightMode mode, int difficulty)
    {
        return PlayerPrefs.GetInt(BestScoreKey(mode, difficulty), 0);
    }

    /// <summary>Guarda el récord de un modo y dificultad.</summary>
    /// <param name="mode">Modo de juego.</param>
    /// <param name="difficulty">Nivel de dificultad, desde 0.</param>
    /// <param name="score">Nuevo récord.</param>
    public static void SaveBestScore(FlightMode mode, int difficulty, int score)
    {
        PlayerPrefs.SetInt(BestScoreKey(mode, difficulty), score);
        PlayerPrefs.Save();
    }

    /// <summary>Clave del récord en PlayerPrefs.</summary>
    private static string BestScoreKey(FlightMode mode, int difficulty)
    {
        return $"BestObstacleScore.{(int)mode}.{difficulty}";
    }
}
