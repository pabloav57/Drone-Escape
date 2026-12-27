using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class DroneController : MonoBehaviour
{
    private const string SkinKey = "SelectedSkin";
    private const float TiltDeadZone = 3f;
    private const float FullTilt = 24f;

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

    private bool isColliding;
    private Rigidbody rb;
    private FlightControl flightControl;
    private Vector2 pilotInput;
    private int flightFingerId = -1;
    private Vector2 touchOrigin;
    private Quaternion neutralAttitude;
    private float neutralSidewaysTilt;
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

        if (flightControl == FlightControl.Gyroscope)
        {
            Input.compensateSensors = true;
            Input.gyro.enabled = true;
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
            flightFingerId = -1;
            pilotInput = Vector2.zero;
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
                pilotInput = ReadGyroscopeInput();
                break;
            default:
                pilotInput = ReadKeyboardInput();
                break;
        }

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

    private Vector2 ReadKeyboardInput()
    {
        return new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
    }

    private Vector2 ReadGyroscopeInput()
    {
        Quaternion deviceAttitude = Input.gyro.attitude;
        Vector3 gravity = Input.gyro.gravity;
        if (Quaternion.Dot(deviceAttitude, deviceAttitude) < 0.5f || gravity.sqrMagnitude < 0.01f)
        {
            return Vector2.zero;
        }

        // The device attitude uses right-handed coordinates.
        Quaternion attitude = new Quaternion(deviceAttitude.x, deviceAttitude.y, -deviceAttitude.z, -deviceAttitude.w);
        float sidewaysTilt = Mathf.Asin(Mathf.Clamp(gravity.normalized.x, -1f, 1f)) * Mathf.Rad2Deg;
        if (!gyroCalibrated || calibratedOrientation != Screen.orientation)
        {
            neutralAttitude = attitude;
            neutralSidewaysTilt = sidewaysTilt;
            calibratedOrientation = Screen.orientation;
            gyroCalibrated = true;
        }

        Quaternion tilt = Quaternion.Inverse(neutralAttitude) * attitude;
        Vector3 screenNormal = tilt * Vector3.forward;
        float verticalTilt = Mathf.Atan2(screenNormal.y, screenNormal.z) * Mathf.Rad2Deg;
        return new Vector2(ScaleTilt(sidewaysTilt - neutralSidewaysTilt), ScaleTilt(verticalTilt));
    }

    private static float ScaleTilt(float degrees)
    {
        return Mathf.Sign(degrees) * Mathf.InverseLerp(TiltDeadZone, FullTilt, Mathf.Abs(degrees));
    }

    private Vector2 ReadTouchInput()
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (flightFingerId == -1 && touch.phase == TouchPhase.Began &&
                (gameController == null || !gameController.IsFlightButtonUnder(touch.position)))
            {
                flightFingerId = touch.fingerId;
                touchOrigin = touch.position;
            }

            if (touch.fingerId == flightFingerId && touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled)
            {
                float radius = Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height) * 0.15f);
                return Vector2.ClampMagnitude((touch.position - touchOrigin) / radius, 1f);
            }
        }

        flightFingerId = -1;
        return Vector2.zero;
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
