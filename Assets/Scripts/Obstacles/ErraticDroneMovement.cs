using UnityEngine;

/// <summary>Dron perseguidor: embiste hacia donde se avisó, te sigue de lado y te desestabiliza.</summary>
public class ErraticDroneMovement : MonoBehaviour
{
    private const float ChargeDuration = 1.4f;
    private const float BobAmplitude = 1.5f;
    private const float FollowDistance = 3.8f;
    // Sideways gap and depth at which the pursuer can overtake the pilot without touching.
    private const float PassingGap = 5.5f;
    private const float WaitingDistance = 4f;

    [Header("Desestabilización")]
    [Tooltip("Distancia a la que empuja al jugador. 0 no empuja.")]
    [SerializeField, Min(0f)] private float destabilizeRadius = 9f;
    [Tooltip("Fuerza de cada empujón.")]
    [SerializeField, Min(0f)] private float destabilizeStrength = 0.42f;
    [Tooltip("Segundos mínimos entre un empujón y el siguiente.")]
    [SerializeField, Min(0.05f)] private float destabilizeCooldown = 0.35f;

    private Transform target;
    private DroneController pilot;
    private Rigidbody body;
    private Collider[] hitboxes;
    private Vector2 chargeTarget;
    private float speed;
    private float side;
    private float flightHeight;
    private float age;
    private float nextDestabilizeTime;
    private bool sideChosen;
    private bool inPosition;

    /// <summary>True mientras el perseguidor está atacando.</summary>
    public bool IsThreatActive { get; private set; }

    /// <summary>Prepara el cuerpo, los colisionadores y el color, y empieza la embestida.</summary>
    /// <param name="player">Dron del jugador.</param>
    /// <param name="warnedPosition">Posición del jugador cuando sonó el aviso.</param>
    /// <param name="approachSide">Lado por el que entra: -1 izquierda, 1 derecha.</param>
    /// <param name="approachSpeed">Velocidad de acercamiento.</param>
    public void BeginPursuit(Transform player, Vector2 warnedPosition, float approachSide, float approachSpeed)
    {
        target = player;
        pilot = player.GetComponent<DroneController>();
        chargeTarget = warnedPosition;
        side = approachSide;
        speed = approachSpeed;
        flightHeight = transform.position.y;
        IsThreatActive = true;

        gameObject.tag = "Obstacle";
        if (!TryGetComponent(out body))
        {
            body = gameObject.AddComponent<Rigidbody>();
        }

        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;

        hitboxes = GetComponentsInChildren<Collider>(true);
        if (hitboxes.Length == 0)
        {
            SphereCollider fallback = gameObject.AddComponent<SphereCollider>();
            fallback.radius = 1.25f;
            hitboxes = new Collider[] { fallback };
        }

        foreach (Collider hitbox in hitboxes)
        {
            hitbox.isTrigger = true;
        }

        Color warningColor = new Color(1f, 0.18f, 0.08f);
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_BaseColor", warningColor);
        properties.SetColor("_Color", warningColor);
        foreach (Renderer part in GetComponentsInChildren<Renderer>())
        {
            part.SetPropertyBlock(properties);
        }
    }

    /// <summary>Deja de ser peligroso, se aleja y se destruye.</summary>
    public void BeginRetreat()
    {
        IsThreatActive = false;
        foreach (Collider hitbox in hitboxes)
        {
            hitbox.enabled = false;
        }

        Destroy(gameObject, 2f);
    }

    /// <summary>Punto al que se dirige después de embestir: a un lado del jugador y un poco por delante.</summary>
    private Vector3 FollowPoint()
    {
        // Stay on the side the charge ended on, so it never cuts across the pilot.
        if (!sideChosen)
        {
            sideChosen = true;
            side = body.position.x < target.position.x ? -1f : 1f;
        }

        float gap = 4.5f + Mathf.Sin(age * 1.7f) * 1.75f;
        float depth = FollowDistance;
        inPosition |= body.position.z - target.position.z >= FollowDistance - 0.3f;
        if (!inPosition)
        {
            gap = Mathf.Max(gap, PassingGap);
            // Move out sideways first, staying behind, and only then pull ahead.
            if (Mathf.Abs(body.position.x - target.position.x) < PassingGap - 1f)
            {
                depth = -WaitingDistance;
            }
        }

        // Keep the whole bobbing motion above the lowest height the pilot can fly.
        float floor = pilot != null ? pilot.MinHeight : 1.5f;
        float bobCenter = Mathf.Max(flightHeight, floor + BobAmplitude);
        return new Vector3(target.position.x + side * gap, bobCenter + Mathf.Sin(age * 2.2f) * BobAmplitude, target.position.z + depth);
    }

    /// <summary>Avanza hacia su destino y, si está cerca, empuja al jugador.</summary>
    void FixedUpdate()
    {
        if (target == null || body == null)
        {
            return;
        }

        float step = Time.fixedDeltaTime;
        if (!IsThreatActive)
        {
            Vector3 retreat = new Vector3(side * 0.35f, 0.4f, -1f);
            body.MovePosition(body.position + retreat * (speed * 1.5f * step));
            return;
        }

        age += step;
        flightHeight = Mathf.MoveTowards(flightHeight, target.position.y, 2.6f * step);
        Vector3 destination = age < ChargeDuration
            ? new Vector3(chargeTarget.x, chargeTarget.y, target.position.z - 2f)
            : FollowPoint();
        body.MovePosition(Vector3.MoveTowards(body.position, destination, speed * step));

        if (pilot == null || Time.time < nextDestabilizeTime ||
            (body.position - target.position).sqrMagnitude > destabilizeRadius * destabilizeRadius)
        {
            return;
        }

        Vector2 impulse = new Vector2(-side, Mathf.Sin(age * 4f) * 0.45f) * destabilizeStrength;
        pilot.ApplyInstability(impulse);
        nextDestabilizeTime = Time.time + destabilizeCooldown;
    }
}
