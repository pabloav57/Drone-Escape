using UnityEngine;

/// <summary>Elecciones de cielo y suelo, guardadas en PlayerPrefs.</summary>
internal sealed class SkySettings
{
    public static readonly Color[] Colors =
    {
        new Color32(116, 150, 182, 255),
        new Color32(140, 144, 149, 255),
        new Color32(49, 61, 82, 255)
    };

    private const string GroundKey = "Landscape.Ground";
    /// <summary>Suelo elegido: 0 sigue la puntuación y de 1 a 4 son los canales del material de la pista.</summary>
    public int Ground { get; set; } = Mathf.Clamp(PlayerPrefs.GetInt(GroundKey), 0, 4);

    private const string MenuKey = "Sky.Menu";
    private const string GameKey = "Sky.Game";
    private const string LinkedKey = "Sky.Linked";
    private const string LightningKey = "Sky.Lightning";

    /// <summary>Indica si el menú y la partida comparten cielo.</summary>
    public bool Linked { get; private set; } = PlayerPrefs.GetInt(LinkedKey, 1) != 0;
    /// <summary>Indica si hay destellos en el cielo dinámico.</summary>
    public bool Lightning { get; set; } = PlayerPrefs.GetInt(LightningKey, 1) != 0;
    /// <summary>Cielo del menú.</summary>
    public Choice Menu { get; private set; } = new Choice(MenuKey);
    private readonly Choice game = new Choice(GameKey);
    /// <summary>Cielo de la partida; es el del menú si se comparten.</summary>
    public Choice Game => Linked ? Menu : game;

    /// <summary>Comparte o separa los cielos sin perder el que se estaba editando.</summary>
    /// <param name="linked">True para usar el mismo cielo en menú y partida.</param>
    /// <param name="editingGame">True si se estaba editando el cielo de la partida.</param>
    public void SetLinked(bool linked, bool editingGame)
    {
        if (linked && editingGame)
        {
            Menu.CopyFrom(game);
        }
        else if (!linked)
        {
            game.CopyFrom(Menu);
        }
        Linked = linked;
    }

    /// <summary>Guarda todas las elecciones.</summary>
    public void Save()
    {
        PlayerPrefs.SetInt(GroundKey, Ground);
        Menu.Save(MenuKey);
        Game.Save(GameKey);
        PlayerPrefs.SetInt(LinkedKey, Linked ? 1 : 0);
        PlayerPrefs.SetInt(LightningKey, Lightning ? 1 : 0);
        PlayerPrefs.Save();
    }

    /// <summary>Tipo de cielo y color elegidos.</summary>
    internal sealed class Choice
    {
        /// <summary>Tipo de cielo.</summary>
        public SkyMode Mode;
        /// <summary>Posición del color elegido; solo se usa con el cielo de color sólido.</summary>
        public int ColorIndex;

        /// <summary>Carga una elección guardada.</summary>
        /// <param name="key">Prefijo con el que se guardan las preferencias.</param>
        public Choice(string key)
        {
            Mode = (SkyMode)Mathf.Clamp(PlayerPrefs.GetInt(key), 0, (int)SkyMode.Storm);
            ColorIndex = Mathf.Clamp(PlayerPrefs.GetInt(key + ".Color"), 0, Colors.Length - 1);
        }

        /// <summary>Copia la elección de otro cielo.</summary>
        /// <param name="source">Elección que se copia.</param>
        public void CopyFrom(Choice source)
        {
            Mode = source.Mode;
            ColorIndex = source.ColorIndex;
        }

        /// <summary>Guarda el tipo de cielo y el color.</summary>
        /// <param name="key">Prefijo con el que se guardan las preferencias.</param>
        public void Save(string key)
        {
            PlayerPrefs.SetInt(key, (int)Mode);
            PlayerPrefs.SetInt(key + ".Color", ColorIndex);
        }
    }
}
