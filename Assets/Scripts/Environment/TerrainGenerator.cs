using UnityEngine;

/// <summary>Genera un terreno con ruido Perlin y lo cubre de planos. Ninguna escena ni prefab lo usa ahora.</summary>
public class TerrainGenerator : MonoBehaviour
{
    [Header("Relieve")]
    [Tooltip("Ancho del terreno en muestras de altura.")]
    [Min(1)]
    [SerializeField] private int width = 512;  // Ancho del terreno
    [Tooltip("Largo del terreno en muestras de altura.")]
    [SerializeField] private int height = 512; // Altura del terreno
    [Tooltip("Escala del ruido. Más valor, colinas más suaves.")]
    [SerializeField] private float detail = 10f;  // Detalle de la textura
    [Tooltip("Referencia al jugador. No se usa todavía.")]
    [SerializeField] private Transform player;  // Referencia al jugador
    [Tooltip("Plano que se repite sobre el terreno.")]
    [SerializeField] private GameObject planePrefab;  // Prefab de Plane para el terreno
    [Tooltip("Escala de cada plano y separación entre ellos. Al menos 1.")]
    [Min(1f)]
    [SerializeField] private float planeScale = 2f;  // Escala del Plane

    /// <summary>Crea el terreno, su colisionador y los planos.</summary>
    void Start()
    {
        // Crear el terreno
        Terrain terrain = Terrain.CreateTerrainGameObject(new TerrainData()).GetComponent<Terrain>();
        
        // Configurar el tamaño del terreno
        terrain.terrainData = GenerateTerrainData(terrain.terrainData);

        // Asegurarse de que el terreno tenga un Terrain Collider
        if (terrain.gameObject.GetComponent<TerrainCollider>() == null)
        {
            TerrainCollider terrainCollider = terrain.gameObject.AddComponent<TerrainCollider>();
            terrainCollider.terrainData = terrain.terrainData;  // Asignar la data del terreno al collider
        }

        // Añadir los planes sobre el terreno
        AddPlanesToTerrain(terrain);
    }

    /// <summary>Aplica al terreno la resolución y las alturas.</summary>
    TerrainData GenerateTerrainData(TerrainData terrainData)
    {
        terrainData.heightmapResolution = Mathf.Max(width, height) + 1;
        terrainData.SetHeights(0, 0, GenerateHeights());
        return terrainData;
    }

    /// <summary>Calcula las alturas con ruido Perlin.</summary>
    float[,] GenerateHeights()
    {
        float[,] heights = new float[width, height];
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                heights[x, y] = Mathf.PerlinNoise(x / detail, y / detail);
            }
        }
        return heights;
    }

    /// <summary>Coloca copias del plano siguiendo la altura del terreno.</summary>
    void AddPlanesToTerrain(Terrain terrain)
    {
        if (planePrefab == null)
        {
            Debug.LogError("El prefab del plane no está asignado.");
            return;
        }

        for (int x = 0; x < width; x += (int)planeScale)
        {
            for (int y = 0; y < height; y += (int)planeScale)
            {
                float terrainHeight = terrain.terrainData.GetHeight(x, y);
                Vector3 spawnPosition = new Vector3(x, terrainHeight, y);
                GameObject planeInstance = Instantiate(planePrefab, spawnPosition, Quaternion.identity);
                planeInstance.transform.localScale = new Vector3(planeScale, 1, planeScale);
            }
        }
    }
}
