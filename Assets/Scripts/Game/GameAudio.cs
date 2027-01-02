using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Sonidos de la partida: inicio, "Game Over" y los pitidos al puntuar o batir un récord.
/// </summary>
public class GameAudio : MonoBehaviour
{
    private const int SampleRate = 44100;

    [Header("Clips")]
    [Tooltip("Sonido al terminar la cuenta atrás. Sin clip, la partida empieza en silencio.")]
    [SerializeField] private AudioClip gameStartClip;

    [Tooltip("Sonido al chocar. Sin clip, el \"Game Over\" no suena.")]
    [SerializeField] private AudioClip gameOverClip;

    [Header("Volumen")]
    [Tooltip("Volumen del sonido de inicio, de 0 (mudo) a 1. El volumen general del menú se aplica encima.")]
    [SerializeField, Range(0f, 1f)] private float gameStartVolume = 0.75f;

    [Tooltip("Volumen del sonido de \"Game Over\", de 0 (mudo) a 1. El volumen general del menú se aplica encima.")]
    [SerializeField, Range(0f, 1f)] private float gameOverVolume = 0.85f;

    private AudioSource source;
    private AudioClip scoreBlipClip;
    private AudioClip recordBlipClip;

    /// <summary>Prepara la fuente de audio y genera los pitidos de puntuación.</summary>
    private void Awake()
    {
        if (!TryGetComponent(out source))
        {
            source = gameObject.AddComponent<AudioSource>();
        }

        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.volume = GameAudioSettings.Effects;

        scoreBlipClip = CreateToneClip("ScoreBlip", 860f, 0.055f, 0.22f);
        recordBlipClip = CreateToneClip("RecordBlip", 1180f, 0.12f, 0.26f);
    }

#if UNITY_EDITOR
    /// <summary>En el editor, asigna los clips del proyecto si faltan.</summary>
    private void OnValidate()
    {
        if (gameStartClip == null)
        {
            gameStartClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/foxboytails-game-start-317318.mp3");
        }

        if (gameOverClip == null)
        {
            gameOverClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/alphix-game-over-417465.mp3");
        }
    }
#endif

    /// <summary>Reproduce el sonido de inicio de partida.</summary>
    public void PlayGameStart()
    {
        Play(gameStartClip, gameStartVolume);
    }

    /// <summary>Reproduce el sonido de "Game Over".</summary>
    public void PlayGameOver()
    {
        Play(gameOverClip, gameOverVolume);
    }

    /// <summary>Pitido al sumar puntos; más agudo y largo si es un récord.</summary>
    /// <param name="isNewRecord">Indica si la puntuación supera el récord.</param>
    public void PlayScore(bool isNewRecord)
    {
        Play(isNewRecord ? recordBlipClip : scoreBlipClip, 1f);
    }

    /// <summary>Reproduce un clip una vez, si hay fuente y clip.</summary>
    private void Play(AudioClip clip, float volume)
    {
        if (source != null && clip != null)
        {
            source.PlayOneShot(clip, volume);
        }
    }

    /// <summary>Genera un tono corto que sube y baja suavemente de volumen.</summary>
    private static AudioClip CreateToneClip(string clipName, float frequency, float duration, float volume)
    {
        int sampleCount = Mathf.CeilToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float time = i / (float)SampleRate;
            float progress = i / (float)(sampleCount - 1);
            float envelope = Mathf.Sin(progress * Mathf.PI);
            samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * time) * envelope * volume;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
