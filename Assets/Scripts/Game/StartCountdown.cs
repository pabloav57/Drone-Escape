using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>Cuenta atrás antes de volar, con el número latiendo.</summary>
internal sealed class StartCountdown
{
    private readonly TextMeshProUGUI text;
    private readonly Vector3 baseScale = Vector3.one;
    private readonly float popScale;
    private readonly float pulseSpeed;

    /// <summary>Recuerda la escala original del texto.</summary>
    /// <param name="text">Texto del número. Puede ser nulo.</param>
    /// <param name="popScale">Cuánto crece el número.</param>
    /// <param name="pulseSpeed">Rapidez del latido.</param>
    public StartCountdown(TextMeshProUGUI text, float popScale, float pulseSpeed)
    {
        this.text = text;
        this.popScale = popScale;
        this.pulseSpeed = pulseSpeed;
        if (text != null)
        {
            baseScale = text.transform.localScale;
        }
    }

    /// <summary>Muestra los segundos uno a uno, aunque el juego esté parado.</summary>
    /// <param name="seconds">Segundos de cuenta atrás.</param>
    public IEnumerator Run(int seconds)
    {
        for (int i = seconds; text != null && i > 0; i--)
        {
            text.text = i.ToString();
            text.gameObject.SetActive(true);
            text.transform.localScale = baseScale * popScale;
            yield return new WaitForSecondsRealtime(1f);
        }

        if (text != null)
        {
            text.gameObject.SetActive(false);
            text.transform.localScale = baseScale;
        }
    }

    /// <summary>Hace latir el número mientras se ve.</summary>
    public void Animate()
    {
        if (text == null || !text.gameObject.activeSelf)
        {
            return;
        }

        float pulse = 1f + (Mathf.Sin(Time.unscaledTime * pulseSpeed) * (popScale - 1f));
        text.transform.localScale = baseScale * pulse;
    }
}
