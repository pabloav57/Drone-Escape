using UnityEngine;

/// <summary>Fachadas de los edificios: crea un material por color, con su textura de ventanas, y los reparte.</summary>
internal sealed class BuildingFacades
{
    private readonly Material[] materials;
    private readonly Color windowColor;
    private readonly Color warmWindowColor;
    private MaterialPropertyBlock properties;

    /// <summary>Crea los materiales.</summary>
    /// <param name="palette">Un color de fachada por material. No puede estar vacía.</param>
    /// <param name="window">Color de las ventanas encendidas frías.</param>
    /// <param name="warmWindow">Color de las ventanas encendidas cálidas.</param>
    public BuildingFacades(Color[] palette, Color window, Color warmWindow)
    {
        windowColor = window;
        warmWindowColor = warmWindow;
        materials = new Material[palette.Length];
        Shader shader = FindLitShader();

        for (int i = 0; i < palette.Length; i++)
        {
            Material material = new Material(shader);
            material.name = "Runtime_Building_Facade_" + i;
            material.color = palette[i];
            material.mainTexture = CreateFacadeTexture(palette[i], i);
            material.mainTextureScale = new Vector2(1f, 2f);
            materials[i] = material;
        }
    }

    /// <summary>Asigna fachada y escala de textura a un edificio según su posición y tamaño.</summary>
    /// <param name="building">Edificio que se decora.</param>
    /// <param name="height">Alto del obstáculo.</param>
    /// <param name="width">Ancho del obstáculo.</param>
    public void Apply(GameObject building, float height, float width)
    {
        Renderer renderer = building.GetComponentInChildren<Renderer>();
        if (renderer == null)
        {
            return;
        }

        int materialIndex = Mathf.Abs(Mathf.RoundToInt((building.transform.position.x * 3f) + (building.transform.position.z * 0.1f))) % materials.Length;
        renderer.sharedMaterial = materials[materialIndex];

        // La escala de la textura va por edificio sin clonar el material (renderer.material crea una copia cada vez).
        Vector4 textureScale = new Vector4(Mathf.Max(1f, width * 0.12f), Mathf.Max(1f, height * 0.18f), 0f, 0f);
        properties ??= new MaterialPropertyBlock();
        properties.SetVector("_BaseMap_ST", textureScale); // URP
        properties.SetVector("_MainTex_ST", textureScale); // Shader Standard
        renderer.SetPropertyBlock(properties);
    }

    /// <summary>Dibuja la textura de una fachada con ventanas.</summary>
    private Texture2D CreateFacadeTexture(Color baseColor, int seed)
    {
        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Point;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool frame = x % 16 == 0 || y % 18 == 0;
                bool window = x % 16 > 4 && x % 16 < 12 && y % 18 > 5 && y % 18 < 13;
                float facadeNoise = Mathf.PerlinNoise((x + seed * 17) * 0.06f, (y + seed * 31) * 0.06f) * 0.12f;
                Color color = Color.Lerp(baseColor * 0.85f, baseColor * 1.15f, facadeNoise);

                if (frame)
                {
                    color = Color.Lerp(color, Color.black, 0.18f);
                }
                else if (window)
                {
                    bool warm = ((x / 16) + (y / 18) + seed) % 5 == 0;
                    bool lit = ((x / 16) * 7 + (y / 18) * 3 + seed) % 4 != 0;
                    color = lit ? Color.Lerp(color, warm ? warmWindowColor : windowColor, 0.72f) : Color.Lerp(color, Color.black, 0.25f);
                }

                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply();
        return texture;
    }

    /// <summary>Busca un sombreador con luz disponible.</summary>
    private static Shader FindLitShader()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader != null)
        {
            return shader;
        }

        shader = Shader.Find("Standard");
        return shader != null ? shader : Shader.Find("Sprites/Default");
    }
}
