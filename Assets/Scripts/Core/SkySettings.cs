using UnityEngine;

internal sealed class SkySettings
{
    public static readonly Color[] Colors =
    {
        new Color32(116, 150, 182, 255),
        new Color32(140, 144, 149, 255),
        new Color32(49, 61, 82, 255)
    };

    private const string GroundKey = "Landscape.Ground";
    // 0 sigue la puntuación. 1 a 4 corresponden a los canales del material de la pista.
    public int Ground { get; set; } = Mathf.Clamp(PlayerPrefs.GetInt(GroundKey), 0, 4);

    private const string MenuKey = "Sky.Menu";
    private const string GameKey = "Sky.Game";
    private const string LinkedKey = "Sky.Linked";
    private const string LightningKey = "Sky.Lightning";

    public bool Linked { get; private set; } = PlayerPrefs.GetInt(LinkedKey, 1) != 0;
    public bool Lightning { get; set; } = PlayerPrefs.GetInt(LightningKey, 1) != 0;
    public Choice Menu { get; private set; } = new Choice(MenuKey);
    private readonly Choice game = new Choice(GameKey);
    public Choice Game => Linked ? Menu : game;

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

    public void Save()
    {
        PlayerPrefs.SetInt(GroundKey, Ground);
        Menu.Save(MenuKey);
        Game.Save(GameKey);
        PlayerPrefs.SetInt(LinkedKey, Linked ? 1 : 0);
        PlayerPrefs.SetInt(LightningKey, Lightning ? 1 : 0);
        PlayerPrefs.Save();
    }

    internal sealed class Choice
    {
        public SkyMode Mode;
        public int ColorIndex;

        public Choice(string key)
        {
            Mode = (SkyMode)Mathf.Clamp(PlayerPrefs.GetInt(key), 0, (int)SkyMode.Storm);
            ColorIndex = Mathf.Clamp(PlayerPrefs.GetInt(key + ".Color"), 0, Colors.Length - 1);
        }

        public void CopyFrom(Choice source)
        {
            Mode = source.Mode;
            ColorIndex = source.ColorIndex;
        }

        public void Save(string key)
        {
            PlayerPrefs.SetInt(key, (int)Mode);
            PlayerPrefs.SetInt(key + ".Color", ColorIndex);
        }
    }
}
