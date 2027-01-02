using UnityEngine;

/// <summary>Pausa un sonido en bucle mientras el juego está parado y lo reanuda después.</summary>
internal sealed class GamePauseAudio
{
    private bool pausedWithGame;

    /// <summary>Ajusta la fuente al estado del juego. Se llama en cada fotograma.</summary>
    /// <param name="source">Fuente del sonido en bucle.</param>
    /// <returns>True si el juego está parado (pausa o Game Over) y no hay que tocar el sonido.</returns>
    public bool Hold(AudioSource source)
    {
        // Con el juego parado el sonido se pausa: en bucle seguiría sonando.
        if (Time.timeScale == 0f)
        {
            if (source.isPlaying)
            {
                source.Pause();
                pausedWithGame = true;
            }

            return true;
        }

        if (pausedWithGame)
        {
            source.UnPause();
            pausedWithGame = false;
        }

        return false;
    }
}
