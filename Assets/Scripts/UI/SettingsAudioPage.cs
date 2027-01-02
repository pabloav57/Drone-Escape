using UnityEngine;
using UnityEngine.UI;

/// <summary>Ficha Sonido de los ajustes: volúmenes y silencio.</summary>
internal sealed class SettingsAudioPage
{
    private readonly Slider master;
    private readonly Text masterLabel;
    private readonly Text mute;

    /// <summary>Crea las barras de volumen y el botón de silencio.</summary>
    /// <param name="widgets">Creador de controles de la ventana.</param>
    /// <param name="root">Contenedor de la ficha.</param>
    public SettingsAudioPage(SettingsWidgets widgets, RectTransform root)
    {
        master = widgets.Range(root, "Volumen general", 135, 0, 100, Mathf.RoundToInt(GameAudioSettings.GetMasterVolume() * 100), value =>
        {
            GameAudioSettings.SetMasterVolume(value / 100f);
            if (GameAudioSettings.GetMuted()) GameAudioSettings.SetMuted(false);
            Refresh();
        }, out masterLabel);
        widgets.Range(root, "Motor y turbo", 45, 0, 100, Mathf.RoundToInt(GameAudioSettings.Motors * 100),
            value => GameAudioSettings.Motors = value / 100f, out _);
        widgets.Range(root, "Avisos y puntos", -45, 0, 100, Mathf.RoundToInt(GameAudioSettings.Effects * 100),
            value => GameAudioSettings.Effects = value / 100f, out _);
        mute = widgets.Switch(root, "Silenciar", "Silenciar todo", 0, -140, () =>
        {
            GameAudioSettings.SetMuted(!GameAudioSettings.GetMuted());
            Refresh();
        });
    }

    /// <summary>Muestra el volumen y el silencio actuales.</summary>
    public void Refresh()
    {
        int volume = Mathf.RoundToInt(GameAudioSettings.GetMasterVolume() * 100);
        master.SetValueWithoutNotify(volume);
        masterLabel.text = volume + "%";
        SettingsWidgets.ShowState(mute, GameAudioSettings.GetMuted());
    }
}
