using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Crea los controles de la ventana de ajustes, con sus colores, y recuerda sus botones.</summary>
internal sealed class SettingsWidgets
{
    public static readonly Color Ink = new Color32(14, 26, 38, 255);
    public static readonly Color Tile = new Color32(45, 61, 81, 255);
    public static readonly Color Accent = new Color32(104, 232, 183, 255);
    public static readonly Color Muted = new Color32(192, 209, 229, 255);
    private static readonly Navigation NoNavigation = new Navigation { mode = Navigation.Mode.None };

    private readonly Font font;
    private readonly Sprite buttonSprite;

    /// <summary>Botones en orden de creación, para recorrerlos con el teclado.</summary>
    public List<Button> Buttons { get; } = new List<Button>();

    /// <summary>Recibe la letra y el fondo de botón que usa el menú.</summary>
    /// <param name="font">Letra de los textos.</param>
    /// <param name="buttonSprite">Fondo de los botones.</param>
    public SettingsWidgets(Font font, Sprite buttonSprite)
    {
        this.font = font;
        this.buttonSprite = buttonSprite;
    }

    /// <summary>Crea un botón con texto y lo añade a la navegación por teclado.</summary>
    /// <param name="root">Contenedor de la ficha.</param>
    /// <param name="name">Nombre del objeto.</param>
    /// <param name="text">Texto del botón.</param>
    /// <param name="x">Posición horizontal desde el centro.</param>
    /// <param name="y">Posición vertical desde el centro.</param>
    /// <param name="width">Ancho.</param>
    /// <param name="action">Acción al pulsarlo.</param>
    /// <param name="fontSize">Tamaño de la letra.</param>
    /// <returns>El botón creado.</returns>
    public Button Button(RectTransform root, string name, string text, float x, float y, float width,
        UnityAction action, int fontSize = 24)
    {
        Image image = Create<Image>(root, name, x, y, width, 60);
        image.sprite = buttonSprite;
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
        Buttons.Add(button);
        return button;
    }

    /// <summary>Crea un texto centrado.</summary>
    /// <param name="parent">Objeto que lo contiene.</param>
    /// <param name="title">Texto visible.</param>
    /// <param name="x">Posición horizontal desde el centro.</param>
    /// <param name="y">Posición vertical desde el centro.</param>
    /// <param name="width">Ancho.</param>
    /// <param name="size">Tamaño de la letra.</param>
    /// <returns>El texto creado.</returns>
    public Text Label(RectTransform parent, string title, float x, float y, float width, int size)
    {
        Text label = Create<Text>(parent, "Label", x, y, width, 60);
        label.font = font;
        label.fontSize = size;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.text = title;
        return label;
    }

    /// <summary>Crea una barra con su nombre, su valor y los botones - y +.</summary>
    /// <param name="amount">Texto que muestra el valor.</param>
    /// <param name="root">Contenedor de la ficha.</param>
    /// <param name="title">Nombre de la fila.</param>
    /// <param name="y">Posición vertical desde el centro.</param>
    /// <param name="min">Valor mínimo.</param>
    /// <param name="max">Valor máximo.</param>
    /// <param name="value">Valor inicial.</param>
    /// <param name="apply">Se llama con cada valor nuevo.</param>
    /// <returns>La barra creada.</returns>
    public Slider Range(RectTransform root, string title, float y, int min, int max, int value,
        UnityAction<int> apply, out Text amount)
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
        Text valueLabel = Label(root, "", 289, y, 88, 23);
        valueLabel.color = Accent;
        string Format(int v) => min == 0 ? v + "%" : v.ToString("+0;-0;0");
        valueLabel.text = Format(value);
        slider.onValueChanged.AddListener(v =>
        {
            valueLabel.text = Format((int)v);
            apply((int)v);
        });
        Button(root, title + " menos", "-", -166, y, 60, () => slider.value -= 5, 32);
        Button(root, title + " más", "+", 365, y, 60, () => slider.value += 5, 32);
        amount = valueLabel;
        return slider;
    }

    /// <summary>Crea un botón con indicador Sí o No y devuelve el texto del indicador.</summary>
    /// <param name="root">Contenedor de la ficha.</param>
    /// <param name="name">Nombre del objeto.</param>
    /// <param name="title">Texto del botón.</param>
    /// <param name="x">Posición horizontal desde el centro.</param>
    /// <param name="y">Posición vertical desde el centro.</param>
    /// <param name="action">Acción al pulsarlo.</param>
    /// <returns>El texto del indicador.</returns>
    public Text Switch(RectTransform root, string name, string title, float x, float y, UnityAction action)
    {
        Button button = Button(root, name, title, x, y, 390, action, 23);
        Text label = button.GetComponentInChildren<Text>();
        label.rectTransform.anchoredPosition = new Vector2(-35, 0);
        Image state = Create<Image>(button.transform, "State", 151, 0, 62, 42);
        state.sprite = button.image.sprite;
        state.type = Image.Type.Sliced;
        return Label(state.rectTransform, "", 0, 0, 60, 22);
    }

    /// <summary>Actualiza el indicador Sí o No.</summary>
    /// <param name="state">Texto del indicador.</param>
    /// <param name="on">Estado que muestra.</param>
    public static void ShowState(Text state, bool on)
    {
        state.text = on ? "Sí" : "No";
        state.color = on ? Ink : Color.white;
        state.transform.parent.GetComponent<Image>().color = on ? Accent : Ink;
    }

    /// <summary>Resalta un botón como elegido.</summary>
    /// <param name="button">Botón que se modifica.</param>
    /// <param name="active">Indica si está elegido.</param>
    public static void Mark(Button button, bool active)
    {
        button.image.color = active ? Accent : Tile;
        var label = button.GetComponentInChildren<Text>(true);
        label.color = active ? Ink : Color.white;
        label.text = active ? "•  " + button.name : button.name;
    }

    /// <summary>Crea un contenedor vacío del tamaño de la ficha.</summary>
    /// <param name="root">Ficha que lo contiene.</param>
    /// <param name="name">Nombre del objeto.</param>
    /// <returns>El contenedor creado.</returns>
    public static RectTransform Group(RectTransform root, string name)
    {
        var child = new GameObject(name, typeof(RectTransform));
        child.layer = root.gameObject.layer;
        var rect = (RectTransform)child.transform;
        rect.SetParent(root, false);
        rect.sizeDelta = root.sizeDelta;
        return rect;
    }

    /// <summary>Crea un objeto de interfaz con el componente gráfico indicado.</summary>
    /// <param name="parent">Objeto que lo contiene.</param>
    /// <param name="name">Nombre del objeto.</param>
    /// <param name="x">Posición horizontal desde el centro.</param>
    /// <param name="y">Posición vertical desde el centro.</param>
    /// <param name="width">Ancho.</param>
    /// <param name="height">Alto.</param>
    /// <returns>El componente creado.</returns>
    public static T Create<T>(Transform parent, string name, float x, float y, float width, float height)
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

    /// <summary>Crea el nombre de una fila.</summary>
    private void RowLabel(RectTransform root, string title, float y)
    {
        var label = Label(root, title, -292, y, 216, 24);
        label.alignment = TextAnchor.MiddleLeft;
    }
}
