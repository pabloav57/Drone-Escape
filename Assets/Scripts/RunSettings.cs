using UnityEngine;

internal enum FlightMode
{
    Classic,
    Zen,
    Rush,
    Pursuit,
    Tutorial
}

internal enum FlightControl
{
    Keyboard,
    Touch,
    Gyroscope
}

internal enum PursuitPhase
{
    Waiting,
    Warning,
    Active,
    Respite
}

internal static class RunSettings
{
    private const string DifficultyKey = "SelectedDifficulty";
    private const string ModeKey = "SelectedGameMode";
    private const string LegacyPursuitKey = "PursuitEnabled";
    private const string ControlKey = "SelectedFlightControl";
    private const string LegacyGyroscopeKey = "UseGyroscope";

    public static readonly string[] ModeNames = { "Clásico", "Zen", "Rush", "Persecución", "Tutorial" };
    public const float TutorialSidewaysDuration = 5f;
    public const float TutorialDuration = 12f;

    public static int Difficulty => Mathf.Clamp(PlayerPrefs.GetInt(DifficultyKey, 1), 0, 3);
    public static FlightMode Mode => PlayerPrefs.GetInt(LegacyPursuitKey, 0) == 1
        ? FlightMode.Pursuit
        : (FlightMode)Mathf.Clamp(PlayerPrefs.GetInt(ModeKey, 0), 0, ModeNames.Length - 1);

    public static bool TouchAvailable => Application.isMobilePlatform || Input.touchSupported;
    public static bool UseMobileLayout => Application.isMobilePlatform ||
        (Application.platform == RuntimePlatform.WebGLPlayer && Input.touchSupported);
    public static bool GyroscopeAvailable => UnityEngine.InputSystem.GravitySensor.current != null ||
        UnityEngine.InputSystem.Accelerometer.current != null;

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

    public static void SelectMode(FlightMode mode)
    {
        PlayerPrefs.SetInt(ModeKey, (int)mode);
        PlayerPrefs.SetInt(LegacyPursuitKey, 0);
    }

    public static void SelectDifficulty(int difficulty)
    {
        PlayerPrefs.SetInt(DifficultyKey, difficulty);
    }

    public static void SelectControl(FlightControl control)
    {
        PlayerPrefs.SetInt(ControlKey, (int)control);
    }

    public static int GetBestScore(FlightMode mode, int difficulty)
    {
        return PlayerPrefs.GetInt(BestScoreKey(mode, difficulty), 0);
    }

    public static void SaveBestScore(FlightMode mode, int difficulty, int score)
    {
        PlayerPrefs.SetInt(BestScoreKey(mode, difficulty), score);
        PlayerPrefs.Save();
    }

    private static string BestScoreKey(FlightMode mode, int difficulty)
    {
        return $"BestObstacleScore.{(int)mode}.{difficulty}";
    }
}
