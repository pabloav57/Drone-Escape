using UnityEngine;
using UnityEngine.UI;

/// <summary>Ficha Paisaje de los ajustes: cielo del menú, cielo de partida y suelo.</summary>
internal sealed class SettingsLandscapePage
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
    private readonly SettingsWidgets widgets;
    private readonly EnvironmentStyler environment;
    private readonly MainMenu menu;
    private readonly Image backdrop;
    private int section;
    /// <summary>Elecciones de cielo y suelo.</summary>
    private SkySettings Sky => environment.Settings;
    /// <summary>Cielo que se está editando.</summary>
    private SkySettings.Choice Current => section == 1 ? Sky.Game : Sky.Menu;

    /// <summary>Crea las tres secciones de la ficha.</summary>
    /// <param name="backdrop">Fondo de la ventana, que se aclara para ver el cielo de partida.</param>
    /// <param name="widgets">Creador de controles de la ventana.</param>
    /// <param name="root">Contenedor de la ficha.</param>
    /// <param name="environment">Ambiente de la escena.</param>
    /// <param name="menu">Menú principal que abre la ventana.</param>
    public SettingsLandscapePage(SettingsWidgets widgets, RectTransform root, EnvironmentStyler environment,
        MainMenu menu, Image backdrop)
    {
        this.widgets = widgets;
        this.environment = environment;
        this.menu = menu;
        this.backdrop = backdrop;
        string[] labels = { "Cielo del menú", "Cielo de partida", "Suelo" };
        for (int i = 0; i < sections.Length; i++)
        {
            int index = i;
            sections[i] = widgets.Button(root, labels[i], labels[i], (i - 1) * 270, 153, 258, () => Show(index));
        }

        skyControls = SettingsWidgets.Group(root, "Sky");
        for (int i = 0; i < skyModes.Length; i++)
        {
            int index = i;
            skyModes[i] = widgets.Button(skyControls, ModeNames[i], ModeNames[i], (i % 3 - 1) * 270, 69 - i / 3 * 70, 258, () =>
            {
                Current.Mode = (SkyMode)index;
                SaveLandscape();
            });
        }

        skyHint = widgets.Label(skyControls, "", 0, -72, 790, 23);
        skyHint.fontStyle = FontStyle.Normal;
        skyHint.color = SettingsWidgets.Muted;

        for (int i = 0; i < colors.Length; i++)
        {
            int index = i;
            colors[i] = widgets.Button(skyControls, ColorNames[i], ColorNames[i], (i - 1) * 270, -72, 258, () =>
            {
                Current.ColorIndex = index;
                SaveLandscape();
            });
            SettingsWidgets.Create<Image>(colors[i].transform, "Swatch", -94, 0, 30, 30).color = SkySettings.Colors[i];
        }

        linked = widgets.Switch(skyControls, "Compartir cielo", "Mismo cielo en ambos", -204, -152, () =>
        {
            Sky.SetLinked(!Sky.Linked, section == 1);
            SaveLandscape();
        });
        lightning = widgets.Switch(skyControls, "Destellos", "Destellos en dinámico", 204, -152, () =>
        {
            Sky.Lightning = !Sky.Lightning;
            SaveLandscape();
        });

        groundControls = SettingsWidgets.Group(root, "Ground");
        for (int i = 0; i < grounds.Length; i++)
        {
            int index = i;
            float x = i < 3 ? (i - 1) * 270 : (i - 3.5f) * 270;
            grounds[i] = widgets.Button(groundControls, GroundNames[i], GroundNames[i], x, i < 3 ? 57 : -20, 258, () =>
            {
                Sky.Ground = index;
                environment.PreviewGround();
                SaveLandscape();
            });
        }

        groundHint = widgets.Label(groundControls, "", 0, -118, 790, 24);
        groundHint.color = SettingsWidgets.Muted;
        groundHint.fontStyle = FontStyle.Normal;
    }

    /// <summary>Guarda y actualiza la ficha.</summary>
    private void SaveLandscape()
    {
        Sky.Save();
        Show(section);
    }

    /// <summary>Muestra una de las tres secciones del paisaje.</summary>
    /// <param name="index">Sección: 0 cielo del menú, 1 cielo de partida, 2 suelo.</param>
    public void Show(int index)
    {
        section = index;
        bool ground = index == 2;
        skyControls.gameObject.SetActive(!ground);
        groundControls.gameObject.SetActive(ground);
        for (int i = 0; i < sections.Length; i++) SettingsWidgets.Mark(sections[i], index == i);

        backdrop.color = index == 1 ? Color.clear : menu.MenuBackdrop.color;
        environment.ApplySky(Current);
        if (ground)
        {
            for (int i = 0; i < grounds.Length; i++) SettingsWidgets.Mark(grounds[i], i == Sky.Ground);
            groundHint.text = Sky.Ground == 0
                ? $"La pista cambia cada {environment.ScorePerBiome} puntos."
                : "La pista se mantiene al cambiar de etapa.";
            return;
        }

        for (int i = 0; i < skyModes.Length; i++) SettingsWidgets.Mark(skyModes[i], i == (int)Current.Mode);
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
            SettingsWidgets.Mark(colors[i], i == Current.ColorIndex);
        }
        SettingsWidgets.ShowState(linked, Sky.Linked);
        SettingsWidgets.ShowState(lightning, Sky.Lightning);
    }
}
