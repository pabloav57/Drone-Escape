using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class GameController : MonoBehaviour
{
    private const int PursuitEscapeTarget = 3;
    private static int restartBuildIndex = -1;

    public GameObject startMenu;
    public TextMeshProUGUI startText;
    public TextMeshProUGUI gameOverText;
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI bestScoreText;
    public TextMeshProUGUI gameModeText;
    public Button restartButton;
    public Button exitButton;
    public Button resumeButton;
    public Button mainMenuButton;
    public Slider volumeSlider;
    public Toggle muteToggle;
    public GameObject gameOverMenu;
    public Transform drone;
    public Image transitionOverlay;
    public string mainMenuSceneName = "MainScene";
    public float transitionDuration = 0.3f;
    public float countdownPopScale = 1.2f;
    public float countdownPulseSpeed = 8f;
    public float menuFadeDuration = 0.25f;
    public float scorePopScale = 1.18f;
    public float scorePopDuration = 0.18f;
    public AudioClip gameStartClip;
    public AudioClip gameOverClip;
    [Range(0f, 1f)] public float gameStartVolume = 0.75f;
    [Range(0f, 1f)] public float gameOverVolume = 0.85f;

    private float elapsedTime;
    private bool isGameOver;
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
    private int pursuitEscapes;
    private CanvasGroup gameOverCanvasGroup;
    private Image gameOverCard;
    private GameObject audioControls;
    private Image hudLeftPanel;
    private Image hudRightPanel;
    private Image impactFlashImage;
    private TextMeshProUGUI scorePopupText;
    private TextMeshProUGUI recordPopupText;
    private TextMeshProUGUI objectiveText;
    private TextMeshProUGUI objectivePopupText;
    private TextMeshProUGUI flightInstructionText;
    private Button pauseButton;
    private Button recenterButton;
    private Vector3 startTextBaseScale = Vector3.one;
    private Vector3 scoreTextBaseScale = Vector3.one;
    private Vector3 bestScoreTextBaseScale = Vector3.one;
    private bool reachedNewRecord;
    private bool objectiveCompleted;
    private int objectiveScoreTarget;
    private float objectiveTimeTarget;
    private string objectiveTitle;
    private Coroutine scorePulseRoutine;
    private Coroutine scorePopupRoutine;
    private Coroutine impactFlashRoutine;
    private Coroutine objectivePopupRoutine;
    private Coroutine menuFadeRoutine;
    private AudioSource feedbackAudioSource;
    private AudioClip scoreBlipClip;
    private AudioClip recordBlipClip;

    public int CurrentScore => currentScore;
    public bool IsPlaying => !isGameOver && !isPaused && !isTransitioning;
    private bool IsTutorial => selectedGameMode == FlightMode.Tutorial;

#if UNITY_EDITOR
    private void OnValidate()
    {
        AutoAssignFeedbackClips();
    }
#endif

    void Start()
    {
        GameAudioSettings.Apply();
        AutoAssignFeedbackClips();
        EnsureEnvironmentStyler();
        selectedDifficulty = RunSettings.Difficulty;
        selectedGameMode = RunSettings.Mode;
        selectedControl = RunSettings.Control;
        if (!IsTutorial)
        {
            bestScore = RunSettings.GetBestScore(selectedGameMode, selectedDifficulty);
        }
        ConfigureRunObjective();

        RegisterButtonCallbacks();
        ConfigureHudPresentation();
        SetupMenuCanvasGroup();
        ConfigureGameOverPresentation();
        HideMenus();
        RefreshHud();
        int buildIndex = SceneManager.GetActiveScene().buildIndex;
        bool quickRestart = restartBuildIndex >= 0 && restartBuildIndex == buildIndex;
        restartBuildIndex = -1;
        SetOverlayAlpha(quickRestart ? 0f : 1f);

        if (startText != null)
        {
            startTextBaseScale = startText.transform.localScale;
        }

        if (scoreText != null)
        {
            scoreTextBaseScale = scoreText.transform.localScale;
        }

        if (bestScoreText != null)
        {
            bestScoreTextBaseScale = bestScoreText.transform.localScale;
        }

        Time.timeScale = 0f;
        StartCoroutine(quickRestart ? CountdownToStart(1) : SceneIntroRoutine());
    }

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

        if (isGameOver && keyboard != null &&
            (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
        {
            RestartGame();
        }

        AnimateCountdown();
        UpdateFlightButtons();
    }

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
        PlayGameStartSound();
    }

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

    public void EndGame()
    {
        if (isGameOver)
        {
            return;
        }

        isGameOver = true;
        isPaused = true;
        if (IsTutorial && objectiveCompleted)
        {
            if (feedbackAudioSource != null && recordBlipClip != null)
            {
                feedbackAudioSource.PlayOneShot(recordBlipClip);
            }
        }
        else
        {
            PlayGameOverSound();
        }

        Time.timeScale = 0f;
        UpdateFlightButtons();
        RefreshFlightInstruction();
        ShowGameOverMenu();
    }

    void ShowGameOverMenu()
    {
        if (gameOverMenu != null)
            gameOverMenu.SetActive(true);

        SetAudioControlsVisible(false);

        if (gameOverText != null)
        {
            gameOverText.gameObject.SetActive(true);
            gameOverText.text = IsTutorial
                ? objectiveCompleted
                    ? "<size=54><color=#6DFF9C>Tutorial completado</color></size>"
                    : "<size=54><color=#FF4D5E>Vuelve a intentarlo</color></size>"
                : "<size=54><color=#FF4D5E>Game Over</color></size>\n" +
                "<size=26><color=#AAB6FF>Otra ronda y lo rompes.</color></size>\n\n" +
                (reachedNewRecord ? "<size=28><color=#FFE27A><b>NUEVO RECORD</b></color></size>\n" : "") +
                (objectiveCompleted ? "<size=24><color=#6DFF9C><b>OBJETIVO COMPLETADO</b></color></size>\n" : "") +
                "<size=34>Obstaculos: <color=#FFFFFF>" + currentScore + "</color></size>\n" +
                (selectedGameMode == FlightMode.Pursuit ? "<size=24>" + GetObjectiveProgressText() + "</size>\n" : "") +
                "<size=28>Record: <color=#FFE27A>" + bestScore + "</color></size>\n" +
                "<size=24>Tiempo: " + elapsedTime.ToString("F2") + "s</size>\n\n" +
                (selectedControl == FlightControl.Keyboard ? "<size=22><color=#BFC7D8>Espacio o Enter para reiniciar</color></size>" : "");
        }

        if (resumeButton != null)
            resumeButton.gameObject.SetActive(false);

        if (restartButton != null)
            restartButton.gameObject.SetActive(true);

        if (exitButton != null)
            exitButton.gameObject.SetActive(!IsTutorial);

        if (mainMenuButton != null)
            mainMenuButton.gameObject.SetActive(true);

        StartMenuFade(1f);
    }

    void ShowPauseMenu()
    {
        Time.timeScale = 0f;
        isPaused = true;
        UpdateFlightButtons();
        RefreshFlightInstruction();

        if (gameOverMenu != null)
            gameOverMenu.SetActive(true);

        SetAudioControlsVisible(true);

        if (gameOverText != null)
        {
            gameOverText.gameObject.SetActive(true);
            gameOverText.text =
                "<size=54><color=#FFE27A>Pausa</color></size>\n" +
                "<size=26><color=#AAB6FF>Respira, ajusta y sigue.</color></size>\n\n" +
                (IsTutorial ? "" : "<size=34>Obstaculos: <color=#FFFFFF>" + currentScore + "</color></size>\n") +
                "<size=24>Objetivo: <color=#6DFF9C>" + GetObjectiveProgressText() + "</color></size>\n" +
                (IsTutorial ? "" : "<size=28>Record: <color=#FFE27A>" + bestScore + "</color></size>\n") +
                "<size=24>Tiempo: " + elapsedTime.ToString("F2") + "s</size>\n\n" +
                (selectedControl == FlightControl.Keyboard ? "<size=22><color=#BFC7D8>ESC para reanudar</color></size>" : "");
        }

        if (resumeButton != null)
            resumeButton.gameObject.SetActive(true);

        if (restartButton != null)
            restartButton.gameObject.SetActive(true);

        if (exitButton != null)
            exitButton.gameObject.SetActive(true);

        if (mainMenuButton != null)
            mainMenuButton.gameObject.SetActive(true);

        StartMenuFade(1f);
    }

    void ResumeGame()
    {
        if (isGameOver || isCountingDown || isTransitioning || !isPaused)
        {
            return;
        }

        Time.timeScale = 1f;
        isPaused = false;
        StartMenuFade(0f);
        RefreshHud();
    }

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

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void ResumeGameFromButton()
    {
        ResumeGame();
    }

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

    public void PlayImpactFeedback(Vector3 worldPosition)
    {
        CreateImpactParticles(worldPosition);

        if (impactFlashRoutine != null)
        {
            StopCoroutine(impactFlashRoutine);
        }

        impactFlashRoutine = StartCoroutine(ImpactFlashRoutine());
    }

    internal void SetPursuitStatus(PursuitPhase phase, float remainingTime)
    {
        pursuitPhase = phase;
        pursuitRemainingTime = Mathf.Max(0f, remainingTime);
    }

    internal void RecordPursuitEscape()
    {
        if (IsPlaying && selectedGameMode == FlightMode.Pursuit)
        {
            pursuitEscapes++;
            EvaluateRunObjective();
        }
    }

    private void RefreshHud()
    {
        if (timerText != null)
        {
            timerText.text = "<size=18><color=#AEB8C8>TIEMPO</color></size>\n<size=30><b>" + elapsedTime.ToString("F1") + "s</b></size>";
        }

        if (scoreText != null)
        {
            scoreText.text = "<size=18><color=#AEB8C8>OBSTACULOS</color></size>\n<size=34><b>" + currentScore + "</b></size>";
        }

        if (bestScoreText != null)
        {
            bestScoreText.text = "<size=18><color=#AEB8C8>RECORD</color></size>\n<size=26><color=#FFE27A><b>" + bestScore + "</b></color></size>";
        }

        if (gameModeText != null)
        {
            string mode = RunSettings.ModeNames[(int)selectedGameMode];
            string status = "";
            if (selectedGameMode == FlightMode.Pursuit)
            {
                int seconds = Mathf.CeilToInt(pursuitRemainingTime);
                status = pursuitPhase switch
                {
                    PursuitPhase.Warning => $"\n<size=20><color=#FFE27A>Embestida en {seconds} s</color></size>",
                    PursuitPhase.Active => $"\n<size=20><color=#FF6475>En persecución · {seconds} s</color></size>",
                    PursuitPhase.Respite => $"\n<size=20><color=#6DFF9C>Tregua · {seconds} s</color></size>",
                    _ => ""
                };
            }

            gameModeText.text = "<size=18><color=#AEB8C8>MODO</color></size>\n<size=24><b>" + mode + "</b></size>" + status;
        }

        RefreshFlightInstruction();
        RefreshObjectiveHud();
    }

    private void ConfigureHudPresentation()
    {
        Canvas parentCanvas = FindAnyObjectByType<Canvas>();
        Transform hudParent = parentCanvas != null ? parentCanvas.transform : transform;
        if (RunSettings.UseMobileLayout && parentCanvas != null && parentCanvas.TryGetComponent(out CanvasScaler mobileScaler))
        {
            mobileScaler.referenceResolution = new Vector2(1080f, 720f);
            mobileScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        hudLeftPanel = CreateHudPanel("HudLeftPanel", hudParent, new Vector2(16f, -16f), new Vector2(230f, IsTutorial ? 86f : 245f), TextAnchor.UpperLeft);
        hudRightPanel = CreateHudPanel("HudRightPanel", hudParent, new Vector2(-16f, -16f), new Vector2(170f, 86f), TextAnchor.UpperRight);

        StyleHudText(scoreText, new Vector2(18f, -18f), new Vector2(190f, 66f), TextAlignmentOptions.TopLeft);
        StyleHudText(bestScoreText, new Vector2(18f, -92f), new Vector2(190f, 58f), TextAlignmentOptions.TopLeft);
        StyleHudText(gameModeText, new Vector2(18f, IsTutorial ? -18f : -156f), new Vector2(200f, 78f), TextAlignmentOptions.TopLeft);
        StyleHudText(timerText, new Vector2(-18f, -14f), new Vector2(135f, 64f), TextAlignmentOptions.TopRight);
        if (IsTutorial)
        {
            scoreText?.gameObject.SetActive(false);
            bestScoreText?.gameObject.SetActive(false);
        }
        else
        {
            CreateScorePopupText(hudParent);
            CreateRecordPopupText(hudParent);
        }

        CreateObjectiveText(hudParent);
        if (!IsTutorial)
        {
            CreateObjectivePopupText(hudParent);
        }
        CreateFlightInstruction(hudParent);
        ConfigureFlightButtons(hudParent);
        CreateImpactFlashImage(hudParent);
        ConfigureFeedbackAudio();
    }

    private Image CreateHudPanel(string objectName, Transform parent, Vector2 position, Vector2 size, TextAnchor anchor)
    {
        Transform existing = parent.Find(objectName);
        Image panel = existing != null ? existing.GetComponent<Image>() : null;
        if (panel == null)
        {
            GameObject panelObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelObject.transform.SetParent(parent, false);
            panel = panelObject.GetComponent<Image>();
        }

        panel.color = new Color(0.025f, 0.035f, 0.05f, 0.48f);
        panel.raycastTarget = false;

        RectTransform rect = panel.rectTransform;
        if (anchor == TextAnchor.UpperRight)
        {
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
        }
        else
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
        }

        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.SetAsFirstSibling();
        return panel;
    }

    private void StyleHudText(TextMeshProUGUI text, Vector2 position, Vector2 size, TextAlignmentOptions alignment)
    {
        if (text == null)
        {
            return;
        }

        text.fontSize = 24f;
        text.enableAutoSizing = true;
        text.fontSizeMin = 15f;
        text.fontSizeMax = 34f;
        text.color = new Color(0.92f, 0.96f, 1f, 1f);
        text.alignment = alignment;
        text.raycastTarget = false;
        text.lineSpacing = -8f;

        RectTransform rect = text.rectTransform;
        bool rightAligned = alignment == TextAlignmentOptions.TopRight;

        rect.anchorMin = rightAligned ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
        rect.anchorMax = rightAligned ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
        rect.pivot = rightAligned ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private void CreateScorePopupText(Transform parent)
    {
        if (scorePopupText != null || scoreText == null)
        {
            return;
        }

        GameObject popupObject = new GameObject("ScorePopupText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        popupObject.transform.SetParent(parent, false);
        scorePopupText = popupObject.GetComponent<TextMeshProUGUI>();
        scorePopupText.text = "";
        scorePopupText.font = scoreText.font;
        scorePopupText.fontSize = 28f;
        scorePopupText.fontStyle = FontStyles.Bold;
        scorePopupText.alignment = TextAlignmentOptions.TopLeft;
        scorePopupText.color = new Color(0.45f, 1f, 0.68f, 0f);
        scorePopupText.raycastTarget = false;

        RectTransform rect = scorePopupText.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(154f, -38f);
        rect.sizeDelta = new Vector2(150f, 42f);
    }

    private void CreateRecordPopupText(Transform parent)
    {
        if (recordPopupText != null || bestScoreText == null)
        {
            return;
        }

        GameObject popupObject = new GameObject("RecordPopupText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        popupObject.transform.SetParent(parent, false);
        recordPopupText = popupObject.GetComponent<TextMeshProUGUI>();
        recordPopupText.text = "";
        recordPopupText.font = bestScoreText.font;
        recordPopupText.fontSize = 24f;
        recordPopupText.fontStyle = FontStyles.Bold;
        recordPopupText.alignment = TextAlignmentOptions.Center;
        recordPopupText.color = new Color(1f, 0.88f, 0.28f, 0f);
        recordPopupText.raycastTarget = false;

        RectTransform rect = recordPopupText.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -92f);
        rect.sizeDelta = new Vector2(360f, 48f);
    }

    private void CreateObjectiveText(Transform parent)
    {
        if (objectiveText != null)
        {
            return;
        }

        GameObject objectiveObject = new GameObject("ObjectiveText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        objectiveObject.transform.SetParent(parent, false);
        objectiveText = objectiveObject.GetComponent<TextMeshProUGUI>();
        objectiveText.text = "";
        objectiveText.font = scoreText != null ? scoreText.font : null;
        objectiveText.fontSize = 22f;
        objectiveText.fontStyle = FontStyles.Bold;
        objectiveText.enableAutoSizing = true;
        objectiveText.fontSizeMin = 14f;
        objectiveText.fontSizeMax = 24f;
        objectiveText.alignment = TextAlignmentOptions.Center;
        objectiveText.color = new Color(0.92f, 0.96f, 1f, 0.95f);
        objectiveText.raycastTarget = false;

        RectTransform rect = objectiveText.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -18f);
        rect.sizeDelta = new Vector2(520f, 58f);
    }

    private void CreateObjectivePopupText(Transform parent)
    {
        if (objectivePopupText != null)
        {
            return;
        }

        GameObject popupObject = new GameObject("ObjectivePopupText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        popupObject.transform.SetParent(parent, false);
        objectivePopupText = popupObject.GetComponent<TextMeshProUGUI>();
        objectivePopupText.text = "";
        objectivePopupText.font = objectiveText != null ? objectiveText.font : null;
        objectivePopupText.fontSize = 34f;
        objectivePopupText.fontStyle = FontStyles.Bold;
        objectivePopupText.alignment = TextAlignmentOptions.Center;
        objectivePopupText.color = new Color(0.42f, 1f, 0.62f, 0f);
        objectivePopupText.raycastTarget = false;

        RectTransform rect = objectivePopupText.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 120f);
        rect.sizeDelta = new Vector2(560f, 72f);
    }

    private void CreateImpactFlashImage(Transform parent)
    {
        if (impactFlashImage != null)
        {
            return;
        }

        GameObject flashObject = new GameObject("ImpactFlash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        flashObject.transform.SetParent(parent, false);
        flashObject.transform.SetAsLastSibling();
        impactFlashImage = flashObject.GetComponent<Image>();
        impactFlashImage.color = new Color(1f, 0.05f, 0.05f, 0f);
        impactFlashImage.raycastTarget = false;

        RectTransform rect = impactFlashImage.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void CreateFlightInstruction(Transform parent)
    {
        GameObject instruction = new GameObject("FlightInstruction", typeof(RectTransform), typeof(TextMeshProUGUI));
        instruction.transform.SetParent(parent, false);
        flightInstructionText = instruction.GetComponent<TextMeshProUGUI>();
        flightInstructionText.font = objectiveText.font;
        flightInstructionText.fontSize = 28f;
        flightInstructionText.fontStyle = FontStyles.Bold;
        flightInstructionText.alignment = TextAlignmentOptions.Center;
        flightInstructionText.raycastTarget = false;

        RectTransform rect = flightInstructionText.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.73f);
        rect.sizeDelta = new Vector2(620f, 64f);
    }

    private void RefreshFlightInstruction()
    {
        if (flightInstructionText == null)
        {
            return;
        }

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

        if (flightInstructionText.text != instruction)
        {
            flightInstructionText.text = instruction;
        }
    }

    private void ConfigureFlightButtons(Transform parent)
    {
        if (!RunSettings.TouchAvailable && selectedControl != FlightControl.Gyroscope)
        {
            return;
        }

        pauseButton = CreateFlightButton(parent, "PauseFlight", "Pausa");
        pauseButton.onClick.AddListener(TogglePause);
        if (selectedControl == FlightControl.Gyroscope && drone != null && drone.TryGetComponent(out DroneController pilot))
        {
            recenterButton = CreateFlightButton(parent, "RecenterGyroscope", "Recentrar");
            recenterButton.onClick.AddListener(pilot.RecenterGyroscope);
        }

        UpdateFlightButtons();
    }

    private Button CreateFlightButton(Transform parent, string objectName, string label)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = buttonObject.GetComponent<Image>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        GameObject textObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(buttonObject.transform, false);
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = objectiveText.font;
        text.raycastTarget = false;
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.sizeDelta = Vector2.zero;

        StyleMenuButton(button, label, new Color(0.08f, 0.13f, 0.2f, 0.92f));
        text.fontSize = 30f;
        RectTransform rect = (RectTransform)button.transform;
        rect.pivot = Vector2.one;
        rect.sizeDelta = new Vector2(180f, 104f);
        return button;
    }

    private void UpdateFlightButtons()
    {
        if (pauseButton == null)
        {
            return;
        }

        Rect area = Screen.safeArea;
        Vector2 topRight = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
        PositionFlightButton(pauseButton, topRight, new Vector2(-16f, -100f));
        PositionFlightButton(recenterButton, topRight, new Vector2(-16f, -214f));
    }

    private void PositionFlightButton(Button button, Vector2 anchor, Vector2 offset)
    {
        if (button == null)
        {
            return;
        }

        button.gameObject.SetActive(IsPlaying);
        RectTransform rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = offset;
    }

    public bool IsFlightButtonUnder(Vector2 position)
    {
        return IsPlaying && pauseButton != null &&
            (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)pauseButton.transform, position) ||
             (recenterButton != null && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)recenterButton.transform, position)));
    }

    private void ConfigureRunObjective()
    {
        int difficultyBonus = Mathf.Max(0, selectedDifficulty) * 10;

        switch (selectedGameMode)
        {
            case FlightMode.Tutorial:
                objectiveTimeTarget = RunSettings.TutorialDuration;
                objectiveTitle = "Completa el recorrido";
                break;
            case FlightMode.Zen:
                objectiveScoreTarget = 40 + difficultyBonus;
                objectiveTimeTarget = 75f;
                objectiveTitle = "Vuelo limpio";
                break;
            case FlightMode.Rush:
                objectiveScoreTarget = 35 + difficultyBonus;
                objectiveTimeTarget = 45f;
                objectiveTitle = "Ruta express";
                break;
            case FlightMode.Pursuit:
                objectiveTitle = "Escapa del perseguidor";
                break;
            default:
                objectiveScoreTarget = 50 + difficultyBonus;
                objectiveTimeTarget = 60f;
                objectiveTitle = "Supera la ciudad";
                break;
        }
    }

    private void RefreshObjectiveHud()
    {
        if (objectiveText == null)
        {
            return;
        }

        string statusColor = objectiveCompleted ? "#6DFF9C" : "#AAB6FF";
        string status = objectiveCompleted ? "COMPLETADO" : GetObjectiveProgressText();
        objectiveText.text = "<size=16><color=#AEB8C8>OBJETIVO</color></size>\n" +
                             "<color=" + statusColor + ">" + objectiveTitle + " - " + status + "</color>";
    }

    private string GetObjectiveProgressText()
    {
        if (selectedGameMode == FlightMode.Pursuit)
        {
            return $"{Mathf.Min(pursuitEscapes, PursuitEscapeTarget)}/{PursuitEscapeTarget} persecuciones superadas";
        }

        int shownTime = Mathf.FloorToInt(Mathf.Min(elapsedTime, objectiveTimeTarget));
        if (IsTutorial)
        {
            return $"{shownTime}/{objectiveTimeTarget:0} s";
        }

        return currentScore + "/" + objectiveScoreTarget + " obstaculos  |  " + shownTime + "/" + Mathf.FloorToInt(objectiveTimeTarget) + "s";
    }

    private void EvaluateRunObjective()
    {
        if (objectiveCompleted)
        {
            return;
        }

        bool goalReached = selectedGameMode switch
        {
            FlightMode.Pursuit => pursuitEscapes >= PursuitEscapeTarget,
            FlightMode.Tutorial => elapsedTime >= objectiveTimeTarget,
            _ => currentScore >= objectiveScoreTarget || elapsedTime >= objectiveTimeTarget
        };
        if (goalReached)
        {
            objectiveCompleted = true;
            RefreshObjectiveHud();
            if (IsTutorial)
            {
                EndGame();
            }
            else
            {
                ShowObjectiveCompletedPopup();
            }
        }
    }

    private void ShowObjectiveCompletedPopup()
    {
        if (objectivePopupText == null)
        {
            return;
        }

        if (objectivePopupRoutine != null)
        {
            StopCoroutine(objectivePopupRoutine);
        }

        objectivePopupRoutine = StartCoroutine(ObjectivePopupRoutine());
    }

    private IEnumerator ObjectivePopupRoutine()
    {
        objectivePopupText.text = "OBJETIVO COMPLETADO";
        RectTransform rect = objectivePopupText.rectTransform;
        Vector2 startPosition = new Vector2(0f, 110f);
        Vector2 endPosition = new Vector2(0f, 145f);
        float duration = 1.4f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            rect.anchoredPosition = Vector2.Lerp(startPosition, endPosition, progress);
            Color color = objectivePopupText.color;
            color.a = progress < 0.7f ? 1f : Mathf.Lerp(1f, 0f, (progress - 0.7f) / 0.3f);
            objectivePopupText.color = color;
            objectivePopupText.transform.localScale = Vector3.one * (1f + Mathf.Sin(progress * Mathf.PI) * 0.08f);
            yield return null;
        }

        objectivePopupText.text = "";
        objectivePopupText.transform.localScale = Vector3.one;
        rect.anchoredPosition = startPosition;
        Color finalColor = objectivePopupText.color;
        finalColor.a = 0f;
        objectivePopupText.color = finalColor;
        objectivePopupRoutine = null;
    }

    private IEnumerator ImpactFlashRoutine()
    {
        if (impactFlashImage == null)
        {
            yield break;
        }

        float duration = 0.28f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            Color color = impactFlashImage.color;
            color.a = Mathf.Lerp(0.32f, 0f, Mathf.SmoothStep(0f, 1f, progress));
            impactFlashImage.color = color;
            yield return null;
        }

        Color clear = impactFlashImage.color;
        clear.a = 0f;
        impactFlashImage.color = clear;
        impactFlashRoutine = null;
    }

    private void CreateImpactParticles(Vector3 worldPosition)
    {
        GameObject particlesObject = new GameObject("DroneImpactParticles");
        particlesObject.transform.position = worldPosition;

        ParticleSystem particles = particlesObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = particles.main;
        main.playOnAwake = false;
        main.duration = 0.45f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.18f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.35f, 0.15f, 1f), new Color(0.45f, 0.9f, 1f, 1f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 42) });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.35f;

        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
        velocity.y = new ParticleSystem.MinMaxCurve(-1.5f, 2.5f);
        velocity.z = new ParticleSystem.MinMaxCurve(-2.5f, 1.5f);

        ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.38f, 0.14f), 0f),
                new GradientColorKey(new Color(0.48f, 0.9f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = gradient;

        particles.Play();
        Destroy(particlesObject, 1.2f);
    }

    private void ConfigureFeedbackAudio()
    {
        if (feedbackAudioSource == null)
        {
            feedbackAudioSource = GetComponent<AudioSource>();
            if (feedbackAudioSource == null)
            {
                feedbackAudioSource = gameObject.AddComponent<AudioSource>();
            }
        }

        feedbackAudioSource.playOnAwake = false;
        feedbackAudioSource.loop = false;
        feedbackAudioSource.spatialBlend = 0f;
        feedbackAudioSource.volume = 1f;

        scoreBlipClip = CreateToneClip("ScoreBlip", 860f, 0.055f, 0.22f);
        recordBlipClip = CreateToneClip("RecordBlip", 1180f, 0.12f, 0.26f);
    }

    private void AutoAssignFeedbackClips()
    {
#if UNITY_EDITOR
        if (gameStartClip == null)
        {
            gameStartClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/foxboytails-game-start-317318.mp3");
        }

        if (gameOverClip == null)
        {
            gameOverClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/alphix-game-over-417465.mp3");
        }
#endif
    }

    private void PlayGameStartSound()
    {
        if (feedbackAudioSource != null && gameStartClip != null)
        {
            feedbackAudioSource.PlayOneShot(gameStartClip, gameStartVolume);
        }
    }

    private void PlayGameOverSound()
    {
        if (feedbackAudioSource != null && gameOverClip != null)
        {
            feedbackAudioSource.PlayOneShot(gameOverClip, gameOverVolume);
        }
    }

    private AudioClip CreateToneClip(string clipName, float frequency, float duration, float volume)
    {
        const int sampleRate = 44100;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float time = i / (float)sampleRate;
            float progress = i / (float)(sampleCount - 1);
            float envelope = Mathf.Sin(progress * Mathf.PI);
            samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * time) * envelope * volume;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void PlayScoreFeedback(int amount, bool isNewRecord)
    {
        if (scorePulseRoutine != null)
        {
            StopCoroutine(scorePulseRoutine);
        }

        scorePulseRoutine = StartCoroutine(ScorePulseRoutine(isNewRecord));

        if (scorePopupText != null)
        {
            if (scorePopupRoutine != null)
            {
                StopCoroutine(scorePopupRoutine);
            }

            scorePopupRoutine = StartCoroutine(ScorePopupRoutine(amount, isNewRecord));
        }

        if (feedbackAudioSource != null)
        {
            AudioClip clip = isNewRecord ? recordBlipClip : scoreBlipClip;
            if (clip != null)
            {
                feedbackAudioSource.PlayOneShot(clip);
            }
        }
    }

    private IEnumerator ScorePulseRoutine(bool isNewRecord)
    {
        if (scoreText == null)
        {
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < scorePopDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / scorePopDuration);
            float scale = Mathf.Lerp(scorePopScale, 1f, progress);
            scoreText.transform.localScale = scoreTextBaseScale * scale;
            yield return null;
        }

        scoreText.transform.localScale = scoreTextBaseScale;

        if (isNewRecord && bestScoreText != null)
        {
            float recordElapsed = 0f;
            while (recordElapsed < 0.24f)
            {
                recordElapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(recordElapsed / 0.24f);
                float scale = 1f + Mathf.Sin(progress * Mathf.PI) * 0.18f;
                bestScoreText.transform.localScale = bestScoreTextBaseScale * scale;
                yield return null;
            }

            bestScoreText.transform.localScale = bestScoreTextBaseScale;
        }

        scorePulseRoutine = null;
    }

    private IEnumerator ScorePopupRoutine(int amount, bool isNewRecord)
    {
        scorePopupText.text = "+" + amount;
        scorePopupText.color = isNewRecord ? new Color(1f, 0.88f, 0.28f, 1f) : new Color(0.45f, 1f, 0.68f, 1f);

        if (recordPopupText != null && isNewRecord)
        {
            recordPopupText.text = "NUEVO RECORD";
        }

        RectTransform rect = scorePopupText.rectTransform;
        Vector2 startPosition = new Vector2(154f, -38f);
        Vector2 endPosition = startPosition + new Vector2(0f, 28f);
        float duration = isNewRecord ? 0.72f : 0.45f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float fadeProgress = Mathf.SmoothStep(0f, 1f, progress);
            rect.anchoredPosition = Vector2.Lerp(startPosition, endPosition, progress);
            Color color = scorePopupText.color;
            color.a = Mathf.Lerp(1f, 0f, fadeProgress);
            scorePopupText.color = color;

            if (recordPopupText != null && isNewRecord)
            {
                Color recordColor = recordPopupText.color;
                recordColor.a = progress < 0.72f ? 1f : Mathf.Lerp(1f, 0f, (progress - 0.72f) / 0.28f);
                recordPopupText.color = recordColor;
                float scale = 1f + Mathf.Sin(progress * Mathf.PI) * 0.08f;
                recordPopupText.transform.localScale = Vector3.one * scale;
            }

            yield return null;
        }

        scorePopupText.text = "";
        rect.anchoredPosition = startPosition;

        if (recordPopupText != null)
        {
            recordPopupText.text = "";
            recordPopupText.transform.localScale = Vector3.one;
            Color recordColor = recordPopupText.color;
            recordColor.a = 0f;
            recordPopupText.color = recordColor;
        }

        scorePopupRoutine = null;
    }

    // Volumen y silencio bajo los botones de pausa. Los controles asignados en el Inspector tienen prioridad.
    private void CreateAudioControls()
    {
        audioControls = new GameObject("PauseAudioControls", typeof(RectTransform));
        audioControls.transform.SetParent(gameOverMenu.transform, false);
        PlaceInMenu((RectTransform)audioControls.transform, new Vector2(0f, -202f), new Vector2(580f, 32f));

        Color accentColor = new Color(0.38f, 0.84f, 0.58f, 1f);

        if (volumeSlider == null)
        {
            CreateAudioLabel(audioControls.transform, "VOLUMEN", new Vector2(-170f, 0f), 110f);

            GameObject sliderObject = DefaultControls.CreateSlider(new DefaultControls.Resources());
            sliderObject.transform.SetParent(audioControls.transform, false);
            volumeSlider = sliderObject.GetComponent<Slider>();
            PlaceInMenu((RectTransform)sliderObject.transform, new Vector2(0f, 0f), new Vector2(210f, 22f));

            Image background = sliderObject.transform.Find("Background").GetComponent<Image>();
            background.color = new Color(0.16f, 0.22f, 0.32f, 1f);
            volumeSlider.fillRect.GetComponent<Image>().color = accentColor;
        }

        if (muteToggle == null)
        {
            GameObject toggleObject = DefaultControls.CreateToggle(new DefaultControls.Resources());
            toggleObject.transform.SetParent(audioControls.transform, false);
            muteToggle = toggleObject.GetComponent<Toggle>();
            PlaceInMenu((RectTransform)toggleObject.transform, new Vector2(195f, 0f), new Vector2(120f, 20f));
            muteToggle.graphic.color = accentColor;

            toggleObject.transform.Find("Label").gameObject.SetActive(false);
            TextMeshProUGUI label = CreateAudioLabel(toggleObject.transform, "Silenciar", new Vector2(14f, 0f), 90f);
            label.raycastTarget = true;
        }

        // Sin navegación por teclado, para que las flechas no cambien el volumen sin querer.
        Navigation noNavigation = new Navigation { mode = Navigation.Mode.None };
        volumeSlider.navigation = noNavigation;
        muteToggle.navigation = noNavigation;

        volumeSlider.minValue = 0f;
        volumeSlider.maxValue = 1f;
        volumeSlider.onValueChanged.AddListener(GameAudioSettings.SetMasterVolume);
        muteToggle.onValueChanged.AddListener(GameAudioSettings.SetMuted);
    }

    private TextMeshProUGUI CreateAudioLabel(Transform parent, string content, Vector2 position, float width)
    {
        GameObject labelObject = new GameObject("Label " + content, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(parent, false);
        TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
        label.text = content;
        label.fontSize = 18f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Left;
        label.color = new Color(0.72f, 0.79f, 0.9f, 1f);
        label.raycastTarget = false;
        PlaceInMenu(label.rectTransform, position, new Vector2(width, 28f));
        return label;
    }

    private void PlaceInMenu(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private void SetAudioControlsVisible(bool visible)
    {
        if (audioControls == null)
        {
            return;
        }

        if (visible)
        {
            volumeSlider.SetValueWithoutNotify(GameAudioSettings.GetMasterVolume());
            muteToggle.SetIsOnWithoutNotify(GameAudioSettings.GetMuted());
        }

        audioControls.SetActive(visible);
    }

    private void RegisterButtonCallbacks()
    {
        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(RestartGame);
            restartButton.onClick.AddListener(RestartGame);
        }

        if (exitButton != null)
        {
            exitButton.onClick.RemoveListener(ExitGame);
            exitButton.onClick.AddListener(ExitGame);
        }

        if (resumeButton != null)
        {
            resumeButton.onClick.RemoveListener(ResumeGameFromButton);
            resumeButton.onClick.AddListener(ResumeGameFromButton);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
            mainMenuButton.onClick.AddListener(ReturnToMainMenu);
        }
    }

    private void EnsureEnvironmentStyler()
    {
        if (FindAnyObjectByType<EnvironmentStyler>() != null)
        {
            return;
        }

        gameObject.AddComponent<EnvironmentStyler>();
    }

    private void SetupMenuCanvasGroup()
    {
        if (gameOverMenu == null)
        {
            return;
        }

        gameOverCanvasGroup = gameOverMenu.GetComponent<CanvasGroup>();
        if (gameOverCanvasGroup == null)
        {
            gameOverCanvasGroup = gameOverMenu.AddComponent<CanvasGroup>();
        }

        gameOverCanvasGroup.alpha = 0f;
        gameOverCanvasGroup.interactable = false;
        gameOverCanvasGroup.blocksRaycasts = false;
    }

    private void ConfigureGameOverPresentation()
    {
        if (gameOverMenu == null)
        {
            return;
        }

        Image overlay = gameOverMenu.GetComponent<Image>();
        if (overlay != null)
        {
            overlay.color = new Color(0.02f, 0.03f, 0.05f, 0.62f);
        }

        CreateOrUpdateGameOverCard();
        EnsureMainMenuButton();
        ConfigureMenuText();
        ConfigureMenuButtons();
        CreateAudioControls();
    }

    private void CreateOrUpdateGameOverCard()
    {
        Transform existingCard = gameOverMenu.transform.Find("GameOverCard");
        if (existingCard != null)
        {
            gameOverCard = existingCard.GetComponent<Image>();
        }

        if (gameOverCard == null)
        {
            GameObject cardObject = new GameObject("GameOverCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            cardObject.transform.SetParent(gameOverMenu.transform, false);
            cardObject.transform.SetAsFirstSibling();
            gameOverCard = cardObject.GetComponent<Image>();
        }

        gameOverCard.color = new Color(0.035f, 0.045f, 0.065f, 0.9f);
        gameOverCard.raycastTarget = false;

        RectTransform cardRect = gameOverCard.rectTransform;
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = new Vector2(0f, -10f);
        cardRect.sizeDelta = new Vector2(620f, 430f);
    }

    private void ConfigureMenuText()
    {
        if (gameOverText == null)
        {
            return;
        }

        gameOverText.alignment = TextAlignmentOptions.Center;
        gameOverText.color = new Color(0.9f, 0.94f, 1f, 1f);
        gameOverText.fontSize = 30f;
        gameOverText.enableAutoSizing = true;
        gameOverText.fontSizeMin = 18f;
        gameOverText.fontSizeMax = 54f;
        gameOverText.lineSpacing = 8f;
        gameOverText.margin = new Vector4(24f, 12f, 24f, 12f);

        RectTransform textRect = gameOverText.rectTransform;
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = new Vector2(0f, 35f);
        textRect.sizeDelta = new Vector2(540f, 300f);
    }

    private void ConfigureMenuButtons()
    {
        Transform buttonContainer = null;

        if (restartButton != null)
        {
            buttonContainer = restartButton.transform.parent;
        }
        else if (exitButton != null)
        {
            buttonContainer = exitButton.transform.parent;
        }

        RectTransform containerRect = buttonContainer as RectTransform;
        if (containerRect != null)
        {
            containerRect.anchorMin = new Vector2(0.5f, 0.5f);
            containerRect.anchorMax = new Vector2(0.5f, 0.5f);
            containerRect.pivot = new Vector2(0.5f, 0.5f);
            containerRect.anchoredPosition = new Vector2(0f, -150f);
            containerRect.sizeDelta = new Vector2(580f, 58f);

            HorizontalLayoutGroup layout = containerRect.GetComponent<HorizontalLayoutGroup>();
            if (layout != null)
            {
                layout.padding = new RectOffset(0, 0, 0, 0);
                layout.spacing = 14f;
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = true;
            }
        }

        StyleMenuButton(resumeButton, "Reanudar", new Color(0.34f, 0.75f, 1f, 1f));
        StyleMenuButton(restartButton, IsTutorial ? "Repetir" : "Reintentar", new Color(0.38f, 0.84f, 0.58f, 1f));
        StyleMenuButton(mainMenuButton, "Menú", new Color(0.55f, 0.65f, 0.82f, 1f));
        StyleMenuButton(exitButton, "Salir", new Color(0.95f, 0.4f, 0.45f, 1f));
    }

    private void EnsureMainMenuButton()
    {
        if (mainMenuButton != null)
        {
            return;
        }

        Transform buttonParent = restartButton != null ? restartButton.transform.parent : gameOverMenu.transform;
        Transform existing = buttonParent.Find("MainMenuButton");
        if (existing != null)
        {
            mainMenuButton = existing.GetComponent<Button>();
            if (mainMenuButton != null)
            {
                return;
            }
        }

        GameObject buttonObject = new GameObject("MainMenuButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
        buttonObject.transform.SetParent(buttonParent, false);
        mainMenuButton = buttonObject.GetComponent<Button>();

        GameObject labelObject = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(buttonObject.transform, false);
        TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
        label.text = "Menu";
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 22f;
        label.fontStyle = FontStyles.Bold;
        label.color = Color.white;

        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        if (restartButton != null)
        {
            buttonObject.transform.SetSiblingIndex(restartButton.transform.GetSiblingIndex() + 1);
        }

        mainMenuButton.onClick.AddListener(ReturnToMainMenu);
    }

    private void StyleMenuButton(Button button, string label, Color color)
    {
        if (button == null)
        {
            return;
        }

        Image buttonImage = button.GetComponent<Image>();
        if (buttonImage != null)
        {
            buttonImage.color = color;
        }

        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
        colors.pressedColor = Color.Lerp(color, Color.black, 0.12f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(color.r, color.g, color.b, 0.35f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        LayoutElement layoutElement = button.GetComponent<LayoutElement>();
        if (layoutElement == null)
        {
            layoutElement = button.gameObject.AddComponent<LayoutElement>();
        }

        layoutElement.minWidth = 134f;
        layoutElement.preferredWidth = 134f;
        layoutElement.minHeight = 52f;
        layoutElement.preferredHeight = 52f;

        TextMeshProUGUI labelText = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (labelText != null)
        {
            labelText.text = label;
            labelText.color = Color.white;
            labelText.fontSize = 22f;
            labelText.fontStyle = FontStyles.Bold;
            labelText.alignment = TextAlignmentOptions.Center;
        }
    }

    private void HideMenus()
    {
        if (gameOverText != null)
            gameOverText.gameObject.SetActive(false);

        if (restartButton != null)
            restartButton.gameObject.SetActive(false);

        if (exitButton != null)
            exitButton.gameObject.SetActive(false);

        if (resumeButton != null)
            resumeButton.gameObject.SetActive(false);

        if (mainMenuButton != null)
            mainMenuButton.gameObject.SetActive(false);

        if (gameOverCanvasGroup != null)
        {
            gameOverCanvasGroup.alpha = 0f;
            gameOverCanvasGroup.interactable = false;
            gameOverCanvasGroup.blocksRaycasts = false;
        }

        if (gameOverMenu != null)
            gameOverMenu.SetActive(false);

        if (startMenu != null)
            startMenu.SetActive(false);
    }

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

    private void StartMenuFade(float targetAlpha)
    {
        // Solo puede haber un fundido activo: uno anterior podría ocultar el menú recién abierto.
        if (menuFadeRoutine != null)
        {
            StopCoroutine(menuFadeRoutine);
        }

        menuFadeRoutine = StartCoroutine(FadeMenuCanvas(targetAlpha));
    }

    private IEnumerator FadeMenuCanvas(float targetAlpha)
    {
        if (gameOverCanvasGroup == null)
        {
            if (targetAlpha <= 0f)
            {
                HideMenus();
            }

            yield break;
        }

        float initialAlpha = gameOverCanvasGroup.alpha;
        float elapsed = 0f;

        gameOverCanvasGroup.interactable = false;
        gameOverCanvasGroup.blocksRaycasts = false;

        while (elapsed < menuFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / menuFadeDuration);
            gameOverCanvasGroup.alpha = Mathf.Lerp(initialAlpha, targetAlpha, progress);
            yield return null;
        }

        gameOverCanvasGroup.alpha = targetAlpha;
        bool isVisible = targetAlpha > 0.95f;
        gameOverCanvasGroup.interactable = isVisible;
        gameOverCanvasGroup.blocksRaycasts = isVisible;

        if (targetAlpha <= 0f)
        {
            HideMenus();
        }
    }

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
