using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Aspecto común de los botones creados o retocados por código.</summary>
public static class MenuButtonStyle
{
    /// <summary>Aplica color, tamaño y texto a un botón. Si el botón es nulo no hace nada.</summary>
    /// <param name="button">Botón que se va a retocar.</param>
    /// <param name="label">Texto que mostrará.</param>
    /// <param name="color">Color base; los de resaltado y pulsado salen de él.</param>
    public static void Apply(Button button, string label, Color color)
    {
        if (button == null)
        {
            return;
        }

        Image buttonImage = button.GetComponent<Image>();
        if (buttonImage != null)
        {
            buttonImage.color = color;
        }

        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
        colors.pressedColor = Color.Lerp(color, Color.black, 0.12f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(color.r, color.g, color.b, 0.35f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        LayoutElement layoutElement = button.GetComponent<LayoutElement>();
        if (layoutElement == null)
        {
            layoutElement = button.gameObject.AddComponent<LayoutElement>();
        }

        layoutElement.minWidth = 134f;
        layoutElement.preferredWidth = 134f;
        layoutElement.minHeight = 52f;
        layoutElement.preferredHeight = 52f;

        TextMeshProUGUI labelText = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (labelText != null)
        {
            labelText.text = label;
            labelText.color = Color.white;
            labelText.fontSize = 22f;
            labelText.fontStyle = FontStyles.Bold;
            labelText.alignment = TextAlignmentOptions.Center;
        }
    }
}
