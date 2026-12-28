using UnityEngine;

// Muestra el dron del menú principal a un lado del panel, girando y flotando, para ver la skin elegida.
public class MenuDroneShowcase : MonoBehaviour
{
    [Tooltip("Posición horizontal en pantalla: 0 es el borde izquierdo y 1 el derecho.")]
    [Range(0f, 1f)] public float screenPosition = 0.15f;
    [Tooltip("Grados que gira por segundo.")]
    public float turnSpeed = 25f;
    [Tooltip("Distancia que sube y baja al flotar.")]
    [Min(0f)] public float floatHeight = 0.2f;
    [Min(0f)] public float floatSpeed = 1.6f;

    private Camera menuCamera;
    private Vector3 startViewport;

    void Start()
    {
        menuCamera = Camera.main;
        if (menuCamera != null)
        {
            startViewport = menuCamera.WorldToViewportPoint(transform.position);
        }
    }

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
