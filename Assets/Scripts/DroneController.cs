using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class DroneController : MonoBehaviour
{
    private const string ControlModeKey = "UseGyroscope";
    private const string SkinKey = "SelectedSkin";

    public float lateralSpeed = 5f;
    public float verticalSpeed = 5f;
    public float forwardSpeed = 8f;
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
    private bool useGyroscope;
    private Vector3 smoothedVelocity;
    private Vector2 instabilityInput;
    private Vector3 neutralGravity;
    private bool hasNeutralGravity;
    private Renderer[] droneRenderers;
    private CameraFollow cameraFollow;
    private Coroutine crashFlashRoutine;
    private DroneSkinController skinController;

    public SpaceSoundController spaceSoundController;
    public MovementSoundController movementSoundController;
    public GameController gameController;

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

        useGyroscope = PlayerPrefs.GetInt(ControlModeKey, 0) == 1;

        skinController.ApplySkin(PlayerPrefs.GetInt(SkinKey, 0));

        if (SystemInfo.supportsGyroscope)
        {
            EnableTiltSensor();

            if (Application.isMobilePlatform)
            {
                useGyroscope = true;
                PlayerPrefs.SetInt(ControlModeKey, 1);
                PlayerPrefs.Save();
            }
        }
    }

    void FixedUpdate()
    {
        if (isColliding)
        {
            StopMovement();
            return;
        }

        Vector2 input = useGyroscope && SystemInfo.supportsGyroscope ? ReadTiltInput() : ReadKeyboardInput();
        input += instabilityInput;
        input = Vector2.ClampMagnitude(input, 1f);
        instabilityInput = Vector2.Lerp(instabilityInput, Vector2.zero, instabilityRecoverySpeed * Time.fixedDeltaTime);

        MoveDrone(input);
        RotateDrone(input.x);
    }

    void Update()
    {
        if (isColliding)
        {
            return;
        }

        Vector2 audioInput = useGyroscope && SystemInfo.supportsGyroscope ? ReadTiltInput() : ReadKeyboardInput();
        HandleMovementSounds(audioInput.x, audioInput.y);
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

    void OnCollisionExit(Collision collision)
    {
        if (IsDangerousHit(collision.transform))
        {
            isColliding = false;
        }
    }

    public void ToggleGyroscope()
    {
        if (!SystemInfo.supportsGyroscope)
        {
            Debug.Log("El dispositivo no soporta giroscopio.");
            return;
        }

        useGyroscope = !useGyroscope;
        PlayerPrefs.SetInt(ControlModeKey, useGyroscope ? 1 : 0);
        PlayerPrefs.Save();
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

            if (current.GetComponent<ErraticDroneMovement>() != null || current.GetComponent<ObstacleMovement>() != null)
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

    private Vector2 ReadKeyboardInput()
    {
        return new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
    }

    private void EnableTiltSensor()
    {
        if (UnityEngine.InputSystem.GravitySensor.current != null)
        {
            UnityEngine.InputSystem.InputSystem.EnableDevice(UnityEngine.InputSystem.GravitySensor.current);
        }
        else if (UnityEngine.InputSystem.Accelerometer.current != null)
        {
            UnityEngine.InputSystem.InputSystem.EnableDevice(UnityEngine.InputSystem.Accelerometer.current);
        }
    }

    // El Input System entrega la gravedad ya orientada según la pantalla (vale para los dos modos horizontales).
    private Vector3 ReadGravity()
    {
        if (UnityEngine.InputSystem.GravitySensor.current != null)
        {
            return UnityEngine.InputSystem.GravitySensor.current.gravity.ReadValue();
        }

        if (UnityEngine.InputSystem.Accelerometer.current != null)
        {
            return UnityEngine.InputSystem.Accelerometer.current.acceleration.ReadValue();
        }

        return Vector3.zero;
    }

    private Vector2 ReadTiltInput()
    {
        // Con el juego parado se olvida la postura: al empezar o reanudar se vuelve a tomar.
        if (Time.timeScale == 0f)
        {
            hasNeutralGravity = false;
            return Vector2.zero;
        }

        Vector3 gravity = ReadGravity();
        if (gravity.sqrMagnitude < 0.25f) // El sensor todavía no ha dado datos.
        {
            return Vector2.zero;
        }

        if (!hasNeutralGravity)
        {
            neutralGravity = gravity;
            hasNeutralGravity = true;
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

    private void MoveDrone(Vector2 input)
    {
        Vector3 targetVelocity = new Vector3(input.x * lateralSpeed, input.y * verticalSpeed, forwardSpeed);
        smoothedVelocity = Vector3.Lerp(smoothedVelocity, targetVelocity, movementSmoothness * Time.fixedDeltaTime);

        Vector3 nextPosition = rb.position + (smoothedVelocity * Time.fixedDeltaTime);
        nextPosition.x = Mathf.Clamp(nextPosition.x, -horizontalLimit, horizontalLimit);
        nextPosition.y = Mathf.Clamp(nextPosition.y, minHeight, maxHeight);

        rb.MovePosition(nextPosition);
    }

    private void RotateDrone(float horizontalInput)
    {
        float targetTilt = -horizontalInput * tiltAngle;
        Quaternion targetRotation = Quaternion.Euler(0f, 0f, targetTilt);
        rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, tiltSmoothness * Time.fixedDeltaTime));
    }

    private void HandleMovementSounds(float horizontalInput, float verticalInput)
    {
        float movementIntensity = Mathf.Clamp01(new Vector2(horizontalInput, verticalInput).magnitude);
        bool boostActive = Input.GetKey(KeyCode.Space);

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

        movementSoundController?.SetMovementState(movementIntensity, boostActive);
        spaceSoundController?.SetBoostActive(boostActive);
    }

    private void StopMovement()
    {
        smoothedVelocity = Vector3.Lerp(smoothedVelocity, Vector3.zero, Time.fixedDeltaTime * 4f);
        rb.linearVelocity = Vector3.zero;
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
