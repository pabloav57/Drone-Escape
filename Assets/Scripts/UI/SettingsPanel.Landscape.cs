using UnityEngine;
using UnityEngine.UI;

internal sealed partial class SettingsPanel
{
    private static readonly string[] ModeNames =
        { "Dinámico", "Aleatorio", "Color sólido", "Atardecer", "Nublado", "Tormenta" };
    private static readonly string[] ColorNames = { "Azul", "Gris", "Oscuro" };
    private static readonly string[] GroundNames = { "Por puntos", "Césped", "Carretera", "Desierto", "Nocturno" };

    private readonly Button[] skyModes = new Button[ModeNames.Length];
    private readonly Button[] colors = new Button[ColorNames.Length];
    private readonly Button[] grounds = new Button[GroundNames.Length];
    private readonly Button[] sections = new Button[3];
    private RectTransform skyControls, groundControls;
    private Text linked, lightning, skyHint, groundHint;
    private int section;
    /// <summary>Elecciones de cielo y suelo.</summary>
    private SkySettings Sky => environment.Settings;
    /// <summary>Cielo que se está editando.</summary>
    private SkySettings.Choice Current => section == 1 ? Sky.Game : Sky.Menu;

    /// <summary>Ficha Paisaje: cielos y suelo.</summary>
    private void BuildLandscape(RectTransform root)
    {
        string[] labels = { "Cielo del menú", "Cielo de partida", "Suelo" };
        for (int i = 0; i < sections.Length; i++)
        {
            int index = i;
            sections[i] = AddButton(root, labels[i], labels[i], (i - 1) * 270, 153, 258, () => ShowLandscape(index));
        }

        skyControls = Group(root, "Sky");
        for (int i = 0; i < skyModes.Length; i++)
        {
            int index = i;
            skyModes[i] = AddButton(skyControls, ModeNames[i], ModeNames[i], (i % 3 - 1) * 270, 69 - i / 3 * 70, 258, () =>
            {
                Current.Mode = (SkyMode)index;
                SaveLandscape();
            });
        }

        skyHint = Label(skyControls, "", 0, -72, 790, 23);
        skyHint.fontStyle = FontStyle.Normal;
        skyHint.color = Muted;

        for (int i = 0; i < colors.Length; i++)
        {
            int index = i;
            colors[i] = AddButton(skyControls, ColorNames[i], ColorNames[i], (i - 1) * 270, -72, 258, () =>
            {
                Current.ColorIndex = index;
                SaveLandscape();
            });
            Create<Image>(colors[i].transform, "Swatch", -94, 0, 30, 30).color = SkySettings.Colors[i];
        }

        linked = AddSwitch(skyControls, "Compartir cielo", "Mismo cielo en ambos", -204, -152, () =>
        {
            Sky.SetLinked(!Sky.Linked, section == 1);
            SaveLandscape();
        });
        lightning = AddSwitch(skyControls, "Destellos", "Destellos en dinámico", 204, -152, () =>
        {
            Sky.Lightning = !Sky.Lightning;
            SaveLandscape();
        });

        groundControls = Group(root, "Ground");
        for (int i = 0; i < grounds.Length; i++)
        {
            int index = i;
            float x = i < 3 ? (i - 1) * 270 : (i - 3.5f) * 270;
            grounds[i] = AddButton(groundControls, GroundNames[i], GroundNames[i], x, i < 3 ? 57 : -20, 258, () =>
            {
                Sky.Ground = index;
                environment.PreviewGround();
                SaveLandscape();
            });
        }

        groundHint = Label(groundControls, "", 0, -118, 790, 24);
        groundHint.color = Muted;
        groundHint.fontStyle = FontStyle.Normal;
    }

    /// <summary>Guarda y actualiza la ficha.</summary>
    private void SaveLandscape()
    {
        Sky.Save();
        ShowLandscape(section);
    }

    /// <summary>Muestra una de las tres secciones del paisaje.</summary>
    private void ShowLandscape(int index)
    {
        section = index;
        bool ground = index == 2;
        skyControls.gameObject.SetActive(!ground);
        groundControls.gameObject.SetActive(ground);
        for (int i = 0; i < sections.Length; i++) Mark(sections[i], index == i);

        backdrop.color = index == 1 ? Color.clear : menu.MenuBackdrop.color;
        environment.ApplySky(Current);
        if (ground)
        {
            for (int i = 0; i < grounds.Length; i++) Mark(grounds[i], i == Sky.Ground);
            groundHint.text = Sky.Ground == 0
                ? $"La pista cambia cada {environment.ScorePerBiome} puntos."
                : "La pista se mantiene al cambiar de etapa.";
            return;
        }

        for (int i = 0; i < skyModes.Length; i++) Mark(skyModes[i], i == (int)Current.Mode);
        bool solid = Current.Mode == SkyMode.Solid;
        skyHint.gameObject.SetActive(!solid);
        skyHint.text = Current.Mode switch
        {
            SkyMode.Dynamic => "El cielo cambia entre el atardecer y la tormenta.",
            SkyMode.Random => index == 1 ? "Un cielo fijo al azar en cada partida." :
                "Un cielo fijo al azar cada vez que entres al menú.",
            _ => "Cielo fijo, sin movimiento ni destellos."
        };
        for (int i = 0; i < colors.Length; i++)
        {
            colors[i].gameObject.SetActive(solid);
            Mark(colors[i], i == Current.ColorIndex);
        }
        ShowState(linked, Sky.Linked);
        ShowState(lightning, Sky.Lightning);
    }

    /// <summary>Crea un contenedor vacío del tamaño de la ficha.</summary>
    private static RectTransform Group(RectTransform root, string name)
    {
        var child = new GameObject(name, typeof(RectTransform));
        child.layer = root.gameObject.layer;
        var rect = (RectTransform)child.transform;
        rect.SetParent(root, false);
        rect.sizeDelta = root.sizeDelta;
        return rect;
    }
}
