using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Se modifica la copia del perfil de la escena, nunca el asset compartido.
internal sealed class DisplaySettings
{
    private readonly ColorAdjustments colors;
    public int Brightness { get; private set; }
    public int Contrast { get; private set; }
    public int Saturation { get; private set; }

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

    private void Apply()
    {
        if (colors == null) return;

        colors.postExposure.Override(Brightness * 0.015f);
        colors.contrast.Override(Contrast);
        colors.saturation.Override(Saturation);
    }
}
