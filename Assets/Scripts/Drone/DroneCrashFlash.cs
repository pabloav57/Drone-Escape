using System.Collections;
using UnityEngine;

/// <summary>Tiñe el dron un momento al chocar.</summary>
internal sealed class DroneCrashFlash
{
    private readonly Renderer[] renderers;

    /// <summary>Recibe las partes del dron que se tiñen.</summary>
    /// <param name="renderers">Partes del dron que se tiñen.</param>
    public DroneCrashFlash(Renderer[] renderers)
    {
        this.renderers = renderers;
    }

    /// <summary>Aplica el color, espera aunque el juego esté parado y recupera los originales.</summary>
    /// <param name="tint">Color del destello.</param>
    /// <param name="duration">Segundos que dura.</param>
    public IEnumerator Run(Color tint, float duration)
    {
        Color[] originalColors = new Color[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null && renderers[i].material.HasProperty("_Color"))
            {
                originalColors[i] = renderers[i].material.color;
                renderers[i].material.color = tint;
            }
        }

        yield return new WaitForSecondsRealtime(duration);

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null && renderers[i].material.HasProperty("_Color"))
            {
                renderers[i].material.color = originalColors[i];
            }
        }
    }
}
