using UnityEngine;

/// <summary>Muestra el dron del menú principal a un lado del panel, girando y flotando, para ver la skin elegida.</summary>
public class MenuDroneShowcase : MonoBehaviour
{
    [Header("Dron del menú")]
    [Tooltip("Posición horizontal en pantalla: 0 es el borde izquierdo y 1 el derecho.")]
    [SerializeField, Range(0f, 1f)] private float screenPosition = 0.15f;
    [Tooltip("Grados que gira por segundo.")]
    [SerializeField] private float turnSpeed = 25f;
    [Tooltip("Distancia que sube y baja al flotar.")]
    [SerializeField, Min(0f)] private float floatHeight = 0.2f;
    [Tooltip("Rapidez con la que flota.")]
    [SerializeField, Min(0f)] private float floatSpeed = 1.6f;

    private Camera menuCamera;
    private Vector3 startViewport;

    /// <summary>Recuerda a qué altura y distancia de la cámara está el dron.</summary>
    void Start()
    {
        menuCamera = Camera.main;
        if (menuCamera != null)
        {
            startViewport = menuCamera.WorldToViewportPoint(transform.position);
        }
    }

    /// <summary>Gira el dron y lo recoloca en pantalla.</summary>
    void Update()
    {
        if (menuCamera == null)
        {
            return;
        }

        transform.Rotate(0f, turnSpeed * Time.unscaledDeltaTime, 0f, Space.World);

        // Se calcula en cada fotograma para que quede junto al panel en cualquier proporción de pantalla.
        Vector3 position = menuCamera.ViewportToWorldPoint(new Vector3(screenPosition, startViewport.y, startViewport.z));
        position.y += Mathf.Sin(Time.unscaledTime * floatSpeed) * floatHeight;
        transform.position = position;
    }
}
