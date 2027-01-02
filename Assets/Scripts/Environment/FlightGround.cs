using UnityEngine;

/// <summary>Suelo de vuelo: sigue al dron, mezcla las pistas y el paisaje de cada zona.</summary>
internal sealed class FlightGround
{
    private static readonly int BiomeWeights = Shader.PropertyToID("_Biomes");
    private static readonly int Landscape = Shader.PropertyToID("_Landscape");
    private static readonly int MarkerIntensity = Shader.PropertyToID("_MarkerIntensity");
    private static readonly int Travel = Shader.PropertyToID("_Travel");

    // El orden coincide con los canales de _Biomes en el sombreador FlightGround (verde, carretera, desierto, nocturno).
    private static readonly Biome[] Biomes =
    {
        new Biome(new Color(0.45f, 0.58f, 0.72f, 1f), new Color(0.56f, 0.62f, 0.64f, 1f)),
        new Biome(new Color(0.35f, 0.45f, 0.55f, 1f), new Color(0.38f, 0.43f, 0.45f, 1f)),
        new Biome(new Color(0.58f, 0.56f, 0.48f, 1f), new Color(0.64f, 0.58f, 0.46f, 1f)),
        new Biome(new Color(0.16f, 0.22f, 0.31f, 1f), new Color(0.18f, 0.22f, 0.27f, 1f))
    };

    private readonly Renderer renderer;
    private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
    private readonly Vector3 basePosition;
    private readonly Transform followTarget;
    private readonly BuildingSpawner city;
    private Vector2 landscape;
    private Vector4 weights;
    private Vector4 previousWeights;
    private float transition;
    private int biomeIndex;

    /// <summary>Colores de la primera pista, para las escenas sin suelo.</summary>
    public static Biome DefaultBiome => Biomes[0];

    /// <summary>Colores de cielo y niebla de la pista actual.</summary>
    public Biome CurrentBiome => Biomes[biomeIndex];

    /// <summary>Prepara el suelo de la escena.</summary>
    /// <param name="ground">Renderer del suelo.</param>
    /// <param name="target">Dron al que sigue. Puede ser nulo.</param>
    /// <param name="buildings">Ciudad, para saber cuánto se ha avanzado. Puede ser nula.</param>
    public FlightGround(Renderer ground, Transform target, BuildingSpawner buildings)
    {
        renderer = ground;
        basePosition = ground.transform.position;
        followTarget = target;
        city = buildings;
    }

    /// <summary>Muestra al momento el suelo elegido.</summary>
    /// <param name="choice">0 sigue la puntuación; de 1 a 4, una pista fija.</param>
    public void Preview(int choice)
    {
        biomeIndex = Mathf.Max(0, choice - 1);
        weights = Vector4.zero;
        weights[biomeIndex] = 1f;
        properties.SetVector(BiomeWeights, weights);
        renderer.SetPropertyBlock(properties);
        transition = 1f;
    }

    /// <summary>Fija la intensidad de las balizas de la pista.</summary>
    /// <param name="intensity">Brillo de las balizas, de 0 a 1.</param>
    public void SetMarkerIntensity(float intensity)
    {
        properties.SetFloat(MarkerIntensity, intensity);
        renderer.SetPropertyBlock(properties);
    }

    /// <summary>Sigue al dron y mezcla la pista y el paisaje.</summary>
    /// <param name="choice">Suelo elegido.</param>
    /// <param name="score">Puntuación actual.</param>
    /// <param name="scorePerBiome">Puntos para cambiar de pista.</param>
    /// <param name="region">Zona de la etapa.</param>
    /// <param name="followStep">Cada cuántas unidades avanza el suelo.</param>
    /// <returns>Verdadero si acaba de cambiar la pista.</returns>
    public bool Update(int choice, int score, int scorePerBiome, FlightRegion region, float followStep)
    {
        if (followTarget != null)
        {
            float step = Mathf.Max(1f, followStep);
            float z = Mathf.Round(followTarget.position.z / step) * step;
            Vector3 center = basePosition + Vector3.forward * z;
            if (renderer.transform.position != center)
            {
                renderer.transform.position = center;
            }
        }

        bool changed = false;
        int biome = choice == 0 ? Mathf.Abs(score / Mathf.Max(1, scorePerBiome)) % Biomes.Length : choice - 1;
        if (biome != biomeIndex)
        {
            previousWeights = weights;
            biomeIndex = biome;
            transition = 0f;
            changed = true;
        }

        if (transition < 1f)
        {
            transition = Mathf.Min(1f, transition + Time.deltaTime / 2f);
            Vector4 target = Vector4.zero;
            target[biomeIndex] = 1f;
            weights = Vector4.Lerp(previousWeights, target, Mathf.SmoothStep(0f, 1f, transition));
        }

        properties.SetVector(BiomeWeights, weights);
        Vector2 outskirts = region switch
        {
            FlightRegion.Countryside => Vector2.right,
            FlightRegion.Mountains => Vector2.up,
            _ => Vector2.zero
        };
        landscape = Vector2.MoveTowards(landscape, outskirts, Time.deltaTime * 0.65f);
        properties.SetVector(Landscape, landscape);
        properties.SetFloat(Travel, city != null ? city.TravelDistance : 0f);
        renderer.SetPropertyBlock(properties);
        return changed;
    }

    /// <summary>Colores de una pista.</summary>
    internal readonly struct Biome
    {
        public readonly Color skyColor;
        public readonly Color fogColor;

        /// <summary>Guarda los dos colores.</summary>
        /// <param name="skyColor">Color del cielo en este terreno.</param>
        /// <param name="fogColor">Color de la niebla en este terreno.</param>
        public Biome(Color skyColor, Color fogColor)
        {
            this.skyColor = skyColor;
            this.fogColor = fogColor;
        }
    }
}
