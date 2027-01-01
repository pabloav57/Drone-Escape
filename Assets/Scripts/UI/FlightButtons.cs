using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Botones en pantalla de Pausa y Recentrar, para móvil o giroscopio.</summary>
public class FlightButtons : MonoBehaviour
{
    [Header("Botones táctiles (Pausa y Recentrar)")]
    [Tooltip("Alto de cada botón. Súbelo si cuesta acertar con el dedo.")]
    [Min(1f)]
    [SerializeField] private float flightButtonHeight = 84f;

    [Tooltip("Separación entre los botones y el panel del tiempo.")]
    [Min(0f)]
    [SerializeField] private float flightButtonSpacing = 12f;

    [Tooltip("Tamaño de letra de los botones.")]
    [Min(1f)]
    [SerializeField] private float flightButtonFontSize = 26f;

    private Button pauseButton;
    private Button recenterButton;
    private RectTransform fallbackPanel;

    /// <summary>Crea los botones que hagan falta.</summary>
    /// <param name="parent">Canvas donde se crean.</param>
    /// <param name="font">Fuente del texto.</param>
    /// <param name="timeFallback">Referencia para colocarlos si no existe el panel del tiempo.</param>
    /// <param name="pause">Acción del botón de pausa.</param>
    /// <param name="recenter">Acción de recentrar; si es nula no se crea ese botón.</param>
    public void Initialize(Transform parent, TMP_FontAsset font, RectTransform timeFallback, UnityAction pause, UnityAction recenter)
    {
        fallbackPanel = timeFallback;
        pauseButton = CreateFlightButton(parent, font, "PauseFlight", "Pausa");
        pauseButton.onClick.AddListener(pause);
        if (recenter != null)
        {
            recenterButton = CreateFlightButton(parent, font, "RecenterGyroscope", "Recentrar");
            recenterButton.onClick.AddListener(recenter);
        }
    }

    /// <summary>Indica si un punto de la pantalla cae sobre alguno de los botones.</summary>
    /// <param name="position">Punto de la pantalla, en píxeles.</param>
    /// <returns>True si hay un botón en ese punto.</returns>
    public bool Contains(Vector2 position)
    {
        return pauseButton != null &&
            (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)pauseButton.transform, position) ||
             (recenterButton != null && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)recenterButton.transform, position)));
    }

    /// <summary>Coloca los botones bajo el panel del tiempo, dentro de la zona segura, y los muestra u oculta.
    /// Se llama en cada fotograma por si cambia el tamaño de la pantalla o se gira el móvil.</summary>
    /// <param name="visible">Indica si deben verse.</param>
    public void Refresh(bool visible)
    {
        if (pauseButton == null)
        {
            return;
        }

        Canvas canvas = pauseButton.GetComponentInParent<Canvas>();
        RectTransform timePanel = canvas.transform.Find("HudRightPanel") as RectTransform;
        if (timePanel == null)
        {
            timePanel = fallbackPanel;
        }

        float scale = canvas.scaleFactor;
        Rect area = Screen.safeArea;

        float sideMargin = -timePanel.anchoredPosition.x;
        float right = (Screen.width - area.xMax) / scale + sideMargin;
        float panelBottom = timePanel.rect.height - timePanel.anchoredPosition.y;
        float top = Mathf.Max(panelBottom, (Screen.height - area.yMax) / scale) + flightButtonSpacing;
        Vector2 size = new Vector2(timePanel.rect.width, flightButtonHeight);

        Position(pauseButton, new Vector2(-right, -top), size, visible);
        Position(recenterButton, new Vector2(-right, -(top + flightButtonHeight + flightButtonSpacing)), size, visible);
    }

    /// <summary>Crea un botón anclado arriba a la derecha.</summary>
    private Button CreateFlightButton(Transform parent, TMP_FontAsset font, string objectName, string label)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = buttonObject.GetComponent<Image>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        GameObject textObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(buttonObject.transform, false);
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = font;
        text.raycastTarget = false;
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.sizeDelta = Vector2.zero;

        MenuButtonStyle.Apply(button, label, new Color(0.08f, 0.13f, 0.2f, 0.92f));
        text.fontSize = flightButtonFontSize;
        RectTransform rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        return button;
    }

    /// <summary>Coloca y dimensiona un botón, si existe.</summary>
    private static void Position(Button button, Vector2 position, Vector2 size, bool visible)
    {
        if (button == null)
        {
            return;
        }

        button.gameObject.SetActive(visible);
        RectTransform rect = (RectTransform)button.transform;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
