using UnityEngine;

public class ObstacleMovement : MonoBehaviour
{
    [SerializeField, Min(1)] private int scoreValue = 1;

    private Rigidbody body;
    private Vector2 lanePosition;
    private float sway;
    private float age;
    private float phase;
    private bool scored;

    public float Z => body.position.z;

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

    public void Advance(float distance, float step)
    {
        age += step;
        float x = lanePosition.x + Mathf.Sin(age * 2f + phase) * sway;
        float y = lanePosition.y + Mathf.Sin(age * 1.6f + phase) * sway;
        body.MovePosition(new Vector3(x, y, Z - distance));
    }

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
