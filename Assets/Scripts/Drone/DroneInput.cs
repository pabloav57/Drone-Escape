using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

/// <summary>Lee la dirección y el turbo del piloto: teclado o mando, pantalla táctil o inclinación.</summary>
public class DroneInput : MonoBehaviour
{
    [Header("Control por inclinación (móvil)")]
    [Tooltip("Grados de inclinación con los que el dron alcanza la velocidad máxima. Menos grados, más sensible.")]
    [Min(1f)]
    [SerializeField] private float fullTiltAngle = 20f;

    [Tooltip("Grados alrededor de la postura inicial que se ignoran, para que el dron se quede quieto.")]
    [Min(0f)]
    [SerializeField] private float tiltDeadZone = 3f;

    [Tooltip("Márcalo para que alejar el móvil baje el dron en vez de subirlo.")]
    [SerializeField] private bool invertTiltVertical = false;

    private FlightControl flightControl;
    private GameController game;
    private int flightTouchId = -1;
    private InputAction moveAction;
    private Vector3 neutralGravity;
    private ScreenOrientation calibratedOrientation;
    private bool gyroCalibrated;

    /// <summary>Última dirección leída, con cada eje entre -1 y 1.</summary>
    public Vector2 Direction { get; private set; }

    /// <summary>Indica si se está pidiendo turbo.</summary>
    public bool TurboPressed => Keyboard.current?.spaceKey.isPressed == true;

    /// <summary>Prepara el tipo de control elegido en el menú.</summary>
    /// <param name="control">Teclado, táctil o inclinación.</param>
    /// <param name="gameController">Partida, para no mover el dron al tocar sus botones. Puede ser nulo.</param>
    internal void Initialize(FlightControl control, GameController gameController)
    {
        flightControl = control;
        game = gameController;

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

    /// <summary>Lee el control y actualiza <see cref="Direction"/>. Se llama una vez por fotograma.</summary>
    public void Read()
    {
        switch (flightControl)
        {
            case FlightControl.Touch:
                Direction = ReadTouchInput();
                break;
            case FlightControl.Gyroscope:
                Direction = ReadTiltInput();
                break;
            default:
                Vector2 target = moveAction.ReadValue<Vector2>();
                // Mantener la respuesta progresiva de los ejes de teclado.
                Direction = moveAction.activeControl?.device is Keyboard
                    ? Vector2.MoveTowards(Direction, target, 3f * Time.deltaTime)
                    : target;
                break;
        }
    }

    /// <summary>Toma la postura actual del móvil como punto de reposo.</summary>
    public void Recenter()
    {
        gyroCalibrated = false;
        Direction = Vector2.zero;
    }

    /// <summary>Olvida el dedo y la postura, para cuando la partida se detiene.</summary>
    public void Release()
    {
        flightTouchId = -1;
        Recenter();
    }

    /// <summary>Apaga la lectura táctil avanzada si se había activado.</summary>
    void OnDestroy()
    {
        if (flightControl == FlightControl.Touch)
        {
            EnhancedTouchSupport.Disable();
        }
    }

    /// <summary>Activa el sensor de gravedad o, si no hay, el acelerómetro.</summary>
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
    /// <summary>Lee la gravedad del sensor disponible.</summary>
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

    /// <summary>Dirección según cuánto se ha inclinado el móvil desde la postura inicial.</summary>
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

    /// <summary>Inclinar a los lados mueve en horizontal; alejar o acercar el borde superior sube o baja.</summary>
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

    /// <summary>Convierte grados en un valor entre -1 y 1, ignorando la zona muerta.</summary>
    private static float TiltAxis(float angle, float fullAngle, float deadZone)
    {
        float amount = Mathf.InverseLerp(deadZone, Mathf.Max(deadZone + 1f, fullAngle), Mathf.Abs(angle));
        return Mathf.Sign(angle) * amount;
    }

    /// <summary>Dirección del dedo desde donde empezó a tocar, sin contar los botones.</summary>
    private Vector2 ReadTouchInput()
    {
        foreach (Touch touch in Touch.activeTouches)
        {
            if (flightTouchId == -1 && touch.began &&
                (game == null || !game.IsFlightButtonUnder(touch.startScreenPosition)))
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
}
