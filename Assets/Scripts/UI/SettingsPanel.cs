using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Ventana de ajustes creada por código, con fichas General, Pantalla, Sonido y Paisaje.</summary>
internal sealed partial class SettingsPanel
{
    /// <summary>Ficha de los ajustes.</summary>
    private enum Page { General, Display, Audio, Landscape }

    private static readonly string[] Titles = { "General", "Pantalla", "Sonido", "Paisaje" };
    private static readonly Color Ink = new Color32(14, 26, 38, 255);
    private static readonly Color Tile = new Color32(45, 61, 81, 255);
    private static readonly Color Accent = new Color32(104, 232, 183, 255);
    private static readonly Color Muted = new Color32(192, 209, 229, 255);
    private static readonly Navigation NoNavigation = new Navigation { mode = Navigation.Mode.None };

    private readonly MainMenu menu;
    private readonly EnvironmentStyler environment;
    private readonly Button[] tabs = new Button[Titles.Length];
    private readonly RectTransform[] pages = new RectTransform[Titles.Length];
    private readonly List<Button> focusOrder = new();
    private Image backdrop;
    private RectTransform panel;
    private Page page;
    private Text control, mute, masterLabel;
    private Slider brightness, contrast, saturation, master;

    /// <summary>Indica si la ventana está abierta.</summary>
    public bool IsOpen => panel != null && backdrop.gameObject.activeSelf;

    /// <summary>Recibe el menú que la abre y el ambiente de la escena.</summary>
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
        int index = focusOrder.FindIndex(button => button.gameObject == selected);
        if (index < 0 && step < 0) index = 0;
        for (int i = 0; i < focusOrder.Count; i++)
        {
            index = (index + step + focusOrder.Count) % focusOrder.Count;
            Button next = focusOrder[index];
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
            Mark(tabs[i], active);
        }

        EventSystem.current.SetSelectedGameObject(null);
        backdrop.color = menu.MenuBackdrop.color;
        if (page == Page.Landscape)
        {
            ShowLandscape(0);
            return;
        }

        environment.ApplySky(environment.Settings.Menu);
        if (page == Page.General) control.text = menu.ControlStatusText.text;
        if (page == Page.Audio) RefreshAudio();
    }

    /// <summary>Construye la ventana y sus fichas.</summary>
    private void Build()
    {
        backdrop = Object.Instantiate(menu.MenuBackdrop, menu.StartMenu.transform.parent);
        backdrop.name = "Settings Overlay";
        Image card = Create<Image>(backdrop.transform, "Settings Panel", 0, 0, 900, 680);
        card.color = new Color32(10, 18, 30, 250);
        panel = card.rectTransform;
        Label(panel, "Ajustes", 0, 283, 450, 44);
        AddButton(panel, "Ficha anterior", "<", -383, 202, 62, () => StepPage(-1), 34);
        for (int i = 0; i < pages.Length; i++)
        {
            Page target = (Page)i;
            tabs[i] = AddButton(panel, Titles[i], Titles[i], (i - 1.5f) * 172, 202, 164, () => ShowPage(target));
            pages[i] = Group(panel, Titles[i] + " Page");
            pages[i].sizeDelta = new Vector2(820, 390);
            pages[i].anchoredPosition = new Vector2(0, -32);
        }
        AddButton(panel, "Ficha siguiente", ">", 383, 202, 62, () => StepPage(1), 34);
        BuildGeneral(pages[(int)Page.General]);
        BuildDisplay(pages[(int)Page.Display]);
        BuildAudio(pages[(int)Page.Audio]);
        BuildLandscape(pages[(int)Page.Landscape]);

        Create<Image>(panel, "Divider", 0, -233, 818, 2).color = Tile;
        var back = AddButton(panel, "VOLVER", "VOLVER", 260, -283, 296, Close);
        back.image.color = new Color32(15, 123, 80, 255);
        var hint = Label(panel, RunSettings.UseMobileLayout ? "Los cambios se guardan automáticamente" :
            "Usa las flechas para cambiar de ficha", -152, -283, 510, 21);
        hint.color = Muted;
        hint.fontStyle = FontStyle.Normal;
    }

    /// <summary>Ficha General: modo de control.</summary>
    private void BuildGeneral(RectTransform root)
    {
        Label(root, "Modo de control", 0, 50, 450, 28);
        control = Label(root, "", 0, -32, 430, 30);
        control.color = Accent;
        if (!RunSettings.TouchAvailable && !RunSettings.GyroscopeAvailable) return;

        AddButton(root, "Modo de control anterior", "<", -265, -32, 62, () => ChangeControl(-1), 28);
        AddButton(root, "Modo de control siguiente", ">", 265, -32, 62, () => ChangeControl(1), 28);
    }

    /// <summary>Cambia de control y actualiza el texto.</summary>
    private void ChangeControl(int step)
    {
        menu.CycleControl(step);
        control.text = menu.ControlStatusText.text;
    }

    /// <summary>Ficha Pantalla: brillo, contraste y saturación.</summary>
    private void BuildDisplay(RectTransform root)
    {
        DisplaySettings display = environment.Display;
        brightness = Range(root, "Brillo", 135, -100, 100, display.Brightness, value =>
            display.Set(value, display.Contrast, display.Saturation));
        contrast = Range(root, "Contraste", 45, -50, 50, display.Contrast, value =>
            display.Set(display.Brightness, value, display.Saturation));
        saturation = Range(root, "Saturación", -45, -100, 100, display.Saturation, value =>
            display.Set(display.Brightness, display.Contrast, value));
        AddButton(root, "Restablecer imagen", "Restablecer imagen", 0, -140, 370, () =>
        {
            brightness.value = contrast.value = saturation.value = 0;
        });
    }

    /// <summary>Ficha Sonido: volúmenes y silencio.</summary>
    private void BuildAudio(RectTransform root)
    {
        master = Range(root, "Volumen general", 135, 0, 100, Mathf.RoundToInt(GameAudioSettings.GetMasterVolume() * 100), value =>
        {
            GameAudioSettings.SetMasterVolume(value / 100f);
            if (GameAudioSettings.GetMuted()) GameAudioSettings.SetMuted(false);
            RefreshAudio();
        }, label => masterLabel = label);
        Range(root, "Motor y turbo", 45, 0, 100, Mathf.RoundToInt(GameAudioSettings.Motors * 100),
            value => GameAudioSettings.Motors = value / 100f);
        Range(root, "Avisos y puntos", -45, 0, 100, Mathf.RoundToInt(GameAudioSettings.Effects * 100),
            value => GameAudioSettings.Effects = value / 100f);
        mute = AddSwitch(root, "Silenciar", "Silenciar todo", 0, -140, () =>
        {
            GameAudioSettings.SetMuted(!GameAudioSettings.GetMuted());
            RefreshAudio();
        });
    }

    /// <summary>Muestra el volumen y el silencio actuales.</summary>
    private void RefreshAudio()
    {
        int volume = Mathf.RoundToInt(GameAudioSettings.GetMasterVolume() * 100);
        master.SetValueWithoutNotify(volume);
        masterLabel.text = volume + "%";
        ShowState(mute, GameAudioSettings.GetMuted());
    }

    /// <summary>Crea una barra con su nombre, su valor y los botones - y +.</summary>
    private Slider Range(RectTransform root, string title, float y, int min, int max, int value, UnityAction<int> apply, UnityAction<Text> captureLabel = null)
    {
        RowLabel(root, title, y);
        Slider slider = DefaultControls.CreateSlider(new DefaultControls.Resources()).GetComponent<Slider>();
        slider.name = title;
        slider.transform.SetParent(root, false);
        RectTransform rect = (RectTransform)slider.transform;
        rect.anchoredPosition = new Vector2(64, y);
        rect.sizeDelta = new Vector2(366, 34);
        slider.fillRect.GetComponent<Image>().color = Accent;
        slider.transform.Find("Background").GetComponent<Image>().color = Tile;
        slider.navigation = NoNavigation;
        slider.minValue = min;
        slider.maxValue = max;
        slider.wholeNumbers = true;
        slider.SetValueWithoutNotify(value);
        Text amount = Label(root, "", 289, y, 88, 23);
        captureLabel?.Invoke(amount);
        amount.color = Accent;
        string Format(int v) => min == 0 ? v + "%" : v.ToString("+0;-0;0");
        amount.text = Format(value);
        slider.onValueChanged.AddListener(v =>
        {
            amount.text = Format((int)v);
            apply((int)v);
        });
        AddButton(root, title + " menos", "-", -166, y, 60, () => slider.value -= 5, 32);
        AddButton(root, title + " más", "+", 365, y, 60, () => slider.value += 5, 32);
        return slider;
    }

    /// <summary>Crea el nombre de una fila.</summary>
    private void RowLabel(RectTransform root, string title, float y)
    {
        var label = Label(root, title, -292, y, 216, 24);
        label.alignment = TextAnchor.MiddleLeft;
    }

    /// <summary>Crea un botón con indicador Sí o No.</summary>
    private Text AddSwitch(RectTransform root, string name, string title, float x, float y, UnityAction action)
    {
        Button button = AddButton(root, name, title, x, y, 390, action, 23);
        Text label = button.GetComponentInChildren<Text>();
        label.rectTransform.anchoredPosition = new Vector2(-35, 0);
        Image state = Create<Image>(button.transform, "State", 151, 0, 62, 42);
        state.sprite = button.image.sprite;
        state.type = Image.Type.Sliced;
        return Label(state.rectTransform, "", 0, 0, 60, 22);
    }

    /// <summary>Actualiza el indicador Sí o No.</summary>
    private static void ShowState(Text state, bool on)
    {
        state.text = on ? "Sí" : "No";
        state.color = on ? Ink : Color.white;
        state.transform.parent.GetComponent<Image>().color = on ? Accent : Ink;
    }

    /// <summary>Resalta un botón como elegido.</summary>
    private static void Mark(Button button, bool active)
    {
        button.image.color = active ? Accent : Tile;
        var label = button.GetComponentInChildren<Text>(true);
        label.color = active ? Ink : Color.white;
        label.text = active ? "•  " + button.name : button.name;
    }

    /// <summary>Crea un botón con texto y lo añade a la navegación por teclado.</summary>
    private Button AddButton(RectTransform root, string name, string text, float x, float y, float width,
        UnityAction action, int fontSize = 24)
    {
        Image image = Create<Image>(root, name, x, y, width, 60);
        image.sprite = menu.StartButton.image.sprite;
        image.type = Image.Type.Sliced;
        image.color = Tile;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        // Reservar izquierda/derecha para las fichas, incluso al pulsar una barra.
        button.navigation = NoNavigation;
        var tint = button.colors;
        tint.highlightedColor = new Color(0.8f, 0.94f, 1f);
        tint.selectedColor = new Color(0.98f, 0.78f, 0.42f);
        tint.pressedColor = new Color(0.55f, 0.70f, 0.85f);
        button.colors = tint;
        button.onClick.AddListener(action);
        Label(image.rectTransform, text, 0, 0, width - 8, fontSize);
        focusOrder.Add(button);
        return button;
    }

    /// <summary>Crea un texto centrado.</summary>
    private Text Label(RectTransform parent, string title, float x, float y, float width, int size)
    {
        Text label = Create<Text>(parent, "Label", x, y, width, 60);
        label.font = menu.ControlStatusText.font;
        label.fontSize = size;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.text = title;
        return label;
    }

    /// <summary>Crea un objeto de interfaz con el componente gráfico indicado.</summary>
    private static T Create<T>(Transform parent, string name, float x, float y, float width, float height)
        where T : Graphic
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(T));
        obj.layer = parent.gameObject.layer;
        T graphic = obj.GetComponent<T>();
        graphic.rectTransform.SetParent(parent, false);
        graphic.rectTransform.anchoredPosition = new Vector2(x, y);
        graphic.rectTransform.sizeDelta = new Vector2(width, height);
        return graphic;
    }
}
