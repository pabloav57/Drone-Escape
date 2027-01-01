using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Movimiento del menú principal: latido del botón Empezar y textos que flotan.</summary>
internal sealed class MenuAnimations
{
    private readonly Transform button;
    private readonly Vector3 buttonBaseScale;
    private readonly List<RectTransform> floating = new List<RectTransform>();
    private readonly List<Vector2> basePositions = new List<Vector2>();

    /// <summary>Recuerda la escala del botón y la posición de los textos.</summary>
    /// <param name="startButton">Botón que late. Puede ser nulo.</param>
    /// <param name="floatingTexts">Textos que suben y bajan; los nulos se ignoran.</param>
    public MenuAnimations(Button startButton, params Text[] floatingTexts)
    {
        if (startButton != null)
        {
            button = startButton.transform;
            buttonBaseScale = button.localScale;
        }

        foreach (Text text in floatingTexts)
        {
            if (text != null)
            {
                floating.Add(text.rectTransform);
                basePositions.Add(text.rectTransform.anchoredPosition);
            }
        }
    }

    /// <summary>Hace latir el botón Empezar.</summary>
    /// <param name="speed">Rapidez del latido.</param>
    /// <param name="amount">Cuánto crece.</param>
    public void PulseButton(float speed, float amount)
    {
        if (button != null)
        {
            button.localScale = buttonBaseScale * (1f + (Mathf.Sin(Time.unscaledTime * speed) * amount));
        }
    }

    /// <summary>Hace flotar los textos, cada uno desfasado del anterior.</summary>
    /// <param name="speed">Rapidez del movimiento.</param>
    /// <param name="amount">Recorrido en píxeles.</param>
    public void FloatTexts(float speed, float amount)
    {
        for (int i = 0; i < floating.Count; i++)
        {
            if (floating[i] != null)
            {
                float offset = Mathf.Sin((Time.unscaledTime * speed) + i) * amount;
                floating[i].anchoredPosition = basePositions[i] + new Vector2(0f, offset);
            }
        }
    }
}
