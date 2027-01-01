using UnityEngine;
using UnityEngine.UI;

/// <summary>Ficha Pantalla de los ajustes: brillo, contraste y saturación.</summary>
internal static class SettingsDisplayPage
{
    /// <summary>Crea las barras y el botón para restablecer la imagen.</summary>
    /// <param name="widgets">Creador de controles de la ventana.</param>
    /// <param name="root">Contenedor de la ficha.</param>
    /// <param name="display">Ajustes de imagen.</param>
    public static void Build(SettingsWidgets widgets, RectTransform root, DisplaySettings display)
    {
        Slider brightness = widgets.Range(root, "Brillo", 135, -100, 100, display.Brightness, value =>
            display.Set(value, display.Contrast, display.Saturation), out _);
        Slider contrast = widgets.Range(root, "Contraste", 45, -50, 50, display.Contrast, value =>
            display.Set(display.Brightness, value, display.Saturation), out _);
        Slider saturation = widgets.Range(root, "Saturación", -45, -100, 100, display.Saturation, value =>
            display.Set(display.Brightness, display.Contrast, value), out _);
        widgets.Button(root, "Restablecer imagen", "Restablecer imagen", 0, -140, 370, () =>
        {
            brightness.value = contrast.value = saturation.value = 0;
        });
    }
}
