using UnityEngine;
using UnityEngine.UI;

/// <summary>Ficha General de los ajustes: modo de control.</summary>
internal sealed class SettingsGeneralPage
{
    private readonly MainMenu menu;
    private readonly Text control;

    /// <summary>Crea la ficha; las flechas solo aparecen si el dispositivo admite varios controles.</summary>
    /// <param name="widgets">Creador de controles de la ventana.</param>
    /// <param name="root">Contenedor de la ficha.</param>
    /// <param name="menu">Menú principal que abre la ventana.</param>
    public SettingsGeneralPage(SettingsWidgets widgets, RectTransform root, MainMenu menu)
    {
        this.menu = menu;
        widgets.Label(root, "Modo de control", 0, 50, 450, 28);
        control = widgets.Label(root, "", 0, -32, 430, 30);
        control.color = SettingsWidgets.Accent;
        if (!RunSettings.TouchAvailable && !RunSettings.GyroscopeAvailable) return;

        widgets.Button(root, "Modo de control anterior", "<", -265, -32, 62, () => ChangeControl(-1), 28);
        widgets.Button(root, "Modo de control siguiente", ">", 265, -32, 62, () => ChangeControl(1), 28);
    }

    /// <summary>Muestra el control elegido.</summary>
    public void Refresh()
    {
        control.text = menu.ControlStatusText.text;
    }

    /// <summary>Cambia de control y actualiza el texto.</summary>
    private void ChangeControl(int step)
    {
        menu.CycleControl(step);
        Refresh();
    }
}
