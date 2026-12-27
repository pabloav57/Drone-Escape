using UnityEngine;

public class ErraticDroneMovement : MonoBehaviour
{
    private const float ChargeDuration = 1.4f;

    [SerializeField, Min(0f)] private float destabilizeRadius = 9f;
    [SerializeField, Min(0f)] private float destabilizeStrength = 0.42f;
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

    public bool IsThreatActive { get; private set; }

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

    public void BeginRetreat()
    {
        IsThreatActive = false;
        foreach (Collider hitbox in hitboxes)
        {
            hitbox.enabled = false;
        }

        Destroy(gameObject, 2f);
    }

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
        float lateralOffset = side * (4.5f + Mathf.Sin(age * 1.7f) * 1.75f);
        Vector3 destination = age < ChargeDuration
            ? new Vector3(chargeTarget.x, chargeTarget.y, target.position.z - 2f)
            : new Vector3(target.position.x + lateralOffset, flightHeight + Mathf.Sin(age * 2.2f) * 1.5f, target.position.z + 3.8f);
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
