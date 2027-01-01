using System.Collections;
using UnityEngine;

/// <summary>Cámara que sigue al dron con suavidad y se sacude cuando este choca.</summary>
public class CameraFollow : MonoBehaviour
{
    [Header("Seguimiento")]
    [Tooltip("Dron al que sigue la cámara.")]
    [SerializeField] private Transform drone;
    [Tooltip("Posición de la cámara respecto al dron.")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 4f, -10f);
    [Tooltip("Segundos que tarda en alcanzar al dron. Más valor, cámara más perezosa.")]
    [Min(0.01f)]
    [SerializeField] private float positionSmoothTime = 0.2f;
    [Tooltip("Rapidez del giro hacia el dron. Solo con Follow Rotation.")]
    [Min(0f)]
    [SerializeField] private float rotationSmoothSpeed = 6f;
    [Tooltip("Si se marca, la cámara gira para mirar al dron.")]
    [SerializeField] private bool followRotation = false;
    [Header("Choque")]
    [Tooltip("Segundos que dura la sacudida al chocar.")]
    [Min(0.01f)]
    [SerializeField] private float crashShakeDuration = 0.4f;
    [Tooltip("Fuerza de esa sacudida. 0 la quita.")]
    [Min(0f)]
    [SerializeField] private float crashShakeMagnitude = 0.35f;
    [Tooltip("Grados que se abre el campo de visión al chocar.")]
    [Min(0f)]
    [SerializeField] private float crashFovKick = 10f;

    private Vector3 velocity;
    private Vector3 shakeOffset;
    private Camera cachedCamera;
    private float baseFieldOfView;
    private Coroutine crashRoutine;

    /// <summary>Guarda el campo de visión original para recuperarlo tras un choque.</summary>
    void Start()
    {
        cachedCamera = GetComponent<Camera>();
        if (cachedCamera != null)
        {
            baseFieldOfView = cachedCamera.fieldOfView;
        }
    }

    /// <summary>Se acerca a la posición deseada cuando el dron ya se ha movido en este fotograma.</summary>
    void LateUpdate()
    {
        if (drone == null)
        {
            return;
        }

        Vector3 desiredPosition = drone.position + offset + shakeOffset;
        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref velocity, positionSmoothTime);

        if (followRotation)
        {
            Quaternion targetRotation = Quaternion.LookRotation(drone.position - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSmoothSpeed * Time.deltaTime);
        }
    }

    /// <summary>Sacude la cámara y abre un momento el campo de visión.</summary>
    public void PlayCrashFeedback()
    {
        if (crashRoutine != null)
        {
            StopCoroutine(crashRoutine);
        }

        crashRoutine = StartCoroutine(CrashFeedbackRoutine());
    }

    /// <summary>Reduce poco a poco la sacudida. Usa tiempo sin escalar porque la partida se detiene al chocar.</summary>
    private IEnumerator CrashFeedbackRoutine()
    {
        float elapsed = 0f;

        while (elapsed < crashShakeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / crashShakeDuration);
            float damper = 1f - progress;

            shakeOffset = Random.insideUnitSphere * crashShakeMagnitude * damper;
            shakeOffset.z = 0f;

            if (cachedCamera != null)
            {
                cachedCamera.fieldOfView = baseFieldOfView + (crashFovKick * damper);
            }

            yield return null;
        }

        shakeOffset = Vector3.zero;
        if (cachedCamera != null)
        {
            cachedCamera.fieldOfView = baseFieldOfView;
        }

        crashRoutine = null;
    }
}
