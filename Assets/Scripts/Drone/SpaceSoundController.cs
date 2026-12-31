using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SpaceSoundController : MonoBehaviour
{
    private AudioSource audioSource;
    private float targetVolume;
    private float targetPitch = 1f;
    private bool pausedWithGame;

    public AudioClip spaceSound;
    public float activeVolume = 0.55f;
    public float idlePitch = 0.95f;
    public float boostPitch = 1.15f;
    public float responseSpeed = 10f;
    [Tooltip("Segundo del audio al que se vuelve al repetir, para que el arranque suene una sola vez.")]
    [Min(0f)] public float sustainStart = 1.5f;
    [Tooltip("Duración en segundos de la mezcla que disimula la unión al repetir.")]
    [Min(0f)] public float loopCrossfade = 0.25f;

    private const float LoopTail = 1f;
    private AudioClip turboClip;
    private int loopPeriod;
    private int loopEnd;

    void Start()
    {
        activeVolume *= GameAudioSettings.Motors;
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = true;
        audioSource.volume = 0f;
        audioSource.pitch = idlePitch;
        turboClip = BuildSustainedClip(spaceSound);
    }

    void OnDestroy()
    {
        if (turboClip != null && turboClip != spaceSound)
        {
            Destroy(turboClip);
        }
    }

    // Copia del audio a la que se añade, tras el final, el comienzo de la parte estable.
    // Así se puede retroceder un periodo mientras suena sin que se note el salto.
    private AudioClip BuildSustainedClip(AudioClip source)
    {
        if (source == null)
        {
            return null;
        }

        int channels = source.channels;
        int length = source.samples;
        int start = Mathf.RoundToInt(sustainStart * source.frequency);
        int fade = Mathf.Min(Mathf.RoundToInt(loopCrossfade * source.frequency), start);
        int tail = Mathf.RoundToInt(LoopTail * source.frequency);
        float[] original = new float[length * channels];

        // Si el audio es demasiado corto o no se puede leer, se repite entero como hasta ahora.
        if (length - start <= tail + fade || !source.GetData(original, 0))
        {
            return source;
        }

        float[] data = new float[(length + tail) * channels];
        System.Array.Copy(original, data, original.Length);

        for (int i = 0; i < fade; i++)
        {
            float angle = (i + 1f) / fade * Mathf.PI * 0.5f;
            for (int channel = 0; channel < channels; channel++)
            {
                int end = (length - fade + i) * channels + channel;
                int lead = (start - fade + i) * channels + channel;
                data[end] = original[end] * Mathf.Cos(angle) + original[lead] * Mathf.Sin(angle);
            }
        }

        System.Array.Copy(original, start * channels, data, length * channels, tail * channels);

        AudioClip clip = AudioClip.Create(source.name + " (turbo)", length + tail, channels, source.frequency, false);
        clip.SetData(data, 0);
        loopPeriod = length - start;
        loopEnd = length;
        return clip;
    }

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

        if (loopPeriod > 0 && audioSource.isPlaying && audioSource.timeSamples >= loopEnd)
        {
            audioSource.timeSamples -= loopPeriod;
        }

        audioSource.volume = Mathf.Lerp(audioSource.volume, targetVolume, responseSpeed * Time.deltaTime);
        audioSource.pitch = Mathf.Lerp(audioSource.pitch, targetPitch, responseSpeed * Time.deltaTime);

        if (audioSource.isPlaying && audioSource.volume < 0.02f && Mathf.Approximately(targetVolume, 0f))
        {
            audioSource.Stop();
        }
    }

    public void PlaySound(AudioClip clip)
    {
        if (clip == null || audioSource == null || Time.timeScale == 0f)
        {
            return;
        }

        audioSource.clip = clip;
        if (!audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }

    public void SetBoostActive(bool isActive)
    {
        targetVolume = isActive ? activeVolume : 0f;
        targetPitch = isActive ? boostPitch : idlePitch;

        if (isActive && activeVolume > 0f)
        {
            PlaySound(turboClip);
        }
    }

    public void StopSpaceSound()
    {
        targetVolume = 0f;
        targetPitch = idlePitch;
    }
}
