using UnityEngine;

/// <summary>Tiñe el dron con la skin elegida en el menú.</summary>
public class DroneSkinController : MonoBehaviour
{
    public const string SkinKey = "SelectedSkin";

    private static readonly Color[] SkinColors =
    {
        new Color(1f, 1f, 1f),
        new Color(1f, 0.58f, 0.18f),
        new Color(0.34f, 0.88f, 0.42f),
        new Color(0.28f, 0.62f, 1f),
        new Color(0.2f, 0.2f, 0.22f),
        new Color(0.92f, 0.92f, 0.92f)
    };

    [Tooltip("Cuánto tiñe el color de la skin: 1 es el color puro y menos lo acerca al blanco.")]
    [Range(0.35f, 1.5f)]
    [SerializeField] private float tintStrength = 0.85f;

    private Renderer[] cachedRenderers;

    /// <summary>Guarda los Renderer del dron y de sus hijos.</summary>
    void Awake()
    {
        cachedRenderers = GetComponentsInChildren<Renderer>(true);
    }

    /// <summary>Aplica la skin guardada cada vez que se activa el objeto.</summary>
    void OnEnable()
    {
        ApplySavedSkin();
    }

    /// <summary>Aplica la skin guardada en las preferencias.</summary>
    public void ApplySavedSkin()
    {
        ApplySkin(PlayerPrefs.GetInt(SkinKey, 0));
    }

    /// <summary>Tiñe el dron con una de las skins.</summary>
    /// <param name="skinIndex">Posición en la lista de colores; se ajusta si queda fuera.</param>
    public void ApplySkin(int skinIndex)
    {
        if (cachedRenderers == null || cachedRenderers.Length == 0)
        {
            return;
        }

        skinIndex = Mathf.Clamp(skinIndex, 0, SkinColors.Length - 1);
        Color targetTint = SkinColors[skinIndex];
        Color appliedColor = Color.Lerp(Color.white, targetTint, tintStrength);

        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            if (cachedRenderers[i] == null)
            {
                continue;
            }

            Material[] materials = cachedRenderers[i].materials;
            for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
            {
                ApplyColorToMaterial(materials[materialIndex], appliedColor);
            }
        }
    }

    /// <summary>Pone el color en las propiedades que use el material.</summary>
    private void ApplyColorToMaterial(Material material, Color color)
    {
        if (material == null)
        {
            return;
        }

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }

        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", color);
        }
    }
}
