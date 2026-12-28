using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    private const string SkinKey = "SelectedSkin";

    private static readonly List<string> SkinNames = new List<string>
    {
        "Clásico",
        "Naranja",
        "Verde",
        "Azul",
        "Negro",
        "Blanco y Negro"
    };

    public Dropdown difficultyDropdown;
    public Dropdown skinDropdown;
    public Dropdown modeDropdown;
    public GameObject startMenu;
    public Text controlStatusText;
    public Text bestScoreText;
    public Text skinPreviewText;
    public Text modePreviewText;
    public Text volumeStatusText;
    public Slider volumeSlider;
    public Toggle muteToggle;
    public Image transitionOverlay;
    public float transitionDuration = 0.35f;
    public float menuIntroDuration = 0.55f;
    public float startButtonPulseAmount = 0.05f;
    public float startButtonPulseSpeed = 2.2f;
    public float previewFloatAmount = 4f;
    public float previewFloatSpeed = 1.8f;
    public Button startButton;
    public Button controlButton;

    private FlightControl selectedControl;
    private bool isTransitioning;
    private Vector3 startButtonBaseScale;
    private RectTransform[] floatingPreviewRects;
    private Vector2[] floatingPreviewBasePositions;
    private CanvasGroup startMenuCanvasGroup;

    void Start()
    {
        EnsureEnvironmentStyler();

        if (difficultyDropdown != null)
        {
            difficultyDropdown.SetValueWithoutNotify(RunSettings.Difficulty);
            difficultyDropdown.onValueChanged.AddListener(OnDifficultyChanged);
        }

        SetupSkinDropdown();
        SetupModeDropdown();
        SetupAudioControls();

        selectedControl = RunSettings.Control;
        UpdateControlStatusText();
        UpdateBestScoreText();
        UpdateSkinPreviewText();
        ApplySelectedSkinPreview();
        UpdateModePreviewText();
        UpdateVolumeStatusText();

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

        CacheFloatingPreviewTexts();

        if (startButton != null)
        {
            startButton.onClick.RemoveListener(StartGame);
            startButton.onClick.AddListener(StartGame);
            startButtonBaseScale = startButton.transform.localScale;
        }

        SetOverlayAlpha(1f);
        StartCoroutine(IntroRoutine());
    }

    void Update()
    {
        AnimateStartButton();
        AnimatePreviewTexts();
    }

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
        int selectedSkin = skinDropdown != null ? skinDropdown.value : PlayerPrefs.GetInt(SkinKey, 0);
        RunSettings.SelectDifficulty(difficultyIndex);
        RunSettings.SelectControl(selectedControl);
        RunSettings.SelectMode(SelectedMode);
        PlayerPrefs.SetInt(SkinKey, selectedSkin);
        PlayerPrefs.Save();

        isTransitioning = true;
        SceneManager.LoadScene("GameScene");
    }

    public void ToggleControlMode()
    {
        do
        {
            selectedControl = (FlightControl)(((int)selectedControl + 1) % 3);
        }
        while ((selectedControl == FlightControl.Touch && !RunSettings.TouchAvailable) ||
               (selectedControl == FlightControl.Gyroscope && !RunSettings.GyroscopeAvailable));

        RunSettings.SelectControl(selectedControl);
        PlayerPrefs.Save();
        UpdateControlStatusText();
    }

    public void OnSkinChanged()
    {
        if (skinDropdown == null)
        {
            return;
        }

        PlayerPrefs.SetInt(SkinKey, skinDropdown.value);
        PlayerPrefs.Save();
        UpdateSkinPreviewText();
        ApplySelectedSkinPreview();
    }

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

    public void OnVolumeChanged()
    {
        if (volumeSlider == null)
        {
            return;
        }

        GameAudioSettings.SetMasterVolume(volumeSlider.value);
        UpdateVolumeStatusText();
    }

    public void OnMuteChanged()
    {
        if (muteToggle == null)
        {
            return;
        }

        GameAudioSettings.SetMuted(muteToggle.isOn);
        UpdateVolumeStatusText();
    }

    private void CacheFloatingPreviewTexts()
    {
        List<RectTransform> rects = new List<RectTransform>();

        AddPreviewRect(rects, bestScoreText);
        AddPreviewRect(rects, skinPreviewText);
        AddPreviewRect(rects, modePreviewText);

        floatingPreviewRects = rects.ToArray();
        floatingPreviewBasePositions = new Vector2[floatingPreviewRects.Length];

        for (int i = 0; i < floatingPreviewRects.Length; i++)
        {
            floatingPreviewBasePositions[i] = floatingPreviewRects[i].anchoredPosition;
        }
    }

    private void AddPreviewRect(List<RectTransform> rects, Text textComponent)
    {
        if (textComponent != null)
        {
            RectTransform rect = textComponent.rectTransform;
            if (rect != null)
            {
                rects.Add(rect);
            }
        }
    }

    private void SetupSkinDropdown()
    {
        if (skinDropdown == null)
        {
            return;
        }

        int selectedSkin = Mathf.Clamp(PlayerPrefs.GetInt(SkinKey, 0), 0, SkinNames.Count - 1);

        if (skinDropdown.options.Count != SkinNames.Count)
        {
            skinDropdown.ClearOptions();
            skinDropdown.AddOptions(SkinNames);
        }

        skinDropdown.onValueChanged.RemoveListener(OnSkinDropdownValueChanged);
        skinDropdown.SetValueWithoutNotify(selectedSkin);
        skinDropdown.onValueChanged.AddListener(OnSkinDropdownValueChanged);
    }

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

    private void SetupAudioControls()
    {
        GameAudioSettings.Apply();

        if (volumeSlider != null)
        {
            volumeSlider.onValueChanged.RemoveListener(OnVolumeSliderValueChanged);
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.value = GameAudioSettings.GetMasterVolume();
            volumeSlider.onValueChanged.AddListener(OnVolumeSliderValueChanged);
        }

        if (muteToggle != null)
        {
            muteToggle.onValueChanged.RemoveListener(OnMuteToggleValueChanged);
            muteToggle.isOn = GameAudioSettings.GetMuted();
            muteToggle.onValueChanged.AddListener(OnMuteToggleValueChanged);
        }
    }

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

    private void EnsureEnvironmentStyler()
    {
        if (FindAnyObjectByType<EnvironmentStyler>() != null)
        {
            return;
        }

        gameObject.AddComponent<EnvironmentStyler>();
    }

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

    private FlightMode SelectedMode => modeDropdown != null ? (FlightMode)modeDropdown.value : RunSettings.Mode;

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

    private void UpdateSkinPreviewText()
    {
        if (skinPreviewText != null)
        {
            int selectedSkin = skinDropdown != null ? skinDropdown.value : PlayerPrefs.GetInt(SkinKey, 0);
            selectedSkin = Mathf.Clamp(selectedSkin, 0, SkinNames.Count - 1);
            skinPreviewText.text = "Skin: " + SkinNames[selectedSkin];
        }
    }

    private void ApplySelectedSkinPreview()
    {
        int selectedSkin = skinDropdown != null ? skinDropdown.value : PlayerPrefs.GetInt(SkinKey, 0);
        selectedSkin = Mathf.Clamp(selectedSkin, 0, SkinNames.Count - 1);

        DroneSkinController[] skinControllers = FindObjectsByType<DroneSkinController>(FindObjectsInactive.Include);
        for (int i = 0; i < skinControllers.Length; i++)
        {
            if (skinControllers[i] != null)
            {
                skinControllers[i].ApplySkin(selectedSkin);
            }
        }

        GameObject previewDrone = GameObject.Find("Drone Primary");
        if (previewDrone != null && previewDrone.GetComponent<DroneSkinController>() == null)
        {
            previewDrone.AddComponent<DroneSkinController>().ApplySkin(selectedSkin);
        }
    }

    private void UpdateModePreviewText()
    {
        if (modePreviewText != null)
        {
            modePreviewText.text = "Modo: " + RunSettings.ModeNames[(int)SelectedMode];
        }
    }

    private void UpdateVolumeStatusText()
    {
        if (volumeStatusText == null)
        {
            return;
        }

        volumeStatusText.text = GameAudioSettings.GetStatusText();
        GameAudioSettings.ShowMutedState(volumeSlider, volumeStatusText);
    }

    private void OnSkinDropdownValueChanged(int value)
    {
        OnSkinChanged();
    }

    private void OnModeDropdownValueChanged(int value)
    {
        OnModeChanged();
    }

    private void OnDifficultyChanged(int value)
    {
        UpdateBestScoreText();
    }

    private void OnVolumeSliderValueChanged(float value)
    {
        // Mover la barra quita el silencio.
        if (muteToggle != null)
        {
            muteToggle.isOn = false;
        }

        OnVolumeChanged();
    }

    private void OnMuteToggleValueChanged(bool value)
    {
        OnMuteChanged();
    }

    private IEnumerator IntroRoutine()
    {
        float elapsed = 0f;

        while (elapsed < menuIntroDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / menuIntroDuration);
            float eased = Mathf.SmoothStep(0f, 1f, progress);

            SetOverlayAlpha(1f - eased);
            if (startMenuCanvasGroup != null)
            {
                startMenuCanvasGroup.alpha = eased;
            }

            yield return null;
        }

        SetOverlayAlpha(0f);
        if (startMenuCanvasGroup != null)
        {
            startMenuCanvasGroup.alpha = 1f;
            startMenuCanvasGroup.interactable = true;
            startMenuCanvasGroup.blocksRaycasts = true;
        }
    }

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

            SetOverlayAlpha(eased);
            yield return null;
        }

        SceneManager.LoadScene(sceneName);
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

    private void AnimateStartButton()
    {
        if (startButton == null || isTransitioning)
        {
            return;
        }

        float pulse = 1f + (Mathf.Sin(Time.unscaledTime * startButtonPulseSpeed) * startButtonPulseAmount);
        startButton.transform.localScale = startButtonBaseScale * pulse;
    }

    private void AnimatePreviewTexts()
    {
        if (floatingPreviewRects == null)
        {
            return;
        }

        for (int i = 0; i < floatingPreviewRects.Length; i++)
        {
            if (floatingPreviewRects[i] == null)
            {
                continue;
            }

            float offset = Mathf.Sin((Time.unscaledTime * previewFloatSpeed) + i) * previewFloatAmount;
            floatingPreviewRects[i].anchoredPosition = floatingPreviewBasePositions[i] + new Vector2(0f, offset);
        }
    }
}

public static class GameAudioSettings
{
    private const string MasterVolumeKey = "MasterVolume";
    private const string MutedKey = "Muted";

    public static float GetMasterVolume()
    {
        return PlayerPrefs.GetFloat(MasterVolumeKey, 0.8f);
    }

    public static bool GetMuted()
    {
        return PlayerPrefs.GetInt(MutedKey, 0) == 1;
    }

    public static void SetMasterVolume(float value)
    {
        value = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MasterVolumeKey, value);
        PlayerPrefs.Save();
        Apply();
    }

    public static void SetMuted(bool value)
    {
        PlayerPrefs.SetInt(MutedKey, value ? 1 : 0);
        PlayerPrefs.Save();
        Apply();
    }

    public static string GetStatusText()
    {
        return GetMuted() ? "Silenciado" : Mathf.RoundToInt(GetMasterVolume() * 100f) + "%";
    }

    // Con el sonido silenciado la barra se atenúa y el texto cambia de color.
    public static void ShowMutedState(Slider slider, Graphic statusLabel)
    {
        bool muted = GetMuted();
        if (slider != null)
        {
            if (!slider.TryGetComponent(out CanvasGroup group))
            {
                group = slider.gameObject.AddComponent<CanvasGroup>();
            }

            group.alpha = muted ? 0.35f : 1f;
        }

        if (statusLabel != null)
        {
            statusLabel.color = muted ? new Color(1f, 0.45f, 0.45f, 1f) : new Color(0.72f, 0.79f, 0.9f, 1f);
        }
    }

    public static void Apply()
    {
        AudioListener.volume = GetMuted() ? 0f : GetMasterVolume();
    }
}
