using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>Dirige la partida: cuenta atrás, pausa, Game Over, puntuación y etapas.</summary>
public class GameController : MonoBehaviour
{
    private static int restartBuildIndex = -1;

    private static readonly (FlightRegion region, string name, string title)[] Route =
    {
        (FlightRegion.City, "Ciudad", "Supera la ciudad"),
        (FlightRegion.Countryside, "Campo", "Cruza el campo"),
        (FlightRegion.Mountains, "Montaña", "Cruza la montaña")
    };

    [Tooltip("Panel inicial de la escena, que se oculta al empezar.")]
    [SerializeField] private GameObject startMenu;
    [Tooltip("Texto de la cuenta atrás.")]
    [SerializeField] private TextMeshProUGUI startText;
    [Tooltip("Dron del jugador.")]
    [SerializeField] private Transform drone;
    [Tooltip("Imagen a pantalla completa para el fundido.")]
    [SerializeField] private Image transitionOverlay;
    [Tooltip("Nombre de la escena del menú principal.")]
    [SerializeField] private string mainMenuSceneName = "MainScene";
    [Tooltip("Segundos del fundido de entrada.")]
    [SerializeField] private float transitionDuration = 0.3f;
    [Tooltip("Cuánto crece el número de la cuenta atrás.")]
    [SerializeField] private float countdownPopScale = 1.2f;
    [Tooltip("Rapidez del latido de ese número.")]
    [SerializeField] private float countdownPulseSpeed = 8f;

    private float elapsedTime;
    private bool isGameOver;
    private const float RestartKeyDelay = 1f;
    private float gameOverTime;
    private bool isPaused = true;
    private bool isTransitioning;
    private bool isCountingDown = true;
    private int currentScore;
    private int bestScore;
    private int selectedDifficulty;
    private FlightMode selectedGameMode;
    private FlightControl selectedControl;
    private PursuitPhase pursuitPhase;
    private float pursuitRemainingTime;
    private DroneController pilot;
    private Vector3 startTextBaseScale = Vector3.one;
    private bool reachedNewRecord;
    private int completedStages;
    /// <summary>Posición de la etapa actual en el recorrido.</summary>
    private int RouteIndex => completedStages % Route.Length;
    /// <summary>Zona de la etapa actual.</summary>
    internal FlightRegion Region => Route[RouteIndex].region;
    /// <summary>Nombre de la zona actual.</summary>
    private string StageName => Route[RouteIndex].name;
    /// <summary>Texto con el número y el nombre de la etapa.</summary>
    private string StageLabel => $"Etapa {completedStages + 1} · {StageName}";

    private string objectiveHeader;
    private RunObjective objective;
    private GameAudio gameAudio;
    private GameMenu menu;
    private GameHud hud;
    private HudEffects effects;
    private FlightButtons flightButtons;

    /// <summary>Obstáculos superados en esta partida.</summary>
    public int CurrentScore => currentScore;
    /// <summary>Indica si se está jugando: ni pausa, ni Game Over, ni transición.</summary>
    public bool IsPlaying => !isGameOver && !isPaused && !isTransitioning;
    /// <summary>Indica si es el tutorial.</summary>
    private bool IsTutorial => selectedGameMode == FlightMode.Tutorial;

    /// <summary>Dron del jugador.</summary>
    public Transform Drone => drone;

#if UNITY_EDITOR
    [Tooltip("Vista previa de la escena en el editor; se oculta al jugar.")]
    [SerializeField] private GameObject editorPreview;

    /// <summary>Oculta en el editor la vista previa de la escena.</summary>
    private void Awake()
    {
        // Unity elimina el grupo EditorOnly al compilar. En Play también debe quedar fuera de la partida.
        if (editorPreview != null)
        {
            editorPreview.SetActive(false);
        }
    }
#endif

    /// <summary>Prepara los componentes, el HUD y el menú, y empieza la intro.</summary>
    void Start()
    {
        GameAudioSettings.Apply();
        if (!TryGetComponent(out gameAudio))
        {
            gameAudio = gameObject.AddComponent<GameAudio>();
        }

        if (!TryGetComponent(out menu))
        {
            menu = gameObject.AddComponent<GameMenu>();
        }

        if (!TryGetComponent(out hud))
        {
            hud = gameObject.AddComponent<GameHud>();
        }

        if (!TryGetComponent(out effects))
        {
            effects = gameObject.AddComponent<HudEffects>();
        }

        if (!TryGetComponent(out flightButtons))
        {
            flightButtons = gameObject.AddComponent<FlightButtons>();
        }

        EnsureEnvironmentStyler();
        selectedDifficulty = RunSettings.Difficulty;
        selectedGameMode = RunSettings.Mode;
        selectedControl = RunSettings.Control;
        pilot = drone != null ? drone.GetComponent<DroneController>() : null;
        if (!IsTutorial)
        {
            bestScore = RunSettings.GetBestScore(selectedGameMode, selectedDifficulty);
        }
        ConfigureRunObjective();

        ConfigureHudPresentation();
        menu.Initialize(IsTutorial, RestartGame, ResumeGameFromButton, ReturnToMainMenu, ExitGame);
        if (startMenu != null)
        {
            startMenu.SetActive(false);
        }

        RefreshHud();
        int buildIndex = SceneManager.GetActiveScene().buildIndex;
        bool quickRestart = restartBuildIndex >= 0 && restartBuildIndex == buildIndex;
        restartBuildIndex = -1;
        SetOverlayAlpha(quickRestart ? 0f : 1f);

        if (startText != null)
        {
            startTextBaseScale = startText.transform.localScale;
        }

        Time.timeScale = 0f;
        StartCoroutine(quickRestart ? CountdownToStart(1) : SceneIntroRoutine());
    }

    /// <summary>Cuenta el tiempo y atiende la pausa y el reinicio con teclado.</summary>
    void Update()
    {
        if (IsPlaying)
        {
            elapsedTime += Time.deltaTime;
            RefreshHud();
            EvaluateRunObjective();
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            TogglePause();
        }

        // Ignore keys for a moment, so a late turbo tap does not skip the results.
        if (isGameOver && keyboard != null && Time.unscaledTime - gameOverTime >= RestartKeyDelay &&
            (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
        {
            RestartGame();
        }

        AnimateCountdown();
        flightButtons.Refresh(IsPlaying);
    }

    /// <summary>Muestra el indicador de turbo.</summary>
    void LateUpdate()
    {
        bool visible = IsPlaying && pilot != null && selectedControl == FlightControl.Keyboard && Keyboard.current != null;
        hud.ShowTurbo(visible, visible && pilot.TurboActive);
    }

    /// <summary>Cuenta atrás y arranque de la partida.</summary>
    IEnumerator CountdownToStart(int seconds)
    {
        for (int i = seconds; startText != null && i > 0; i--)
        {
            startText.text = i.ToString();
            startText.gameObject.SetActive(true);
            startText.transform.localScale = startTextBaseScale * countdownPopScale;
            yield return new WaitForSecondsRealtime(1f);
        }

        if (startText != null)
        {
            startText.gameObject.SetActive(false);
            startText.transform.localScale = startTextBaseScale;
        }

        isCountingDown = false;
        isPaused = false;
        Time.timeScale = 1f;
        gameAudio.PlayGameStart();
    }

    /// <summary>Pausa o reanuda, si es posible.</summary>
    private void TogglePause()
    {
        if (isGameOver || isCountingDown || isTransitioning)
        {
            return;
        }

        if (isPaused)
        {
            ResumeGame();
        }
        else
        {
            ShowPauseMenu();
        }
    }

    /// <summary>Detiene la partida y muestra el resultado.</summary>
    public void EndGame()
    {
        if (isGameOver)
        {
            return;
        }

        isGameOver = true;
        isPaused = true;
        gameOverTime = Time.unscaledTime;
        if (IsTutorial && objective.IsCompleted)
        {
            gameAudio.PlayScore(true);
        }
        else
        {
            gameAudio.PlayGameOver();
        }

        Time.timeScale = 0f;
        flightButtons.Refresh(IsPlaying);
        RefreshFlightInstruction();
        ShowGameOverMenu();
    }

    /// <summary>Compone el texto final y abre la ventana.</summary>
    void ShowGameOverMenu()
    {
        string message = IsTutorial
            ? objective.IsCompleted
                ? "<size=54><color=#6DFF9C>Tutorial completado</color></size>"
                : "<size=54><color=#FF4D5E>Vuelve a intentarlo</color></size>"
            : "<size=54><color=#FF4D5E>Game Over</color></size>\n" +
            $"<size=26><color=#AAB6FF>{StageLabel}</color></size>\n" +
            (reachedNewRecord ? "<size=28><color=#FFE27A><b>NUEVO RÉCORD</b></color></size>\n" : "") +
            $"<size=24><color=#6DFF9C>Etapas superadas: {completedStages}</color>" +
            (selectedGameMode == FlightMode.Pursuit ? " · " + GetObjectiveProgressText() : "") + "</size>\n" +
            "<size=34>Obstáculos: <color=#FFFFFF>" + currentScore + "</color></size>\n" +
            "<size=28>Récord: <color=#FFE27A>" + bestScore + "</color></size>\n" +
            "<size=24>Tiempo: " + elapsedTime.ToString("F2") + "s</size>\n\n" +
            (selectedControl == FlightControl.Keyboard ? "<size=22><color=#BFC7D8>Espacio o Enter para reiniciar</color></size>" : "");

        menu.Show(message, false, !IsTutorial);
    }

    /// <summary>Pausa y muestra el estado de la partida.</summary>
    void ShowPauseMenu()
    {
        Time.timeScale = 0f;
        isPaused = true;
        flightButtons.Refresh(IsPlaying);
        RefreshFlightInstruction();

        string message =
            "<size=54><color=#FFE27A>Pausa</color></size>\n" +
            $"<size=26><color=#AAB6FF>{(IsTutorial ? "Tutorial" : StageLabel)}</color></size>\n\n" +
            (IsTutorial ? "" : "<size=34>Obstáculos: <color=#FFFFFF>" + currentScore + "</color></size>\n") +
            "<size=24>Objetivo: <color=#6DFF9C>" + GetObjectiveProgressText() + "</color></size>\n" +
            (IsTutorial ? "" : "<size=28>Récord: <color=#FFE27A>" + bestScore + "</color></size>\n") +
            "<size=24>Tiempo: " + elapsedTime.ToString("F2") + "s</size>\n\n" +
            (selectedControl == FlightControl.Keyboard ? "<size=22><color=#BFC7D8>ESC para reanudar</color></size>" : "");

        menu.Show(message, true, true);
    }

    /// <summary>Cierra la pausa.</summary>
    void ResumeGame()
    {
        if (isGameOver || isCountingDown || isTransitioning || !isPaused)
        {
            return;
        }

        Time.timeScale = 1f;
        isPaused = false;
        menu.Hide();
        RefreshHud();
    }

    /// <summary>Recarga la escena con una cuenta atrás corta.</summary>
    public void RestartGame()
    {
        if (isTransitioning)
        {
            return;
        }

        isTransitioning = true;
        restartBuildIndex = SceneManager.GetActiveScene().buildIndex;
        SceneManager.LoadScene(restartBuildIndex);
    }

    /// <summary>Cierra el juego, o detiene Play en el editor.</summary>
    public void ExitGame()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        // Application.Quit no hace nada en el editor: se detiene el modo Play.
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>Vuelve al menú principal.</summary>
    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    /// <summary>Reanuda desde el botón de la ventana.</summary>
    public void ResumeGameFromButton()
    {
        ResumeGame();
    }

    /// <summary>Suma puntos y guarda el récord si se supera.</summary>
    public void AddObstaclePoint(int amount = 1)
    {
        if (!IsPlaying || IsTutorial || amount <= 0)
        {
            return;
        }

        currentScore += amount;

        bool isNewRecord = currentScore > bestScore;

        if (isNewRecord)
        {
            bestScore = currentScore;
            reachedNewRecord = true;
            RunSettings.SaveBestScore(selectedGameMode, selectedDifficulty, bestScore);
        }

        PlayScoreFeedback(amount, isNewRecord);
        RefreshHud();
        EvaluateRunObjective();
    }

    /// <summary>Efectos del choque.</summary>
    public void PlayImpactFeedback(Vector3 worldPosition)
    {
        effects.PlayImpact(worldPosition);
    }

    /// <summary>Recibe la fase de la persecución.</summary>
    internal void SetPursuitStatus(PursuitPhase phase, float remainingTime)
    {
        pursuitPhase = phase;
        pursuitRemainingTime = Mathf.Max(0f, remainingTime);
    }

    /// <summary>Cuenta una persecución superada.</summary>
    internal void RecordPursuitEscape()
    {
        if (IsPlaying && selectedGameMode == FlightMode.Pursuit)
        {
            objective.RecordPursuitEscape();
            EvaluateRunObjective();
        }
    }

    /// <summary>Actualiza los marcadores.</summary>
    private void RefreshHud()
    {
        hud.ShowStats(elapsedTime, currentScore, bestScore);
        hud.ShowMode(RunSettings.ModeNames[(int)selectedGameMode],
            selectedGameMode == FlightMode.Pursuit ? pursuitPhase : default, pursuitRemainingTime);
        RefreshFlightInstruction();
        RefreshObjectiveHud();
    }

    /// <summary>Crea los elementos del HUD y los botones en pantalla.</summary>
    private void ConfigureHudPresentation()
    {
        hud.Initialize(IsTutorial);
        if (!IsTutorial)
        {
            effects.CreatePopups(hud);
        }

        hud.CreateFlightInstruction();
        if (RunSettings.TouchAvailable || selectedControl == FlightControl.Gyroscope)
        {
            UnityAction recenter = null;
            if (selectedControl == FlightControl.Gyroscope && pilot != null)
            {
                recenter = pilot.RecenterGyroscope;
            }

            RectTransform timeFallback = hud.TimerText != null ? hud.TimerText.rectTransform : null;
            flightButtons.Initialize(hud.Root, hud.Font, timeFallback, TogglePause, recenter);
            flightButtons.Refresh(IsPlaying);
        }

        effects.CreateImpactFlash(hud.Root);
    }

    /// <summary>Muestra la indicación del tutorial o el aviso de embestida.</summary>
    private void RefreshFlightInstruction()
    {
        string instruction = "";
        if (IsPlaying && IsTutorial)
        {
            bool moveSideways = elapsedTime < RunSettings.TutorialSidewaysDuration;
            instruction = selectedControl switch
            {
                FlightControl.Touch => moveSideways ? "Arrastra a un lado" : "Arrastra hacia arriba",
                FlightControl.Gyroscope => moveSideways ? "Inclina a un lado" : "Inclina para subir",
                _ => moveSideways ? "Muévete a un lado · A / D o ← / →" : "Sube · W o ↑"
            };
        }
        else if (IsPlaying && pursuitPhase == PursuitPhase.Warning)
        {
            instruction = "<color=#FFE27A>¡Embestida! Cambia de trayectoria.</color>";
        }

        hud.ShowInstruction(instruction);
    }

    /// <summary>Indica si hay un botón de vuelo en ese punto de la pantalla.</summary>
    public bool IsFlightButtonUnder(Vector2 position)
    {
        return IsPlaying && flightButtons.Contains(position);
    }

    /// <summary>Actualiza el panel del objetivo.</summary>
    private void RefreshObjectiveHud()
    {
        string progress = objective.IsCompleted ? "COMPLETADO" : GetObjectiveProgressText();
        hud.ShowObjective(objectiveHeader, objective.Title, progress);
    }

    /// <summary>Texto del progreso del objetivo.</summary>
    private string GetObjectiveProgressText()
    {
        return objective.GetProgressText(currentScore, elapsedTime);
    }

    /// <summary>Crea la meta de la etapa actual, que cuenta desde la puntuación y el tiempo de este momento.</summary>
    private void ConfigureRunObjective()
    {
        objectiveHeader = IsTutorial ? "OBJETIVO" : $"ETAPA {completedStages + 1} · {StageName.ToUpperInvariant()}";
        objective = new RunObjective(selectedGameMode, selectedDifficulty, Route[RouteIndex].title, currentScore, elapsedTime);
    }

    /// <summary>Si se cumple el objetivo, pasa de etapa o termina el tutorial.</summary>
    private void EvaluateRunObjective()
    {
        if (!IsPlaying || !objective.TryComplete(currentScore, elapsedTime))
        {
            return;
        }

        if (IsTutorial)
        {
            RefreshObjectiveHud();
            EndGame();
            return;
        }

        // Cada etapa tiene su propia meta. El marcador y el récord son de toda la partida.
        completedStages++;
        ConfigureRunObjective();
        RefreshObjectiveHud();
        effects.ShowObjectiveCompleted(completedStages);
    }

    /// <summary>Efecto y sonido al puntuar.</summary>
    private void PlayScoreFeedback(int amount, bool isNewRecord)
    {
        effects.PlayScore(amount, isNewRecord);
        gameAudio.PlayScore(isNewRecord);
    }

    /// <summary>Añade el ambiente si la escena no lo tiene.</summary>
    private void EnsureEnvironmentStyler()
    {
        if (FindAnyObjectByType<EnvironmentStyler>() != null)
        {
            return;
        }

        gameObject.AddComponent<EnvironmentStyler>();
    }

    /// <summary>Fundido de entrada y cuenta atrás.</summary>
    private IEnumerator SceneIntroRoutine()
    {
        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / transitionDuration);
            SetOverlayAlpha(1f - Mathf.SmoothStep(0f, 1f, progress));
            yield return null;
        }

        SetOverlayAlpha(0f);
        yield return CountdownToStart(IsTutorial ? 3 : 1);
    }

    /// <summary>Cambia la opacidad de la capa de transición.</summary>
    private void SetOverlayAlpha(float alpha)
    {
        if (transitionOverlay == null)
        {
            return;
        }

        transitionOverlay.gameObject.SetActive(alpha > 0.001f);
        Color color = transitionOverlay.color;
        color.a = alpha;
        transitionOverlay.color = color;
    }

    /// <summary>Hace latir el número de la cuenta atrás.</summary>
    private void AnimateCountdown()
    {
        if (startText == null || !startText.gameObject.activeSelf)
        {
            return;
        }

        float pulse = 1f + (Mathf.Sin(Time.unscaledTime * countdownPulseSpeed) * (countdownPopScale - 1f));
        startText.transform.localScale = startTextBaseScale * pulse;
    }
}
