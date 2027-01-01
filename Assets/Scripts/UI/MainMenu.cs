using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Menú principal: dificultad, modo, control y arranque de la partida.</summary>
public class MainMenu : MonoBehaviour
{
    [Tooltip("Desplegable de dificultad. Sin él no se puede empezar.")]
    [SerializeField] private Dropdown difficultyDropdown;

    [Tooltip("Desplegable de modo. Sus opciones se rellenan al empezar.")]
    [SerializeField] private Dropdown modeDropdown;

    [Tooltip("Panel del menú, que aparece con un fundido.")]
    [SerializeField] private GameObject startMenu;

    [Tooltip("Texto del tipo de control elegido.")]
    [SerializeField] private Text controlStatusText;

    [Tooltip("Texto del récord. Se oculta en el tutorial.")]
    [SerializeField] private Text bestScoreText;

    [Tooltip("Texto del modo elegido.")]
    [SerializeField] private Text modePreviewText;

    [Tooltip("Imagen a pantalla completa usada para el fundido de entrada.")]
    [SerializeField] private Image transitionOverlay;

    [Tooltip("Segundos del fundido de salida.")]
    [SerializeField] private float transitionDuration = 0.35f;

    [Tooltip("Segundos que tarda el menú en aparecer.")]
    [SerializeField] private float menuIntroDuration = 0.55f;

    [Tooltip("Cuánto crece y encoge el botón Empezar. 0 lo deja quieto.")]
    [SerializeField] private float startButtonPulseAmount = 0.05f;

    [Tooltip("Rapidez del latido del botón Empezar.")]
    [SerializeField] private float startButtonPulseSpeed = 2.2f;

    [Tooltip("Cuánto suben y bajan los textos de récord, skin y modo.")]
    [SerializeField] private float previewFloatAmount = 4f;

    [Tooltip("Rapidez con la que flotan esos textos.")]
    [SerializeField] private float previewFloatSpeed = 1.8f;

    [Tooltip("Botón Empezar.")]
    [SerializeField] private Button startButton;

    [Tooltip("Botón para cambiar de control. Solo se ve si hay pantalla táctil o sensor.")]
    [SerializeField] private Button controlButton;

    [Tooltip("Botón de la rueda que abre los ajustes. Sin él no hay ventana de ajustes.")]
    [SerializeField] private Button settingsButton;

    [Tooltip("Fondo del menú. La ventana de ajustes copia su color.")]
    [SerializeField] private Image menuBackdrop;

    private SettingsPanel settingsPanel;

    private FlightControl selectedControl;
    private bool isTransitioning;
    private MenuAnimations animations;
    private CanvasGroup startMenuCanvasGroup;
    private MenuSkinSelector skinSelector;

    /// <summary>Panel del menú.</summary>
    public GameObject StartMenu => startMenu;

    /// <summary>Texto del control elegido.</summary>
    public Text ControlStatusText => controlStatusText;

    /// <summary>Botón Empezar.</summary>
    public Button StartButton => startButton;

    /// <summary>Botón de ajustes.</summary>
    public Button SettingsButton => settingsButton;

    /// <summary>Fondo del menú.</summary>
    public Image MenuBackdrop => menuBackdrop;

    /// <summary>Carga lo guardado, conecta los controles y hace aparecer el menú.</summary>
    void Start()
    {
        EnvironmentStyler environment = FindAnyObjectByType<EnvironmentStyler>();
        if (environment == null)
        {
            environment = gameObject.AddComponent<EnvironmentStyler>();
        }
        if (settingsButton != null)
        {
            settingsPanel = new SettingsPanel(this, environment);
            settingsButton.onClick.AddListener(settingsPanel.Open);
        }

        if (difficultyDropdown != null)
        {
            difficultyDropdown.SetValueWithoutNotify(RunSettings.Difficulty);
            difficultyDropdown.onValueChanged.AddListener(OnDifficultyChanged);
        }

        if (!TryGetComponent(out skinSelector))
        {
            skinSelector = gameObject.AddComponent<MenuSkinSelector>();
        }

        skinSelector.Initialize();
        SetupModeDropdown();
        GameAudioSettings.Apply();

        selectedControl = RunSettings.Control;
        UpdateControlStatusText();
        UpdateBestScoreText();
        UpdateModePreviewText();

        SetupMenuCanvasGroup();
        CanvasScaler scaler = startMenu != null ? startMenu.GetComponentInParent<CanvasScaler>() : null;
        if (RunSettings.UseMobileLayout && scaler != null)
        {
            scaler.referenceResolution = new Vector2(960f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        if (controlButton != null)
        {
            controlButton.onClick.AddListener(ToggleControlMode);
            controlButton.gameObject.SetActive(RunSettings.TouchAvailable || RunSettings.GyroscopeAvailable);
        }


        if (startButton != null)
        {
            startButton.onClick.RemoveListener(StartGame);
            startButton.onClick.AddListener(StartGame);
        }

        animations = new MenuAnimations(startButton, bestScoreText, skinSelector.PreviewText, modePreviewText);

        ScreenFade.SetAlpha(transitionOverlay, 1f);
        StartCoroutine(IntroRoutine());
    }

    /// <summary>Atiende el teclado de los ajustes o anima el menú.</summary>
    void Update()
    {
        if (settingsPanel != null && settingsPanel.IsOpen)
        {
            settingsPanel.HandleKeyboard();
            return;
        }

        if (!isTransitioning)
        {
            animations.PulseButton(startButtonPulseSpeed, startButtonPulseAmount);
        }

        animations.FloatTexts(previewFloatSpeed, previewFloatAmount);
    }

    /// <summary>Guarda la elección y carga la partida.</summary>
    public void StartGame()
    {
        if (isTransitioning)
        {
            return;
        }

        if (difficultyDropdown == null)
        {
            Debug.LogError("No hay un Dropdown de dificultad asignado.");
            return;
        }

        int difficultyIndex = difficultyDropdown.value;
        int selectedSkin = skinSelector.SelectedSkin;
        RunSettings.SelectDifficulty(difficultyIndex);
        RunSettings.SelectControl(selectedControl);
        RunSettings.SelectMode(SelectedMode);
        PlayerPrefs.SetInt(DroneSkinController.SkinKey, selectedSkin);
        PlayerPrefs.Save();

        isTransitioning = true;
        SceneManager.LoadScene("GameScene");
    }

    /// <summary>Pasa al siguiente control disponible en este dispositivo.</summary>
    public void ToggleControlMode() => CycleControl(1);

    /// <summary>Cambia de control saltando los que no existen en este dispositivo y lo guarda.</summary>
    /// <param name="direction">1 avanza y -1 retrocede.</param>
    internal void CycleControl(int direction)
    {
        do
        {
            selectedControl = (FlightControl)(((int)selectedControl + direction + 3) % 3);
        }
        while ((selectedControl == FlightControl.Touch && !RunSettings.TouchAvailable) ||
               (selectedControl == FlightControl.Gyroscope && !RunSettings.GyroscopeAvailable));

        RunSettings.SelectControl(selectedControl);
        PlayerPrefs.Save();
        UpdateControlStatusText();
    }

    /// <summary>Guarda el modo y actualiza su texto y el récord.</summary>
    public void OnModeChanged()
    {
        if (modeDropdown == null)
        {
            return;
        }

        RunSettings.SelectMode(SelectedMode);
        PlayerPrefs.Save();
        UpdateModePreviewText();
        UpdateBestScoreText();
    }

    /// <summary>Rellena el desplegable de modos.</summary>
    private void SetupModeDropdown()
    {
        if (modeDropdown == null)
        {
            return;
        }

        FlightMode selectedMode = RunSettings.Mode;
        modeDropdown.onValueChanged.RemoveListener(OnModeDropdownValueChanged);
        modeDropdown.ClearOptions();
        modeDropdown.AddOptions(new List<string>(RunSettings.ModeNames));
        modeDropdown.SetValueWithoutNotify((int)selectedMode);
        modeDropdown.onValueChanged.AddListener(OnModeDropdownValueChanged);
    }

    /// <summary>Prepara el panel para el fundido.</summary>
    private void SetupMenuCanvasGroup()
    {
        if (startMenu == null)
        {
            return;
        }

        startMenuCanvasGroup = startMenu.GetComponent<CanvasGroup>();
        if (startMenuCanvasGroup == null)
        {
            startMenuCanvasGroup = startMenu.AddComponent<CanvasGroup>();
        }

        startMenuCanvasGroup.alpha = 0f;
        startMenuCanvasGroup.interactable = false;
        startMenuCanvasGroup.blocksRaycasts = false;
    }

    /// <summary>Muestra el nombre del control elegido.</summary>
    private void UpdateControlStatusText()
    {
        if (controlStatusText == null)
        {
            return;
        }

        controlStatusText.text = selectedControl switch
        {
            FlightControl.Touch => "Control táctil",
            FlightControl.Gyroscope => "Control por inclinación",
            _ => "Control con teclado"
        };
    }

    /// <summary>Modo elegido en el desplegable.</summary>
    private FlightMode SelectedMode => modeDropdown != null ? (FlightMode)modeDropdown.value : RunSettings.Mode;

    /// <summary>Muestra el récord del modo y dificultad elegidos.</summary>
    private void UpdateBestScoreText()
    {
        bool showRecords = SelectedMode != FlightMode.Tutorial;
        if (difficultyDropdown != null)
        {
            difficultyDropdown.interactable = showRecords;
        }

        if (bestScoreText != null)
        {
            bestScoreText.gameObject.SetActive(showRecords);
            int difficulty = difficultyDropdown != null ? difficultyDropdown.value : RunSettings.Difficulty;
            bestScoreText.text = "Récord: " + RunSettings.GetBestScore(SelectedMode, difficulty);
        }
    }

    /// <summary>Muestra el modo elegido.</summary>
    private void UpdateModePreviewText()
    {
        if (modePreviewText != null)
        {
            modePreviewText.text = "Modo: " + RunSettings.ModeNames[(int)SelectedMode];
        }
    }

    /// <summary>Reacciona al desplegable de modo.</summary>
    private void OnModeDropdownValueChanged(int value)
    {
        OnModeChanged();
    }

    /// <summary>Guarda la dificultad y actualiza el récord.</summary>
    private void OnDifficultyChanged(int value)
    {
        RunSettings.SelectDifficulty(value);
        UpdateBestScoreText();
    }

    /// <summary>Fundido con el que aparece el menú.</summary>
    private IEnumerator IntroRoutine()
    {
        float elapsed = 0f;

        while (elapsed < menuIntroDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / menuIntroDuration);
            float eased = Mathf.SmoothStep(0f, 1f, progress);

            ScreenFade.SetAlpha(transitionOverlay, 1f - eased);
            if (startMenuCanvasGroup != null)
            {
                startMenuCanvasGroup.alpha = eased;
            }

            yield return null;
        }

        ScreenFade.SetAlpha(transitionOverlay, 0f);
        if (startMenuCanvasGroup != null)
        {
            startMenuCanvasGroup.alpha = 1f;
            startMenuCanvasGroup.interactable = true;
            startMenuCanvasGroup.blocksRaycasts = true;
        }
    }

    /// <summary>Funde a negro y carga una escena. Ahora no se usa.</summary>
    private IEnumerator LoadSceneWithFade(string sceneName)
    {
        isTransitioning = true;

        if (startMenuCanvasGroup != null)
        {
            startMenuCanvasGroup.interactable = false;
            startMenuCanvasGroup.blocksRaycasts = false;
        }

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / transitionDuration);
            float eased = Mathf.SmoothStep(0f, 1f, progress);

            if (startMenuCanvasGroup != null)
            {
                startMenuCanvasGroup.alpha = 1f - eased;
            }

            ScreenFade.SetAlpha(transitionOverlay, eased);
            yield return null;
        }

        SceneManager.LoadScene(sceneName);
    }

}
