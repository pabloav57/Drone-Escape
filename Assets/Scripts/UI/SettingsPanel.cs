using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Ventana de ajustes creada por código, con fichas General, Pantalla, Sonido y Paisaje.</summary>
internal sealed class SettingsPanel
{
    /// <summary>Ficha de los ajustes.</summary>
    private enum Page { General, Display, Audio, Landscape }

    private static readonly string[] Titles = { "General", "Pantalla", "Sonido", "Paisaje" };

    private readonly MainMenu menu;
    private readonly EnvironmentStyler environment;
    private readonly Button[] tabs = new Button[Titles.Length];
    private readonly RectTransform[] pages = new RectTransform[Titles.Length];
    private Image backdrop;
    private RectTransform panel;
    private Page page;
    private SettingsWidgets widgets;
    private SettingsGeneralPage general;
    private SettingsAudioPage audio;
    private SettingsLandscapePage landscape;

    /// <summary>Indica si la ventana está abierta.</summary>
    public bool IsOpen => panel != null && backdrop.gameObject.activeSelf;

    /// <summary>Recibe el menú que la abre y el ambiente de la escena.</summary>
    /// <param name="menu">Menú principal que abre la ventana.</param>
    /// <param name="environment">Ambiente de la escena.</param>
    public SettingsPanel(MainMenu menu, EnvironmentStyler environment)
    {
        this.menu = menu;
        this.environment = environment;
    }

    /// <summary>Crea la ventana si hace falta y la muestra.</summary>
    public void Open()
    {
        if (panel == null) Build();
        menu.StartMenu.SetActive(false);
        backdrop.gameObject.SetActive(true);
        ShowPage(Page.General);
    }

    /// <summary>Guarda y vuelve al menú.</summary>
    private void Close()
    {
        PlayerPrefs.Save();
        environment.ApplySky(environment.Settings.Menu);
        backdrop.gameObject.SetActive(false);
        menu.StartMenu.SetActive(true);
        menu.SettingsButton.Select();
    }

    /// <summary>Navegación con teclado.</summary>
    public void HandleKeyboard()
    {
        Keyboard keys = Keyboard.current;
        if (keys == null) return;

        if (keys.escapeKey.wasPressedThisFrame) Close();
        else if (keys.leftArrowKey.wasPressedThisFrame) StepPage(-1);
        else if (keys.rightArrowKey.wasPressedThisFrame) StepPage(1);
        else if (keys.tabKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame)
        {
            bool previous = keys.upArrowKey.wasPressedThisFrame || (keys.tabKey.wasPressedThisFrame && keys.shiftKey.isPressed);
            MoveFocus(previous ? -1 : 1);
        }
    }

    /// <summary>Pasa la selección al botón siguiente o anterior.</summary>
    private void MoveFocus(int step)
    {
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        int index = widgets.Buttons.FindIndex(button => button.gameObject == selected);
        if (index < 0 && step < 0) index = 0;
        for (int i = 0; i < widgets.Buttons.Count; i++)
        {
            index = (index + step + widgets.Buttons.Count) % widgets.Buttons.Count;
            Button next = widgets.Buttons[index];
            if (next.isActiveAndEnabled && next.IsInteractable())
            {
                next.Select();
                return;
            }
        }
    }

    /// <summary>Avanza o retrocede una ficha.</summary>
    private void StepPage(int step)
    {
        ShowPage((Page)(((int)page + step + pages.Length) % pages.Length));
    }

    /// <summary>Muestra una ficha y la actualiza.</summary>
    private void ShowPage(Page next)
    {
        page = next;
        for (int i = 0; i < pages.Length; i++)
        {
            bool active = i == (int)next;
            pages[i].gameObject.SetActive(active);
            SettingsWidgets.Mark(tabs[i], active);
        }

        EventSystem.current.SetSelectedGameObject(null);
        backdrop.color = menu.MenuBackdrop.color;
        if (page == Page.Landscape)
        {
            landscape.Show(0);
            return;
        }

        environment.ApplySky(environment.Settings.Menu);
        if (page == Page.General) general.Refresh();
        if (page == Page.Audio) audio.Refresh();
    }

    /// <summary>Construye la ventana y sus fichas.</summary>
    private void Build()
    {
        widgets = new SettingsWidgets(menu.ControlStatusText.font, menu.StartButton.image.sprite);
        backdrop = Object.Instantiate(menu.MenuBackdrop, menu.StartMenu.transform.parent);
        backdrop.name = "Settings Overlay";
        Image card = SettingsWidgets.Create<Image>(backdrop.transform, "Settings Panel", 0, 0, 900, 680);
        card.color = new Color32(10, 18, 30, 250);
        panel = card.rectTransform;
        widgets.Label(panel, "Ajustes", 0, 283, 450, 44);
        widgets.Button(panel, "Ficha anterior", "<", -383, 202, 62, () => StepPage(-1), 34);
        for (int i = 0; i < pages.Length; i++)
        {
            Page target = (Page)i;
            tabs[i] = widgets.Button(panel, Titles[i], Titles[i], (i - 1.5f) * 172, 202, 164, () => ShowPage(target));
            pages[i] = SettingsWidgets.Group(panel, Titles[i] + " Page");
            pages[i].sizeDelta = new Vector2(820, 390);
            pages[i].anchoredPosition = new Vector2(0, -32);
        }
        widgets.Button(panel, "Ficha siguiente", ">", 383, 202, 62, () => StepPage(1), 34);
        general = new SettingsGeneralPage(widgets, pages[(int)Page.General], menu);
        SettingsDisplayPage.Build(widgets, pages[(int)Page.Display], environment.Display);
        audio = new SettingsAudioPage(widgets, pages[(int)Page.Audio]);
        landscape = new SettingsLandscapePage(widgets, pages[(int)Page.Landscape], environment, menu, backdrop);

        SettingsWidgets.Create<Image>(panel, "Divider", 0, -233, 818, 2).color = SettingsWidgets.Tile;
        var back = widgets.Button(panel, "VOLVER", "VOLVER", 260, -283, 296, Close);
        back.image.color = new Color32(15, 123, 80, 255);
        var hint = widgets.Label(panel, RunSettings.UseMobileLayout ? "Los cambios se guardan automáticamente" :
            "Usa las flechas para cambiar de ficha", -152, -283, 510, 21);
        hint.color = SettingsWidgets.Muted;
        hint.fontStyle = FontStyle.Normal;
    }
}
