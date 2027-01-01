using UnityEngine;
using UnityEngine.UI;

/// <summary>Volumen y silencio del juego, guardados en PlayerPrefs.</summary>
public static class GameAudioSettings
{
    private const string MasterVolumeKey = "MasterVolume";
    private const string MutedKey = "Muted";

    /// <summary>Volumen de motor y turbo, de 0 a 1.</summary>
    public static float Motors
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat("Audio.Motors", 1f));
        set => PlayerPrefs.SetFloat("Audio.Motors", Mathf.Clamp01(value));
    }

    /// <summary>Volumen de avisos y puntos, de 0 a 1.</summary>
    public static float Effects
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat("Audio.Effects", 1f));
        set => PlayerPrefs.SetFloat("Audio.Effects", Mathf.Clamp01(value));
    }

    /// <summary>Volumen general guardado, de 0 a 1.</summary>
    /// <returns>Volumen entre 0 y 1.</returns>
    public static float GetMasterVolume()
    {
        return PlayerPrefs.GetFloat(MasterVolumeKey, 0.8f);
    }

    /// <summary>Indica si el sonido está silenciado.</summary>
    /// <returns>True si está silenciado.</returns>
    public static bool GetMuted()
    {
        return PlayerPrefs.GetInt(MutedKey, 0) == 1;
    }

    /// <summary>Guarda el volumen general y lo aplica.</summary>
    /// <param name="value">Volumen entre 0 y 1.</param>
    public static void SetMasterVolume(float value)
    {
        value = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MasterVolumeKey, value);
        PlayerPrefs.Save();
        Apply();
    }

    /// <summary>Guarda el silencio y lo aplica.</summary>
    /// <param name="value">True para silenciar.</param>
    public static void SetMuted(bool value)
    {
        PlayerPrefs.SetInt(MutedKey, value ? 1 : 0);
        PlayerPrefs.Save();
        Apply();
    }

    /// <summary>Texto con el volumen o «Silenciado».</summary>
    /// <returns>Porcentaje, o el aviso de silencio.</returns>
    public static string GetStatusText()
    {
        return GetMuted() ? "Silenciado" : Mathf.RoundToInt(GetMasterVolume() * 100f) + "%";
    }

    /// <summary>Con el sonido silenciado atenúa la barra y cambia el color del texto.</summary>
    /// <param name="slider">Barra de volumen.</param>
    /// <param name="statusLabel">Texto del estado.</param>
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

    /// <summary>Aplica el volumen guardado a todo el juego.</summary>
    public static void Apply()
    {
        AudioListener.volume = GetMuted() ? 0f : GetMasterVolume();
    }
}
