using System.Collections;
using UnityEngine;

/// <summary>Vuelo del dron: velocidad, inclinación, sonidos de movimiento y choques.</summary>
[RequireComponent(typeof(Rigidbody))]
public class DroneController : MonoBehaviour
{
    [Tooltip("Velocidad hacia los lados.")]
    [SerializeField] private float lateralSpeed = 5f;

    [Tooltip("Velocidad al subir y bajar.")]
    [SerializeField] private float verticalSpeed = 5f;

    [Tooltip("Velocidad de avance sin turbo. El generador de obstáculos también la usa.")]
    [SerializeField] private float forwardSpeed = 8f;

    [Tooltip("Multiplicador de velocidad de avance mientras mantienes pulsado Espacio.")]
    [Min(1f)]
    [SerializeField] private float turboMultiplier = 1.75f;

    [Tooltip("Grados que se inclina el dron al moverse a un lado.")]
    [SerializeField] private float tiltAngle = 30f;

    [Tooltip("Rapidez con la que se inclina y se endereza. Más alto, más brusco.")]
    [SerializeField] private float tiltSmoothness = 8f;

    [Tooltip("Rapidez con la que alcanza la velocidad pedida. Más bajo, más inercia.")]
    [SerializeField] private float movementSmoothness = 10f;

    [Tooltip("Distancia máxima a cada lado. Al empezar, nunca queda por debajo de 36.")]
    [SerializeField] private float horizontalLimit = 36f;

    [Tooltip("Altura mínima de vuelo.")]
    [SerializeField] private float minHeight = 1.5f;

    [Tooltip("Altura máxima de vuelo.")]
    [SerializeField] private float maxHeight = 18f;

    [Tooltip("Color que toma el dron al chocar.")]
    [SerializeField] private Color crashTint = new Color(1f, 0.3f, 0.3f, 1f);

    [Tooltip("Segundos que dura ese color.")]
    [SerializeField] private float crashFlashDuration = 0.35f;

    [Tooltip("Rapidez con la que se recupera tras el empujón del perseguidor.")]
    [SerializeField] private float instabilityRecoverySpeed = 2.4f;

    [Tooltip("Fuerza máxima de ese empujón.")]
    [SerializeField] private float maxInstability = 0.85f;

    private bool isColliding;
    private Rigidbody rb;
    private DroneInput pilotInput;
    private Vector3 smoothedVelocity;
    private Vector2 instabilityInput;
    private Renderer[] droneRenderers;
    private CameraFollow cameraFollow;
    private Coroutine crashFlashRoutine;
    private DroneSkinController skinController;

    [Tooltip("Sonido del turbo.")]
    [SerializeField] private SpaceSoundController spaceSoundController;

    [Tooltip("Sonidos al moverse en cada dirección.")]
    [SerializeField] private MovementSoundController movementSoundController;

    [Tooltip("Partida en curso. Sin ella el dron vuela sin pausa ni Game Over.")]
    [SerializeField] private GameController gameController;

    /// <summary>Velocidad de avance sin turbo.</summary>
    public float ForwardSpeed => forwardSpeed;

    /// <summary>Altura mínima de vuelo.</summary>
    public float MinHeight => minHeight;

    /// <summary>Altura máxima de vuelo.</summary>
    public float MaxHeight => maxHeight;

    /// <summary>Velocidad de avance con turbo.</summary>
    public float MaxForwardSpeed => forwardSpeed * Mathf.Max(1f, turboMultiplier);
    /// <summary>Indica si el turbo está activo.</summary>
    public bool TurboActive { get; private set; }

    /// <summary>Configura el Rigidbody, la skin y los controles.</summary>
    void Start()
    {
        horizontalLimit = Mathf.Max(horizontalLimit, 36f);

        rb = GetComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY;

        droneRenderers = GetComponentsInChildren<Renderer>(true);
        cameraFollow = FindAnyObjectByType<CameraFollow>();
        skinController = GetComponent<DroneSkinController>();
        if (skinController == null)
        {
            skinController = gameObject.AddComponent<DroneSkinController>();
        }

        skinController.ApplySkin(PlayerPrefs.GetInt(DroneSkinController.SkinKey, 0));

        if (!TryGetComponent(out pilotInput))
        {
            pilotInput = gameObject.AddComponent<DroneInput>();
        }

        pilotInput.Initialize(RunSettings.Control, gameController);
    }

    /// <summary>Mueve e inclina el dron en el paso de física. Quieto si ha chocado o la partida está parada.</summary>
    void FixedUpdate()
    {
        if (isColliding)
        {
            StopMovement();
            return;
        }

        if (gameController != null && !gameController.IsPlaying)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            return;
        }

        Vector2 input = Vector2.ClampMagnitude(pilotInput.Direction + instabilityInput, 1f);
        instabilityInput = Vector2.Lerp(instabilityInput, Vector2.zero, instabilityRecoverySpeed * Time.fixedDeltaTime);

        MoveDrone(input);
        RotateDrone(input.x);
    }

    /// <summary>Lee el control y actualiza el turbo y los sonidos.</summary>
    void Update()
    {
        if (isColliding || (gameController != null && !gameController.IsPlaying))
        {
            TurboActive = false;
            pilotInput.Release();
            movementSoundController?.StopMovementSounds();
            spaceSoundController?.StopSpaceSound();
            return;
        }

        pilotInput.Read();
        TurboActive = pilotInput.TurboPressed;
        HandleMovementSounds(pilotInput.Direction.x, pilotInput.Direction.y);
    }

    /// <summary>Choque con un colisionador sólido.</summary>
    void OnCollisionEnter(Collision collision)
    {
        if (IsDangerousHit(collision.transform))
        {
            Crash();
        }
    }

    /// <summary>Choque con un drone, cuyos colisionadores son activadores.</summary>
    void OnTriggerEnter(Collider other)
    {
        if (IsDangerousHit(other.transform))
        {
            Crash();
        }
    }

    /// <summary>Toma la postura actual del móvil como punto de reposo.</summary>
    public void RecenterGyroscope()
    {
        if (pilotInput != null)
        {
            pilotInput.Recenter();
        }
    }

    /// <summary>Empuja el dron, como cuando pasa cerca el perseguidor.</summary>
    public void ApplyInstability(Vector2 impulse)
    {
        if (isColliding)
        {
            return;
        }

        instabilityInput = Vector2.ClampMagnitude(instabilityInput + impulse, maxInstability);
    }

    /// <summary>Detiene el dron, lanza los efectos y termina la partida.</summary>
    private void Crash()
    {
        if (isColliding)
        {
            return;
        }

        isColliding = true;
        TurboActive = false;
        movementSoundController?.StopMovementSounds();
        spaceSoundController?.StopSpaceSound();
        cameraFollow?.PlayCrashFeedback();
        gameController?.PlayImpactFeedback(transform.position);

        if (crashFlashRoutine != null)
        {
            StopCoroutine(crashFlashRoutine);
        }

        crashFlashRoutine = StartCoroutine(CrashFlashRoutine());
        gameController?.EndGame();
    }

    /// <summary>Indica si lo tocado, o alguno de sus padres, es un obstáculo o un edificio.</summary>
    private bool IsDangerousHit(Transform hitTransform)
    {
        Transform current = hitTransform;
        while (current != null)
        {
            if (current.GetComponent<ObstacleSpawner>() != null || current.GetComponent<BuildingSpawner>() != null)
            {
                return false;
            }

            if (current.TryGetComponent(out ErraticDroneMovement pursuer))
            {
                return pursuer.IsThreatActive;
            }

            if (current.GetComponent<ObstacleMovement>() != null)
            {
                return true;
            }

            if (current.CompareTag("Building"))
            {
                return true;
            }

            current = current.parent;
        }

        return false;
    }

    /// <summary>Calcula la velocidad hacia la posición siguiente sin salir de los límites.</summary>
    private void MoveDrone(Vector2 input)
    {
        float speed = TurboActive ? MaxForwardSpeed : forwardSpeed;
        Vector3 targetVelocity = new Vector3(input.x * lateralSpeed, input.y * verticalSpeed, speed);
        smoothedVelocity = Vector3.Lerp(smoothedVelocity, targetVelocity, movementSmoothness * Time.fixedDeltaTime);

        Vector3 nextPosition = rb.position + (smoothedVelocity * Time.fixedDeltaTime);
        nextPosition.x = Mathf.Clamp(nextPosition.x, -horizontalLimit, horizontalLimit);
        nextPosition.y = Mathf.Clamp(nextPosition.y, minHeight, maxHeight);

        // Se mueve por velocidad: con MovePosition un Rigidbody no cinemático no se interpola y el dron tiembla.
        rb.linearVelocity = (nextPosition - rb.position) / Time.fixedDeltaTime;
    }

    /// <summary>Inclina el dron hacia el lado al que se mueve.</summary>
    private void RotateDrone(float horizontalInput)
    {
        float targetTilt = -horizontalInput * tiltAngle;
        Quaternion targetRotation = Quaternion.Euler(0f, 0f, targetTilt);
        Quaternion nextRotation = Quaternion.Slerp(rb.rotation, targetRotation, tiltSmoothness * Time.fixedDeltaTime);
        float rollStep = Mathf.DeltaAngle(rb.rotation.eulerAngles.z, nextRotation.eulerAngles.z);
        rb.angularVelocity = new Vector3(0f, 0f, rollStep * Mathf.Deg2Rad / Time.fixedDeltaTime);
    }

    /// <summary>Elige el sonido según la dirección y avisa del turbo.</summary>
    private void HandleMovementSounds(float horizontalInput, float verticalInput)
    {
        float movementIntensity = Mathf.Clamp01(new Vector2(horizontalInput, verticalInput).magnitude);

        if (horizontalInput < -0.1f)
        {
            movementSoundController?.PlaySound(movementSoundController.LeftSound);
        }
        else if (horizontalInput > 0.1f)
        {
            movementSoundController?.PlaySound(movementSoundController.RightSound);
        }
        else if (verticalInput > 0.1f)
        {
            movementSoundController?.PlaySound(movementSoundController.UpSound);
        }
        else if (verticalInput < -0.1f)
        {
            movementSoundController?.PlaySound(movementSoundController.DownSound);
        }
        else
        {
            movementSoundController?.StopMovementSounds();
        }

        movementSoundController?.SetMovementState(movementIntensity, TurboActive);
        spaceSoundController?.SetBoostActive(TurboActive);
    }

    /// <summary>Deja el dron quieto y en silencio.</summary>
    private void StopMovement()
    {
        smoothedVelocity = Vector3.Lerp(smoothedVelocity, Vector3.zero, Time.fixedDeltaTime * 4f);
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        movementSoundController?.StopMovementSounds();
        spaceSoundController?.StopSpaceSound();
    }

    /// <summary>Tiñe el dron un momento y recupera sus colores.</summary>
    private IEnumerator CrashFlashRoutine()
    {
        Color[] originalColors = new Color[droneRenderers.Length];

        for (int i = 0; i < droneRenderers.Length; i++)
        {
            if (droneRenderers[i] != null && droneRenderers[i].material.HasProperty("_Color"))
            {
                originalColors[i] = droneRenderers[i].material.color;
                droneRenderers[i].material.color = crashTint;
            }
        }

        yield return new WaitForSecondsRealtime(crashFlashDuration);

        for (int i = 0; i < droneRenderers.Length; i++)
        {
            if (droneRenderers[i] != null && droneRenderers[i].material.HasProperty("_Color"))
            {
                droneRenderers[i].material.color = originalColors[i];
            }
        }

        crashFlashRoutine = null;
    }
}
