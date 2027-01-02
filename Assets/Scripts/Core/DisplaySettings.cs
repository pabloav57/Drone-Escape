using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Brillo, contraste y saturación. Modifica la copia del perfil de la escena, nunca el asset compartido.</summary>
internal sealed class DisplaySettings
{
    private readonly ColorAdjustments colors;
    /// <summary>Brillo guardado, de -100 a 100.</summary>
    public int Brightness { get; private set; }
    /// <summary>Contraste guardado, de -50 a 50.</summary>
    public int Contrast { get; private set; }
    /// <summary>Saturación guardada, de -100 a 100.</summary>
    public int Saturation { get; private set; }

    /// <summary>Carga lo guardado y lo aplica al volumen de la escena.</summary>
    public DisplaySettings()
    {
        Volume volume = Object.FindAnyObjectByType<Volume>();
        if (volume != null)
        {
            VolumeProfile profile = volume.profile;
            if (!profile.TryGet(out colors))
            {
                colors = profile.Add<ColorAdjustments>();
            }
        }

        Brightness = Mathf.Clamp(PlayerPrefs.GetInt("Display.Brightness"), -100, 100);
        Contrast = Mathf.Clamp(PlayerPrefs.GetInt("Display.Contrast"), -50, 50);
        Saturation = Mathf.Clamp(PlayerPrefs.GetInt("Display.Saturation"), -100, 100);
        Apply();
    }

    /// <summary>Guarda los tres valores y los aplica.</summary>
    /// <param name="brightness">Brillo, entre -100 y 100.</param>
    /// <param name="contrast">Contraste, entre -50 y 50.</param>
    /// <param name="saturation">Saturación, entre -100 y 100.</param>
    public void Set(int brightness, int contrast, int saturation)
    {
        Brightness = brightness;
        Contrast = contrast;
        Saturation = saturation;
        PlayerPrefs.SetInt("Display.Brightness", brightness);
        PlayerPrefs.SetInt("Display.Contrast", contrast);
        PlayerPrefs.SetInt("Display.Saturation", saturation);
        Apply();
    }

    /// <summary>Pasa los valores al ajuste de color de la escena.</summary>
    private void Apply()
    {
        if (colors == null) return;

        colors.postExposure.Override(Brightness * 0.015f);
        colors.contrast.Override(Contrast);
        colors.saturation.Override(Saturation);
    }
}
