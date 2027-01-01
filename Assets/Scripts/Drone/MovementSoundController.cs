using UnityEngine;

/// <summary>Sonido del motor: cambia de clip, volumen y tono según el movimiento.</summary>
[RequireComponent(typeof(AudioSource))]
public class MovementSoundController : MonoBehaviour
{
    private AudioSource audioSource;
    private AudioClip currentClip;
    private float targetVolume;
    private float targetPitch = 1f;
    private bool pausedWithGame;

    [Tooltip("Motor al moverse a la izquierda.")]
    [SerializeField] private AudioClip aSound;
    [Tooltip("Motor al bajar.")]
    [SerializeField] private AudioClip sSound;
    [Tooltip("Motor al subir.")]
    [SerializeField] private AudioClip wSound;
    [Tooltip("Motor al moverse a la derecha.")]
    [SerializeField] private AudioClip dSound;
    [Tooltip("Volumen mínimo mientras suena, antes de aplicar el ajuste de motores.")]
    [SerializeField] private float idleVolume = 0.05f;
    [Tooltip("Volumen a máxima velocidad, antes de aplicar el ajuste de motores.")]
    [SerializeField] private float maxVolume = 0.65f;
    [Tooltip("Tono en reposo.")]
    [SerializeField] private float idlePitch = 0.9f;
    [Tooltip("Tono a máxima velocidad; el turbo lo sube un poco más.")]
    [SerializeField] private float maxPitch = 1.2f;
    [Tooltip("Rapidez con la que cambian volumen y tono.")]
    [SerializeField] private float responseSpeed = 8f;

    /// <summary>Aplica el volumen de motores y prepara la fuente de audio.</summary>
    void Start()
    {
        idleVolume *= GameAudioSettings.Motors;
        maxVolume *= GameAudioSettings.Motors;
        audioSource = GetComponent<AudioSource>();
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.volume = 0f;
        audioSource.pitch = idlePitch;
    }

    /// <summary>Suaviza volumen y tono, y pausa el sonido con el juego parado.</summary>
    void Update()
    {
        if (audioSource == null)
        {
            return;
        }

        // Con el juego parado (pausa o Game Over) el sonido se pausa: en bucle seguiría sonando.
        if (Time.timeScale == 0f)
        {
            if (audioSource.isPlaying)
            {
                audioSource.Pause();
                pausedWithGame = true;
            }

            return;
        }

        if (pausedWithGame)
        {
            audioSource.UnPause();
            pausedWithGame = false;
        }

        audioSource.volume = Mathf.Lerp(audioSource.volume, targetVolume, responseSpeed * Time.deltaTime);
        audioSource.pitch = Mathf.Lerp(audioSource.pitch, targetPitch, responseSpeed * Time.deltaTime);

        if (audioSource.isPlaying && audioSource.volume < 0.02f && Mathf.Approximately(targetVolume, 0f))
        {
            audioSource.Stop();
            currentClip = null;
        }
    }

    /// <summary>Elige el clip según la dirección y ajusta volumen y tono.</summary>
    /// <param name="input">Dirección pedida por el jugador.</param>
    /// <param name="boosting">Indica si va con turbo.</param>
    public void SetInput(Vector2 input, bool boosting)
    {
        if (input.x < -0.1f)
        {
            PlaySound(aSound);
        }
        else if (input.x > 0.1f)
        {
            PlaySound(dSound);
        }
        else if (input.y > 0.1f)
        {
            PlaySound(wSound);
        }
        else if (input.y < -0.1f)
        {
            PlaySound(sSound);
        }
        else
        {
            StopMovementSounds();
        }

        SetMovementState(input.magnitude, boosting);
    }

    /// <summary>Reproduce en bucle el clip de una dirección.</summary>
    private void PlaySound(AudioClip clip)
    {
        if (clip == null || audioSource == null || Time.timeScale == 0f || maxVolume == 0f)
        {
            return;
        }

        if (currentClip != clip)
        {
            currentClip = clip;
            audioSource.clip = clip;
        }

        if (!audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }

    /// <summary>Fija el volumen y el tono objetivo.</summary>
    private void SetMovementState(float intensity, bool boosting)
    {
        intensity = Mathf.Clamp01(intensity);
        targetVolume = Mathf.Lerp(idleVolume, maxVolume, intensity);
        targetPitch = Mathf.Lerp(idlePitch, maxPitch + (boosting ? 0.08f : 0f), intensity);
    }

    /// <summary>Baja el volumen hasta parar.</summary>
    public void StopMovementSounds()
    {
        targetVolume = 0f;
        targetPitch = idlePitch;
    }
}
