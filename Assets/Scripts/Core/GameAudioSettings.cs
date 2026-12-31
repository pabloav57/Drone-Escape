using UnityEngine;
using UnityEngine.UI;

public static class GameAudioSettings
{
    private const string MasterVolumeKey = "MasterVolume";
    private const string MutedKey = "Muted";

    public static float Motors
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat("Audio.Motors", 1f));
        set => PlayerPrefs.SetFloat("Audio.Motors", Mathf.Clamp01(value));
    }

    public static float Effects
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat("Audio.Effects", 1f));
        set => PlayerPrefs.SetFloat("Audio.Effects", Mathf.Clamp01(value));
    }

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
