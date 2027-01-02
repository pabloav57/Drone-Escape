using System.Collections.Generic;
using UnityEngine;

/// <summary>Geometría compartida por todos los obstáculos laterales de una partida.</summary>
internal sealed class FlightScenery
{
    private readonly Mesh building;
    private readonly Material originalMaterial;
    private readonly Mesh pine;
    private readonly Mesh tree;
    private readonly Mesh mountain;
    private readonly Mesh hill;
    private readonly Material landscape;
    private readonly Texture2D palette;

    /// <summary>Crea las mallas y el material a partir del prefab de edificio.</summary>
    /// <param name="prefab">Prefab del edificio, del que se toman la malla y el material.</param>
    public FlightScenery(GameObject prefab)
    {
        building = prefab.GetComponent<MeshFilter>().sharedMesh;
        originalMaterial = prefab.GetComponent<MeshRenderer>().sharedMaterial;
        pine = MakeTree(true);
        tree = MakeTree(false);
        mountain = MakeMountain();
        var slope = new Shape();
        slope.Band(0, 0.5f, 0.75f, 0.33f, 2);
        slope.Band(0.75f, 0.33f, 1, 0, 3);
        hill = slope.Build("Colina");

        palette = new Texture2D(8, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        palette.SetPixels32(new Color32[]
        {
            new(117, 75, 49, 255), new(30, 94, 72, 255), new(59, 136, 81, 255), new(133, 177, 69, 255),
            new(72, 84, 99, 255), new(104, 119, 131, 255), new(147, 161, 174, 255), new(238, 246, 255, 255)
        });
        palette.Apply(false, true);
        landscape = new Material(Shader.Find("Universal Render Pipeline/Lit")) { mainTexture = palette };
        landscape.SetFloat("_Smoothness", 0f);
    }

    /// <summary>Da a un obstáculo la forma y los colisionadores de la zona.</summary>
    /// <param name="item">Obstáculo lateral que cambia de aspecto.</param>
    /// <param name="region">Zona del recorrido.</param>
    /// <param name="width">Ancho del obstáculo.</param>
    /// <param name="height">Alto del obstáculo.</param>
    public void Apply(GameObject item, FlightRegion region, float width, float height)
    {
        bool city = region == FlightRegion.City;
        bool mountains = region == FlightRegion.Mountains;
        bool left = item.transform.position.x < 0;
        Mesh mesh = city ? building : mountains ? mountain : (height > 19 ? pine : tree);
        float sizeY = mountains ? height * 1.18f : city ? height : height * 0.75f;
        Vector3 position = item.transform.position;
        position.y = sizeY * 0.5f;
        item.transform.position = position;
        item.transform.localScale = new Vector3(width, sizeY, width);

        item.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = item.GetComponent<MeshRenderer>();
        renderer.SetPropertyBlock(null);
        renderer.sharedMaterial = city ? originalMaterial : landscape;

        // Solo la ciudad usa cajas. El jugador puede pasar junto a las laderas y bajo las copas.
        item.GetComponent<BoxCollider>().enabled = city;
        if (!item.TryGetComponent(out MeshCollider shape) && !city)
        {
            shape = item.AddComponent<MeshCollider>();
        }
        if (shape != null)
        {
            shape.enabled = !city;
            if (!city) shape.sharedMesh = mesh;
        }

        // Segunda línea fuera de la zona de vuelo, sin colisiones.
        Transform horizon = item.transform.Find("Horizonte");
        if (city)
        {
            if (horizon != null) horizon.gameObject.SetActive(false);
            return;
        }

        if (horizon == null)
        {
            horizon = new GameObject("Horizonte", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            horizon.SetParent(item.transform, false);
            var distant = horizon.GetComponent<MeshRenderer>();
            distant.sharedMaterial = landscape;
            distant.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        horizon.gameObject.SetActive(true);
        horizon.GetComponent<MeshFilter>().sharedMesh = mountains ? mountain : hill;
        float ridgeHeight = mountains ? 2.25f : 0.55f;
        horizon.localScale = new Vector3(6f, ridgeHeight, 5f);
        horizon.localPosition = new Vector3((left ? -1 : 1) * (43f / width + 2.5f), (ridgeHeight - 1f) / 2f, 0);
    }

    /// <summary>Destruye las mallas, el material y la textura creados.</summary>
    public void Dispose()
    {
        Object.Destroy(landscape);
        Object.Destroy(palette);
        Object.Destroy(pine);
        Object.Destroy(tree);
        Object.Destroy(mountain);
        Object.Destroy(hill);
    }

    /// <summary>Crea la malla de un pino o de un árbol redondeado.</summary>
    private static Mesh MakeTree(bool conifer)
    {
        var shape = new Shape();
        shape.Band(0, 0.078f, 0.49f, 0.055f, 0);
        if (conifer)
        {
            shape.Band(0.19f, 0.50f, 0.66f, 0f, 1);
            shape.Band(0.39f, 0.41f, 0.83f, 0f, 2);
            shape.Band(0.59f, 0.30f, 1f, 0f, 2);
        }
        else
        {
            shape.Band(0.29f, 0f, 0.48f, 0.49f, 1);
            shape.Band(0.48f, 0.49f, 0.78f, 0.42f, 2);
            shape.Band(0.78f, 0.42f, 1f, 0f, 3);
        }
        return shape.Build(conifer ? "Pino" : "Árbol");
    }

    /// <summary>Crea la malla de un pico.</summary>
    private static Mesh MakeMountain()
    {
        var shape = new Shape();
        shape.Band(0, 0.5f, 0.40f, 0.36f, 4, true);
        shape.Band(0.40f, 0.36f, 0.69f, 0.21f, 5, true);
        shape.Band(0.69f, 0.21f, 0.78f, 0.15f, 6, true);
        shape.Band(0.78f, 0.15f, 1f, 0f, 7, true);
        return shape.Build("Pico");
    }

    /// <summary>Anillos de ocho caras con normales planas. Cada triángulo toma un tono de la paleta.</summary>
    private sealed class Shape
    {
        private readonly List<Vector3> vertices = new();
        private readonly List<Vector2> uv = new();
        private readonly List<int> indices = new();

        /// <summary>Vértice de un anillo; en las rocas se deforma.</summary>
        private static Vector3 Point(int i, float y, float radius, bool rock)
        {
            float angle = (i % 8) * Mathf.PI / 4f;
            float offset = 0f;
            if (rock)
            {
                offset = 0.105f * y;
                radius *= 0.91f + 0.09f * Mathf.Cos(3 * angle);
                if (y > 0 && y < 1) y += 0.075f * Mathf.Sin(3 * angle + 5 * y);
            }
            return new Vector3(radius * Mathf.Cos(angle) + offset, y - 0.5f, radius * Mathf.Sin(angle));
        }

        /// <summary>Añade una franja entre dos anillos.</summary>
        /// <param name="bottom">Altura inferior, de 0 a 1.</param>
        /// <param name="r0">Radio inferior.</param>
        /// <param name="top">Altura superior, de 0 a 1.</param>
        /// <param name="r1">Radio superior.</param>
        /// <param name="color">Índice en la paleta.</param>
        /// <param name="rock">True para un contorno irregular de roca.</param>
        public void Band(float bottom, float r0, float top, float r1, int color, bool rock = false)
        {
            for (int i = 0; i < 8; i++)
            {
                var a = Point(i, bottom, r0, rock);
                var b = Point(i, top, r1, rock);
                var c = Point(i + 1, top, r1, rock);
                var d = Point(i + 1, bottom, r0, rock);
                if (r0 > 0) Triangle(a, b, d, color);
                if (r1 > 0) Triangle(d, b, c, color);
            }
        }

        /// <summary>Añade un triángulo de un color de la paleta.</summary>
        private void Triangle(Vector3 a, Vector3 b, Vector3 c, int color)
        {
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            for (int i = 0; i < 3; i++)
            {
                indices.Add(indices.Count);
                uv.Add(new Vector2((color + 0.5f) / 8, 0.5f));
            }
        }

        /// <summary>Genera la malla.</summary>
        /// <param name="name">Nombre de la malla.</param>
        /// <returns>La malla terminada.</returns>
        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
