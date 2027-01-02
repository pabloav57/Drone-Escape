using UnityEngine;

/// <summary>Movimiento de un dron normal: avanza hacia el jugador oscilando y puntúa una sola vez.</summary>
public class ObstacleMovement : MonoBehaviour
{
    [Tooltip("Puntos que da al esquivarlo.")]
    [SerializeField, Min(1)] private int scoreValue = 1;

    private Rigidbody body;
    private Vector2 lanePosition;
    private float sway;
    private float age;
    private float phase;
    private bool scored;

    /// <summary>Posición en el eje de avance.</summary>
    public float Z => body.position.z;

    /// <summary>Coloca el dron, lo prepara para reutilizarlo y lo activa.</summary>
    /// <param name="position">Punto de aparición.</param>
    /// <param name="swayAmount">Cuánto se balancea.</param>
    public void Place(Vector3 position, float swayAmount)
    {
        if (body == null)
        {
            if (!TryGetComponent(out body))
            {
                body = gameObject.AddComponent<Rigidbody>();
            }

            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            foreach (Collider hitbox in GetComponentsInChildren<Collider>(true))
            {
                hitbox.isTrigger = true;
            }
        }

        lanePosition = new Vector2(position.x, position.y);
        sway = swayAmount;
        phase = Random.Range(0f, Mathf.PI * 2f);
        age = 0f;
        scored = false;
        transform.position = position;
        body.position = position;
        gameObject.SetActive(true);
    }

    /// <summary>Acerca el dron y lo balancea alrededor de su carril.</summary>
    /// <param name="distance">Metros que avanza.</param>
    /// <param name="step">Segundos del paso de física.</param>
    public void Advance(float distance, float step)
    {
        age += step;
        float x = lanePosition.x + Mathf.Sin(age * 2f + phase) * sway;
        float y = lanePosition.y + Mathf.Sin(age * 1.6f + phase) * sway;
        body.MovePosition(new Vector3(x, y, Z - distance));
    }

    /// <summary>Entrega los puntos del dron la primera vez que se piden.</summary>
    /// <returns>Los puntos que da, solo la primera vez.</returns>
    public int TakeScore()
    {
        if (scored)
        {
            return 0;
        }

        scored = true;
        return scoreValue;
    }
}
