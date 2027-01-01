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
    private int selectedDifficulty;
    private FlightMode selectedGameMode;
    private FlightControl selectedControl;
    private PursuitPhase pursuitPhase;
    private float pursuitRemainingTime;
    private DroneController pilot;
    private Vector3 startTextBaseScale = Vector3.one;
    private RunScore score;
    private StageProgress stages;
    /// <summary>Zona de la etapa actual.</summary>
    internal FlightRegion Region => stages != null ? stages.Region : FlightRegion.City;
    private GameAudio gameAudio;
    private GameMenu menu;
    private GameHud hud;
    private HudEffects effects;
    private FlightButtons flightButtons;

    /// <summary>Obstáculos superados en esta partida.</summary>
    public int CurrentScore => score != null ? score.Current : 0;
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
        score = new RunScore(selectedGameMode, selectedDifficulty);
        stages = new StageProgress(selectedGameMode, selectedDifficulty);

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
        ScreenFade.SetAlpha(transitionOverlay, quickRestart ? 0f : 1f);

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
        if (IsTutorial && stages.IsCompleted)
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
            ? RunMessages.Tutorial(stages.IsCompleted)
            : RunMessages.GameOver(stages.Label, score.ReachedNewRecord, stages.CompletedStages,
                selectedGameMode == FlightMode.Pursuit ? GetObjectiveProgressText() : null,
                score.Current, score.Best, elapsedTime, selectedControl == FlightControl.Keyboard);

        menu.Show(message, false, !IsTutorial);
    }

    /// <summary>Pausa y muestra el estado de la partida.</summary>
    void ShowPauseMenu()
    {
        Time.timeScale = 0f;
        isPaused = true;
        flightButtons.Refresh(IsPlaying);
        RefreshFlightInstruction();

        menu.Show(RunMessages.Pause(IsTutorial, stages.Label, score.Current, GetObjectiveProgressText(),
            score.Best, elapsedTime, selectedControl == FlightControl.Keyboard), true, true);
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

        bool isNewRecord = score.Add(amount);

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
            stages.RecordPursuitEscape();
            EvaluateRunObjective();
        }
    }

    /// <summary>Actualiza los marcadores.</summary>
    private void RefreshHud()
    {
        hud.ShowStats(elapsedTime, score.Current, score.Best);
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
        string progress = stages.IsCompleted ? "COMPLETADO" : GetObjectiveProgressText();
        hud.ShowObjective(stages.Header, stages.Title, progress);
    }

    /// <summary>Texto del progreso del objetivo.</summary>
    private string GetObjectiveProgressText()
    {
        return stages.GetProgressText(score.Current, elapsedTime);
    }

    /// <summary>Si se cumple el objetivo, pasa de etapa o termina el tutorial.</summary>
    private void EvaluateRunObjective()
    {
        if (!IsPlaying || !stages.TryComplete(score.Current, elapsedTime))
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
        stages.Advance(score.Current, elapsedTime);
        RefreshObjectiveHud();
        effects.ShowObjectiveCompleted(stages.CompletedStages);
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
            ScreenFade.SetAlpha(transitionOverlay, 1f - Mathf.SmoothStep(0f, 1f, progress));
            yield return null;
        }

        ScreenFade.SetAlpha(transitionOverlay, 0f);
        yield return CountdownToStart(IsTutorial ? 3 : 1);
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
