using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ventana que aparece al pausar y al terminar la partida: texto, botones y controles de volumen.
/// Qué se escribe y qué hace cada botón lo decide <see cref="GameController"/>.
/// </summary>
public class GameMenu : MonoBehaviour
{
    [Header("Ventana")]
    [Tooltip("Panel de la ventana. Sin él no se muestran ni la pausa ni el \"Game Over\".")]
    [SerializeField] private GameObject gameOverMenu;

    [Tooltip("Texto central de la ventana. Su tamaño y posición se ajustan por código al empezar.")]
    [SerializeField] private TextMeshProUGUI gameOverText;

    [Header("Botones")]
    [Tooltip("Botón para reintentar. La fila de botones se coloca en el objeto que lo contiene.")]
    [SerializeField] private Button restartButton;

    [Tooltip("Botón para reanudar; solo se ve en la pausa.")]
    [SerializeField] private Button resumeButton;

    [Tooltip("Botón para volver al menú principal. Si se deja vacío, se crea por código.")]
    [SerializeField] private Button mainMenuButton;

    [Tooltip("Botón para cerrar el juego.")]
    [SerializeField] private Button exitButton;

    [Header("Sonido")]
    [Tooltip("Barra de volumen. Si se deja vacía, se crea por código; si se asigna, se respeta su aspecto.")]
    [SerializeField] private Slider volumeSlider;

    [Tooltip("Casilla de silencio. Si se deja vacía, se crea por código; si se asigna, se respeta su aspecto.")]
    [SerializeField] private Toggle muteToggle;

    [Tooltip("Segundos que tarda la ventana en aparecer y desaparecer. Con 0 es instantáneo.")]
    [SerializeField, Min(0f)] private float menuFadeDuration = 0.25f;

    private CanvasGroup canvasGroup;
    private Image card;
    private GameObject audioControls;
    private TextMeshProUGUI volumeStatusLabel;
    private Coroutine fadeRoutine;

    /// <summary>Prepara la ventana, conecta los botones y la deja oculta. Se llama una vez al empezar.</summary>
    /// <param name="isTutorial">En el tutorial el botón de reintentar pasa a llamarse "Repetir".</param>
    /// <param name="restart">Acción del botón de reintentar.</param>
    /// <param name="resume">Acción del botón de reanudar.</param>
    /// <param name="mainMenu">Acción del botón de menú.</param>
    /// <param name="exit">Acción del botón de salir.</param>
    public void Initialize(bool isTutorial, Action restart, Action resume, Action mainMenu, Action exit)
    {
        if (gameOverMenu != null)
        {
            if (!gameOverMenu.TryGetComponent(out canvasGroup))
            {
                canvasGroup = gameOverMenu.AddComponent<CanvasGroup>();
            }

            SetVisibility(0f, false);

            if (gameOverMenu.TryGetComponent(out Image overlay))
            {
                overlay.color = new Color(0.02f, 0.03f, 0.05f, 0.62f);
            }

            CreateOrUpdateGameOverCard();
            EnsureMainMenuButton();
            ConfigureMenuText();
            ConfigureMenuButtons(isTutorial);
            CreateAudioControls();
        }

        Connect(restartButton, restart);
        Connect(resumeButton, resume);
        Connect(mainMenuButton, mainMenu);
        Connect(exitButton, exit);
        HideImmediately();
    }

    /// <summary>Muestra la ventana con un fundido.</summary>
    /// <param name="message">Texto central, con etiquetas de formato de TextMeshPro.</param>
    /// <param name="isPause">En la pausa se ven "Reanudar" y el volumen.</param>
    /// <param name="canExit">Indica si se ofrece el botón de salir.</param>
    public void Show(string message, bool isPause, bool canExit)
    {
        if (gameOverMenu != null)
        {
            gameOverMenu.SetActive(true);
        }

        SetAudioControlsVisible(isPause);

        if (gameOverText != null)
        {
            gameOverText.gameObject.SetActive(true);
            gameOverText.text = message;
        }

        SetActive(resumeButton, isPause);
        SetActive(restartButton, true);
        SetActive(exitButton, canExit);
        SetActive(mainMenuButton, true);
        StartFade(1f);
    }

    /// <summary>Oculta la ventana con un fundido.</summary>
    public void Hide()
    {
        StartFade(0f);
    }

    /// <summary>Oculta la ventana y sus botones sin fundido.</summary>
    private void HideImmediately()
    {
        if (gameOverText != null)
        {
            gameOverText.gameObject.SetActive(false);
        }

        SetActive(restartButton, false);
        SetActive(exitButton, false);
        SetActive(resumeButton, false);
        SetActive(mainMenuButton, false);
        SetVisibility(0f, false);

        if (gameOverMenu != null)
        {
            gameOverMenu.SetActive(false);
        }
    }

    /// <summary>Empieza un fundido y cancela el anterior.</summary>
    private void StartFade(float targetAlpha)
    {
        // Solo puede haber un fundido activo: uno anterior podría ocultar el menú recién abierto.
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
        }

        fadeRoutine = StartCoroutine(Fade(targetAlpha));
    }

    /// <summary>Cambia la opacidad poco a poco. Usa tiempo sin escalar porque el juego está parado.</summary>
    private IEnumerator Fade(float targetAlpha)
    {
        if (canvasGroup != null)
        {
            float initialAlpha = canvasGroup.alpha;
            float elapsed = 0f;

            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;

            while (elapsed < menuFadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / menuFadeDuration);
                canvasGroup.alpha = Mathf.Lerp(initialAlpha, targetAlpha, progress);
                yield return null;
            }

            SetVisibility(targetAlpha, targetAlpha > 0.95f);
        }

        if (targetAlpha <= 0f)
        {
            HideImmediately();
        }
    }

    /// <summary>Fija la opacidad y si se puede interactuar.</summary>
    private void SetVisibility(float alpha, bool interactive)
    {
        if (canvasGroup == null)
        {
            return;
        }

        canvasGroup.alpha = alpha;
        canvasGroup.interactable = interactive;
        canvasGroup.blocksRaycasts = interactive;
    }

    /// <summary>Muestra u oculta un botón, si existe.</summary>
    private static void SetActive(Button button, bool active)
    {
        if (button != null)
        {
            button.gameObject.SetActive(active);
        }
    }

    /// <summary>Asocia una acción a un botón, si existe.</summary>
    private static void Connect(Button button, Action action)
    {
        if (button != null)
        {
            button.onClick.AddListener(() => action());
        }
    }

    /// <summary>Crea la barra de volumen y la casilla de silencio bajo los botones. Los controles asignados en el Inspector tienen prioridad.</summary>
    private void CreateAudioControls()
    {
        audioControls = new GameObject("PauseAudioControls", typeof(RectTransform));
        audioControls.transform.SetParent(gameOverMenu.transform, false);
        PlaceInMenu((RectTransform)audioControls.transform, new Vector2(0f, -202f), new Vector2(580f, 32f));

        Color accentColor = new Color(0.38f, 0.84f, 0.58f, 1f);

        if (volumeSlider == null)
        {
            CreateAudioLabel(audioControls.transform, "VOLUMEN", new Vector2(-200f, 0f), 110f);

            GameObject sliderObject = DefaultControls.CreateSlider(new DefaultControls.Resources());
            sliderObject.transform.SetParent(audioControls.transform, false);
            volumeSlider = sliderObject.GetComponent<Slider>();
            PlaceInMenu((RectTransform)sliderObject.transform, new Vector2(-45f, 0f), new Vector2(190f, 22f));

            Image background = sliderObject.transform.Find("Background").GetComponent<Image>();
            background.color = new Color(0.16f, 0.22f, 0.32f, 1f);
            volumeSlider.fillRect.GetComponent<Image>().color = accentColor;
        }

        if (muteToggle == null)
        {
            GameObject toggleObject = DefaultControls.CreateToggle(new DefaultControls.Resources());
            toggleObject.transform.SetParent(audioControls.transform, false);
            muteToggle = toggleObject.GetComponent<Toggle>();
            PlaceInMenu((RectTransform)toggleObject.transform, new Vector2(230f, 0f), new Vector2(120f, 20f));
            muteToggle.graphic.color = new Color(0.95f, 0.4f, 0.45f, 1f);
            muteToggle.graphic.rectTransform.sizeDelta = new Vector2(12f, 12f);

            toggleObject.transform.Find("Label").gameObject.SetActive(false);
            TextMeshProUGUI label = CreateAudioLabel(toggleObject.transform, "Silenciar", new Vector2(14f, 0f), 90f);
            label.raycastTarget = true;
        }

        volumeStatusLabel = CreateAudioLabel(audioControls.transform, "", new Vector2(105f, 0f), 100f);

        // Sin navegación por teclado, para que las flechas no cambien el volumen sin querer.
        Navigation noNavigation = new Navigation { mode = Navigation.Mode.None };
        volumeSlider.navigation = noNavigation;
        muteToggle.navigation = noNavigation;

        volumeSlider.minValue = 0f;
        volumeSlider.maxValue = 1f;
        volumeSlider.onValueChanged.AddListener(GameAudioSettings.SetMasterVolume);
        muteToggle.onValueChanged.AddListener(GameAudioSettings.SetMuted);
        // Mover la barra quita el silencio.
        volumeSlider.onValueChanged.AddListener(_ => muteToggle.isOn = false);
        volumeSlider.onValueChanged.AddListener(_ => RefreshAudioStatus());
        muteToggle.onValueChanged.AddListener(_ => RefreshAudioStatus());
    }

    /// <summary>Actualiza el texto y el color según el volumen y el silencio.</summary>
    private void RefreshAudioStatus()
    {
        volumeStatusLabel.text = GameAudioSettings.GetStatusText();
        GameAudioSettings.ShowMutedState(volumeSlider, volumeStatusLabel);
    }

    /// <summary>Crea una etiqueta de texto para los controles de audio.</summary>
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

    /// <summary>Coloca un elemento respecto al centro del menú.</summary>
    private void PlaceInMenu(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    /// <summary>Crea, o reutiliza, el panel oscuro que hay detrás del texto.</summary>
    private void CreateOrUpdateGameOverCard()
    {
        Transform existingCard = gameOverMenu.transform.Find("GameOverCard");
        if (existingCard != null)
        {
            card = existingCard.GetComponent<Image>();
        }

        if (card == null)
        {
            GameObject cardObject = new GameObject("GameOverCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            cardObject.transform.SetParent(gameOverMenu.transform, false);
            cardObject.transform.SetAsFirstSibling();
            card = cardObject.GetComponent<Image>();
        }

        card.color = new Color(0.035f, 0.045f, 0.065f, 0.9f);
        card.raycastTarget = false;

        RectTransform cardRect = card.rectTransform;
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = new Vector2(0f, -10f);
        cardRect.sizeDelta = new Vector2(620f, 430f);
    }

    /// <summary>Ajusta tamaño, color y posición del texto del menú.</summary>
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

    /// <summary>Coloca la fila de botones y les da color y texto.</summary>
    private void ConfigureMenuButtons(bool isTutorial)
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

        MenuButtonStyle.Apply(resumeButton, "Reanudar", new Color(0.34f, 0.75f, 1f, 1f));
        MenuButtonStyle.Apply(restartButton, isTutorial ? "Repetir" : "Reintentar", new Color(0.38f, 0.84f, 0.58f, 1f));
        MatchButtonShape(mainMenuButton, restartButton);
        MenuButtonStyle.Apply(mainMenuButton, "Menú", new Color(0.55f, 0.65f, 0.82f, 1f));
        MenuButtonStyle.Apply(exitButton, "Salir", new Color(0.95f, 0.4f, 0.45f, 1f));
    }

    /// <summary>El botón "Menú" se crea por código: toma la forma de otro botón para que no destaque.</summary>
    private static void MatchButtonShape(Button button, Button reference)
    {
        if (button == null || reference == null ||
            !button.TryGetComponent(out Image image) || !reference.TryGetComponent(out Image source))
        {
            return;
        }

        image.sprite = source.sprite;
        image.type = source.type;
        image.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
    }

    /// <summary>Crea el botón "Menú" si no hay ninguno asignado.</summary>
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

            }

    /// <summary>Muestra u oculta el volumen, con los valores guardados.</summary>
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
            RefreshAudioStatus();
        }

        audioControls.SetActive(visible);
    }
}
