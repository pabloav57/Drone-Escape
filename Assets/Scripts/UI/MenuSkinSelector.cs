using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Desplegable de skins del menú principal y vista previa en el dron.</summary>
public class MenuSkinSelector : MonoBehaviour
{
    /// <summary>Nombres en el mismo orden que las skins de <see cref="DroneSkinController"/>.</summary>
    private static readonly List<string> SkinNames = new List<string>
    {
        "Clásico",
        "Naranja",
        "Verde",
        "Azul",
        "Negro",
        "Blanco y Negro"
    };

    [Tooltip("Desplegable de skins. Si sus opciones no coinciden en número, se rellenan al empezar.")]
    [SerializeField] private Dropdown skinDropdown;

    [Tooltip("Texto que muestra el nombre de la skin elegida.")]
    [SerializeField] private Text skinPreviewText;

    /// <summary>Texto de la skin, para que el menú lo haga flotar.</summary>
    public Text PreviewText => skinPreviewText;

    /// <summary>Número de la skin elegida.</summary>
    public int SelectedSkin => skinDropdown != null ? skinDropdown.value : PlayerPrefs.GetInt(DroneSkinController.SkinKey, 0);

    /// <summary>Carga la skin guardada, conecta el desplegable y la aplica al dron.</summary>
    public void Initialize()
    {
        if (skinDropdown != null)
        {
            int saved = Mathf.Clamp(PlayerPrefs.GetInt(DroneSkinController.SkinKey, 0), 0, SkinNames.Count - 1);

            if (skinDropdown.options.Count != SkinNames.Count)
            {
                skinDropdown.ClearOptions();
                skinDropdown.AddOptions(SkinNames);
            }

            skinDropdown.onValueChanged.RemoveListener(OnSkinChanged);
            skinDropdown.SetValueWithoutNotify(saved);
            skinDropdown.onValueChanged.AddListener(OnSkinChanged);
        }

        RefreshPreview();
    }

    /// <summary>Guarda la skin elegida y actualiza la vista previa.</summary>
    private void OnSkinChanged(int value)
    {
        PlayerPrefs.SetInt(DroneSkinController.SkinKey, value);
        PlayerPrefs.Save();
        RefreshPreview();
    }

    /// <summary>Actualiza el texto y pinta los drones de la escena.</summary>
    private void RefreshPreview()
    {
        int skin = Mathf.Clamp(SelectedSkin, 0, SkinNames.Count - 1);

        if (skinPreviewText != null)
        {
            skinPreviewText.text = "Skin: " + SkinNames[skin];
        }

        foreach (DroneSkinController controller in FindObjectsByType<DroneSkinController>(FindObjectsInactive.Include))
        {
            controller.ApplySkin(skin);
        }

        // El dron del menú puede no tener el componente todavía.
        GameObject previewDrone = GameObject.Find("Drone Primary");
        if (previewDrone != null && previewDrone.GetComponent<DroneSkinController>() == null)
        {
            previewDrone.AddComponent<DroneSkinController>().ApplySkin(skin);
        }
    }
}
