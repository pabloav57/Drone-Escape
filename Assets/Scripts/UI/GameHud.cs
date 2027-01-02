using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Marcadores fijos de la partida: tiempo, puntos, récord, modo, objetivo, turbo e instrucciones.
/// Los valores los decide <see cref="GameController"/>.
/// </summary>
public class GameHud : MonoBehaviour
{
    [Header("Marcadores")]
    [Tooltip("Texto del tiempo de vuelo.")]
    [SerializeField] private TextMeshProUGUI timerText;

    [Tooltip("Texto de obstáculos superados.")]
    [SerializeField] private TextMeshProUGUI scoreText;

    [Tooltip("Texto del récord.")]
    [SerializeField] private TextMeshProUGUI bestScoreText;

    [Tooltip("Texto del modo de juego y del estado de la persecución.")]
    [SerializeField] private TextMeshProUGUI gameModeText;

    [Tooltip("Fondo de los marcadores de la izquierda. En el tutorial se encoge.")]
    [SerializeField] private Image hudLeftPanel;

    [Tooltip("Texto del objetivo. Su fuente se usa también en los avisos y botones creados por código.")]
    [SerializeField] private TextMeshProUGUI objectiveText;

    [Header("Turbo")]
    [Tooltip("Texto del aviso de turbo.")]
    [SerializeField] private TextMeshProUGUI turboText;

    [Tooltip("Panel del turbo; solo se ve al jugar con teclado.")]
    [SerializeField] private GameObject turboPanel;

    private TextMeshProUGUI flightInstructionText;

    /// <summary>Canvas donde se crean los elementos añadidos por código.</summary>
    public Transform Root { get; private set; }

    /// <summary>Fuente común de la interfaz.</summary>
    public TMP_FontAsset Font => objectiveText != null ? objectiveText.font : null;

    /// <summary>Texto de obstáculos superados.</summary>
    public TextMeshProUGUI ScoreText => scoreText;

    /// <summary>Texto del récord.</summary>
    public TextMeshProUGUI BestScoreText => bestScoreText;

    /// <summary>Texto del tiempo.</summary>
    public TextMeshProUGUI TimerText => timerText;

    /// <summary>Adapta el Canvas al móvil y, en el tutorial, oculta puntos y récord.</summary>
    /// <param name="isTutorial">Indica si es el tutorial.</param>
    public void Initialize(bool isTutorial)
    {
        Canvas parentCanvas = FindAnyObjectByType<Canvas>();
        Root = parentCanvas != null ? parentCanvas.transform : transform;
        if (RunSettings.UseMobileLayout && parentCanvas != null && parentCanvas.TryGetComponent(out CanvasScaler mobileScaler))
        {
            mobileScaler.referenceResolution = new Vector2(1080f, 720f);
            mobileScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        if (isTutorial)
        {
            hudLeftPanel.rectTransform.sizeDelta = new Vector2(230f, 86f);
            gameModeText.rectTransform.anchoredPosition = scoreText.rectTransform.anchoredPosition;
            scoreText?.gameObject.SetActive(false);
            bestScoreText?.gameObject.SetActive(false);
        }
    }

    /// <summary>Actualiza tiempo, puntos y récord.</summary>
    /// <param name="elapsedTime">Segundos de vuelo.</param>
    /// <param name="score">Obstáculos superados en la partida.</param>
    /// <param name="bestScore">Récord.</param>
    public void ShowStats(float elapsedTime, int score, int bestScore)
    {
        if (timerText != null)
        {
            timerText.text = "<size=18><color=#AEB8C8>TIEMPO</color></size>\n<size=30><b>" + elapsedTime.ToString("F1") + "s</b></size>";
        }

        if (scoreText != null)
        {
            scoreText.text = "<size=18><color=#AEB8C8>OBSTÁCULOS</color></size>\n<size=34><b>" + score + "</b></size>";
        }

        if (bestScoreText != null)
        {
            bestScoreText.text = "<size=18><color=#AEB8C8>RÉCORD</color></size>\n<size=26><color=#FFE27A><b>" + bestScore + "</b></color></size>";
        }
    }

    /// <summary>Muestra el modo y, en Persecución, cuánto queda de la fase actual.</summary>
    /// <param name="mode">Nombre del modo.</param>
    /// <param name="phase">Fase de la persecución.</param>
    /// <param name="remainingTime">Segundos que quedan de la fase.</param>
    internal void ShowMode(string mode, PursuitPhase phase, float remainingTime)
    {
        if (gameModeText == null)
        {
            return;
        }

        int seconds = Mathf.CeilToInt(remainingTime);
        string status = phase switch
        {
            PursuitPhase.Warning => $"\n<size=20><color=#FFE27A>Embestida en {seconds} s</color></size>",
            PursuitPhase.Active => $"\n<size=20><color=#FF6475>En persecución · {seconds} s</color></size>",
            PursuitPhase.Respite => $"\n<size=20><color=#6DFF9C>Tregua · {seconds} s</color></size>",
            _ => ""
        };

        gameModeText.text = "<size=18><color=#AEB8C8>MODO</color></size>\n<size=24><b>" + mode + "</b></size>" + status;
    }

    /// <summary>Muestra el objetivo de la etapa y su progreso.</summary>
    /// <param name="header">Rótulo superior: etapa y zona, u "OBJETIVO" en el tutorial.</param>
    /// <param name="title">Nombre del objetivo.</param>
    /// <param name="progress">Texto del progreso.</param>
    public void ShowObjective(string header, string title, string progress)
    {
        if (objectiveText == null)
        {
            return;
        }

        objectiveText.text = $"<size=16><color=#AEB8C8>{header}</color></size>\n" +
                             $"<color=#AAB6FF>{title} - {progress}</color>";
    }

    /// <summary>Muestra u oculta el panel del turbo e indica si está activo.</summary>
    /// <param name="visible">Indica si se muestra.</param>
    /// <param name="active">Indica si está activo.</param>
    public void ShowTurbo(bool visible, bool active)
    {
        if (turboText == null || turboPanel == null)
        {
            return;
        }

        if (turboPanel.activeSelf != visible)
        {
            turboPanel.SetActive(visible);
        }

        if (visible)
        {
            turboText.text = active ? "<color=#6DFF9C>TURBO ACTIVO</color>" : "ESPACIO  ·  TURBO";
        }
    }

    /// <summary>Escribe la instrucción sobre el dron; vacía para ocultarla.</summary>
    /// <param name="instruction">Texto; vacío para ocultarlo.</param>
    public void ShowInstruction(string instruction)
    {
        if (flightInstructionText != null && flightInstructionText.text != instruction)
        {
            flightInstructionText.text = instruction;
        }
    }

    /// <summary>Crea el texto de instrucciones que aparece sobre el dron.</summary>
    public void CreateFlightInstruction()
    {
        GameObject instruction = new GameObject("FlightInstruction", typeof(RectTransform), typeof(TextMeshProUGUI));
        instruction.transform.SetParent(Root, false);
        flightInstructionText = instruction.GetComponent<TextMeshProUGUI>();
        flightInstructionText.font = Font;
        flightInstructionText.fontSize = 28f;
        flightInstructionText.fontStyle = FontStyles.Bold;
        flightInstructionText.alignment = TextAlignmentOptions.Center;
        flightInstructionText.raycastTarget = false;

        RectTransform rect = flightInstructionText.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.73f);
        rect.sizeDelta = new Vector2(620f, 64f);
    }
}
