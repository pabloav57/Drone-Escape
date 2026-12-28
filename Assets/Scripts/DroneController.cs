using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

[RequireComponent(typeof(Rigidbody))]
public class DroneController : MonoBehaviour
{
    private const string SkinKey = "SelectedSkin";

    public float lateralSpeed = 5f;
    public float verticalSpeed = 5f;
    public float forwardSpeed = 8f;
    [Tooltip("Multiplicador de velocidad de avance mientras mantienes pulsado Espacio.")]
    [Min(1f)] public float turboMultiplier = 1.75f;

    public float tiltAngle = 30f;
    public float tiltSmoothness = 8f;
    public float movementSmoothness = 10f;
    public float horizontalLimit = 36f;
    public float minHeight = 1.5f;
    public float maxHeight = 18f;
    public Color crashTint = new Color(1f, 0.3f, 0.3f, 1f);
    public float crashFlashDuration = 0.35f;
    public float instabilityRecoverySpeed = 2.4f;
    public float maxInstability = 0.85f;

    [Header("Control por inclinación (móvil)")]
    [Tooltip("Grados de inclinación con los que el dron alcanza la velocidad máxima. Menos grados, más sensible.")]
    public float fullTiltAngle = 20f;
    [Tooltip("Grados alrededor de la postura inicial que se ignoran, para que el dron se quede quieto.")]
    public float tiltDeadZone = 3f;
    public bool invertTiltVertical = false;

    private bool isColliding;
    private Rigidbody rb;
    private FlightControl flightControl;
    private Vector2 pilotInput;
    private int flightTouchId = -1;
    private InputAction moveAction;
    private Vector3 neutralGravity;
    private ScreenOrientation calibratedOrientation;
    private bool gyroCalibrated;
    private Vector3 smoothedVelocity;
    private Vector2 instabilityInput;
    private Renderer[] droneRenderers;
    private CameraFollow cameraFollow;
    private Coroutine crashFlashRoutine;
    private DroneSkinController skinController;

    public SpaceSoundController spaceSoundController;
    public MovementSoundController movementSoundController;
    public GameController gameController;

    public float MaxForwardSpeed => forwardSpeed * Mathf.Max(1f, turboMultiplier);
    public bool TurboActive { get; private set; }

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

        flightControl = RunSettings.Control;
        skinController.ApplySkin(PlayerPrefs.GetInt(SkinKey, 0));

        switch (flightControl)
        {
            case FlightControl.Touch:
                EnhancedTouchSupport.Enable();
                break;
            case FlightControl.Gyroscope:
                EnableTiltSensor();
                break;
            default:
                moveAction = InputSystem.actions.FindAction("Player/Move", throwIfNotFound: true);
                break;
        }
    }

    void OnDestroy()
    {
        if (flightControl == FlightControl.Touch)
        {
            EnhancedTouchSupport.Disable();
        }
    }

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

        Vector2 input = Vector2.ClampMagnitude(pilotInput + instabilityInput, 1f);
        instabilityInput = Vector2.Lerp(instabilityInput, Vector2.zero, instabilityRecoverySpeed * Time.fixedDeltaTime);

        MoveDrone(input);
        RotateDrone(input.x);
    }

    void Update()
    {
        if (isColliding || (gameController != null && !gameController.IsPlaying))
        {
            TurboActive = false;
            flightTouchId = -1;
            RecenterGyroscope();
            movementSoundController?.StopMovementSounds();
            spaceSoundController?.StopSpaceSound();
            return;
        }

        switch (flightControl)
        {
            case FlightControl.Touch:
                pilotInput = ReadTouchInput();
                break;
            case FlightControl.Gyroscope:
                pilotInput = ReadTiltInput();
                break;
            default:
                Vector2 target = moveAction.ReadValue<Vector2>();
                // Mantener la respuesta progresiva de los ejes de teclado.
                pilotInput = moveAction.activeControl?.device is Keyboard
                    ? Vector2.MoveTowards(pilotInput, target, 3f * Time.deltaTime)
                    : target;
                break;
        }

        TurboActive = Keyboard.current?.spaceKey.isPressed == true;
        HandleMovementSounds(pilotInput.x, pilotInput.y);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (IsDangerousHit(collision.transform))
        {
            Crash();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (IsDangerousHit(other.transform))
        {
            Crash();
        }
    }

    public void RecenterGyroscope()
    {
        gyroCalibrated = false;
        pilotInput = Vector2.zero;
    }

    public void ApplyInstability(Vector2 impulse)
    {
        if (isColliding)
        {
            return;
        }

        instabilityInput = Vector2.ClampMagnitude(instabilityInput + impulse, maxInstability);
    }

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

    private void EnableTiltSensor()
    {
        if (GravitySensor.current != null)
        {
            InputSystem.EnableDevice(GravitySensor.current);
        }
        else if (Accelerometer.current != null)
        {
            InputSystem.EnableDevice(Accelerometer.current);
        }
    }

    // El Input System entrega la gravedad ya orientada según la pantalla (vale para los dos modos horizontales).
    private Vector3 ReadGravity()
    {
        if (GravitySensor.current != null)
        {
            return GravitySensor.current.gravity.ReadValue();
        }

        if (Accelerometer.current != null)
        {
            return Accelerometer.current.acceleration.ReadValue();
        }

        return Vector3.zero;
    }

    private Vector2 ReadTiltInput()
    {
        Vector3 gravity = ReadGravity();
        if (gravity.sqrMagnitude < 0.25f) // El sensor todavía no ha dado datos.
        {
            return Vector2.zero;
        }

        if (!gyroCalibrated || calibratedOrientation != Screen.orientation)
        {
            neutralGravity = gravity;
            calibratedOrientation = Screen.orientation;
            gyroCalibrated = true;
        }

        Vector2 input = TiltToInput(gravity.normalized, neutralGravity.normalized, fullTiltAngle, tiltDeadZone);
        if (invertTiltVertical)
        {
            input.y = -input.y;
        }

        return input;
    }

    // Inclinar a los lados mueve en horizontal; alejar o acercar el borde superior sube o baja.
    private static Vector2 TiltToInput(Vector3 gravity, Vector3 neutral, float fullAngle, float deadZone)
    {
        float roll = Mathf.Asin(Mathf.Clamp(gravity.x, -1f, 1f)) * Mathf.Rad2Deg;
        float neutralRoll = Mathf.Asin(Mathf.Clamp(neutral.x, -1f, 1f)) * Mathf.Rad2Deg;
        float pitch = Mathf.Atan2(-gravity.y, -gravity.z) * Mathf.Rad2Deg;
        float neutralPitch = Mathf.Atan2(-neutral.y, -neutral.z) * Mathf.Rad2Deg;

        return new Vector2(
            TiltAxis(roll - neutralRoll, fullAngle, deadZone),
            TiltAxis(Mathf.DeltaAngle(pitch, neutralPitch), fullAngle, deadZone));
    }

    private static float TiltAxis(float angle, float fullAngle, float deadZone)
    {
        float amount = Mathf.InverseLerp(deadZone, Mathf.Max(deadZone + 1f, fullAngle), Mathf.Abs(angle));
        return Mathf.Sign(angle) * amount;
    }

    private Vector2 ReadTouchInput()
    {
        foreach (Touch touch in Touch.activeTouches)
        {
            if (flightTouchId == -1 && touch.began &&
                (gameController == null || !gameController.IsFlightButtonUnder(touch.startScreenPosition)))
            {
                flightTouchId = touch.touchId;
            }

            if (touch.touchId == flightTouchId && touch.isInProgress)
            {
                float radius = Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height) * 0.15f);
                return Vector2.ClampMagnitude((touch.screenPosition - touch.startScreenPosition) / radius, 1f);
            }
        }

        flightTouchId = -1;
        return Vector2.zero;
    }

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

    private void RotateDrone(float horizontalInput)
    {
        float targetTilt = -horizontalInput * tiltAngle;
        Quaternion targetRotation = Quaternion.Euler(0f, 0f, targetTilt);
        Quaternion nextRotation = Quaternion.Slerp(rb.rotation, targetRotation, tiltSmoothness * Time.fixedDeltaTime);
        float rollStep = Mathf.DeltaAngle(rb.rotation.eulerAngles.z, nextRotation.eulerAngles.z);
        rb.angularVelocity = new Vector3(0f, 0f, rollStep * Mathf.Deg2Rad / Time.fixedDeltaTime);
    }

    private void HandleMovementSounds(float horizontalInput, float verticalInput)
    {
        float movementIntensity = Mathf.Clamp01(new Vector2(horizontalInput, verticalInput).magnitude);

        if (horizontalInput < -0.1f)
        {
            movementSoundController?.PlaySound(movementSoundController.aSound);
        }
        else if (horizontalInput > 0.1f)
        {
            movementSoundController?.PlaySound(movementSoundController.dSound);
        }
        else if (verticalInput > 0.1f)
        {
            movementSoundController?.PlaySound(movementSoundController.wSound);
        }
        else if (verticalInput < -0.1f)
        {
            movementSoundController?.PlaySound(movementSoundController.sSound);
        }
        else
        {
            movementSoundController?.StopMovementSounds();
        }

        movementSoundController?.SetMovementState(movementIntensity, TurboActive);
        spaceSoundController?.SetBoostActive(TurboActive);
    }

    private void StopMovement()
    {
        smoothedVelocity = Vector3.Lerp(smoothedVelocity, Vector3.zero, Time.fixedDeltaTime * 4f);
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        movementSoundController?.StopMovementSounds();
        spaceSoundController?.StopSpaceSound();
    }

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

    [Range(0.35f, 1.5f)]
    public float tintStrength = 0.85f;

    private Renderer[] cachedRenderers;

    void Awake()
    {
        cachedRenderers = GetComponentsInChildren<Renderer>(true);
    }

    void OnEnable()
    {
        ApplySavedSkin();
    }

    public void ApplySavedSkin()
    {
        ApplySkin(PlayerPrefs.GetInt(SkinKey, 0));
    }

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
