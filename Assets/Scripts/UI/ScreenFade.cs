using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Capa a pantalla completa con la que se funden las escenas.</summary>
internal static class ScreenFade
{
    /// <summary>Cambia la opacidad de la capa y la oculta cuando es transparente.</summary>
    /// <param name="overlay">Imagen de la capa. Puede ser nula.</param>
    /// <param name="alpha">De 0, transparente, a 1.</param>
    public static void SetAlpha(Image overlay, float alpha)
    {
        if (overlay == null)
        {
            return;
        }

        overlay.gameObject.SetActive(alpha > 0.001f);
        Color color = overlay.color;
        color.a = alpha;
        overlay.color = color;
    }

    /// <summary>Descubre la pantalla poco a poco, aunque el juego esté parado.</summary>
    /// <param name="overlay">Imagen a pantalla completa.</param>
    /// <param name="duration">Segundos que tarda.</param>
    public static IEnumerator FadeIn(Image overlay, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            SetAlpha(overlay, 1f - Mathf.SmoothStep(0f, 1f, progress));
            yield return null;
        }

        SetAlpha(overlay, 0f);
    }
}
