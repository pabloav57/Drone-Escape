using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Animaciones de la partida: puntos, récord, etapa superada y choque.
/// </summary>
public class HudEffects : MonoBehaviour
{
    [Tooltip("Tamaño que alcanza el marcador al sumar puntos. 1 lo deja sin animación.")]
    [Min(1f)]
    [SerializeField] private float scorePopScale = 1.18f;

    [Tooltip("Segundos que dura el salto del marcador. Más valor, animación más lenta.")]
    [SerializeField, Min(0.01f)] private float scorePopDuration = 0.18f;

    private TextMeshProUGUI scoreText;
    private TextMeshProUGUI bestScoreText;
    private TextMeshProUGUI scorePopupText;
    private TextMeshProUGUI recordPopupText;
    private TextMeshProUGUI objectivePopupText;
    private CanvasGroup objectiveBanner;
    private Image impactFlashImage;
    private Vector3 scoreTextBaseScale = Vector3.one;
    private Vector3 bestScoreTextBaseScale = Vector3.one;
    private Coroutine scorePulseRoutine;
    private Coroutine scorePopupRoutine;
    private Coroutine impactFlashRoutine;
    private Coroutine objectivePopupRoutine;

    /// <summary>Crea los textos emergentes. No se usa en el tutorial, donde no hay puntos.</summary>
    /// <param name="hud">Marcadores de los que se copian la fuente y el tamaño.</param>
    public void CreatePopups(GameHud hud)
    {
        scoreText = hud.ScoreText;
        bestScoreText = hud.BestScoreText;

        if (scoreText != null)
        {
            scoreTextBaseScale = scoreText.transform.localScale;
        }

        if (bestScoreText != null)
        {
            bestScoreTextBaseScale = bestScoreText.transform.localScale;
        }

        CreateScorePopupText(hud.Root);
        CreateRecordPopupText(hud.Root);
        CreateObjectivePopupText(hud.Root, hud.Font);
    }

    /// <summary>Anima el marcador y el "+puntos".</summary>
    /// <param name="amount">Puntos que se acaban de sumar.</param>
    /// <param name="isNewRecord">Si supera el récord, también se anuncia.</param>
    public void PlayScore(int amount, bool isNewRecord)
    {
        if (scorePulseRoutine != null)
        {
            StopCoroutine(scorePulseRoutine);
        }

        scorePulseRoutine = StartCoroutine(ScorePulseRoutine(isNewRecord));

        if (scorePopupText != null)
        {
            if (scorePopupRoutine != null)
            {
                StopCoroutine(scorePopupRoutine);
            }

            scorePopupRoutine = StartCoroutine(ScorePopupRoutine(amount, isNewRecord));
        }
    }

    /// <summary>Muestra el aviso de etapa superada. Se corta si la partida se detiene.</summary>
    /// <param name="completedStages">Número de la etapa que se acaba de superar.</param>
    public void ShowObjectiveCompleted(int completedStages)
    {
        if (objectivePopupText == null)
        {
            return;
        }

        if (objectivePopupRoutine != null)
        {
            StopCoroutine(objectivePopupRoutine);
        }

        objectivePopupRoutine = StartCoroutine(ObjectivePopupRoutine(completedStages));
    }

    /// <summary>Destello rojo y partículas donde ha chocado el dron.</summary>
    /// <param name="worldPosition">Punto del choque.</param>
    public void PlayImpact(Vector3 worldPosition)
    {
        CreateImpactParticles(worldPosition);

        if (impactFlashRoutine != null)
        {
            StopCoroutine(impactFlashRoutine);
        }

        impactFlashRoutine = StartCoroutine(ImpactFlashRoutine());
    }

    /// <summary>Crea la capa roja del choque. Se llama la última para que quede por encima.</summary>
    /// <param name="parent">Lienzo donde se crea.</param>
    public void CreateImpactFlash(Transform parent)
    {
        if (impactFlashImage != null)
        {
            return;
        }

        GameObject flashObject = new GameObject("ImpactFlash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        flashObject.transform.SetParent(parent, false);
        flashObject.transform.SetAsLastSibling();
        impactFlashImage = flashObject.GetComponent<Image>();
        impactFlashImage.color = new Color(1f, 0.05f, 0.05f, 0f);
        impactFlashImage.raycastTarget = false;

        RectTransform rect = impactFlashImage.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    /// <summary>Crea el texto "+puntos" junto al marcador.</summary>
    private void CreateScorePopupText(Transform parent)
    {
        if (scorePopupText != null || scoreText == null)
        {
            return;
        }

        GameObject popupObject = new GameObject("ScorePopupText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        popupObject.transform.SetParent(parent, false);
        scorePopupText = popupObject.GetComponent<TextMeshProUGUI>();
        scorePopupText.text = "";
        scorePopupText.font = scoreText.font;
        scorePopupText.fontSize = 28f;
        scorePopupText.fontStyle = FontStyles.Bold;
        scorePopupText.alignment = TextAlignmentOptions.TopLeft;
        scorePopupText.color = new Color(0.45f, 1f, 0.68f, 0f);
        scorePopupText.raycastTarget = false;

        RectTransform rect = scorePopupText.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(154f, -38f);
        rect.sizeDelta = new Vector2(150f, 42f);
    }

    /// <summary>Crea el aviso de nuevo récord.</summary>
    private void CreateRecordPopupText(Transform parent)
    {
        if (recordPopupText != null || bestScoreText == null)
        {
            return;
        }

        GameObject popupObject = new GameObject("RecordPopupText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        popupObject.transform.SetParent(parent, false);
        recordPopupText = popupObject.GetComponent<TextMeshProUGUI>();
        recordPopupText.text = "";
        recordPopupText.font = bestScoreText.font;
        recordPopupText.fontSize = 24f;
        recordPopupText.fontStyle = FontStyles.Bold;
        recordPopupText.alignment = TextAlignmentOptions.Center;
        recordPopupText.color = new Color(1f, 0.88f, 0.28f, 0f);
        recordPopupText.raycastTarget = false;

        RectTransform rect = recordPopupText.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -92f);
        rect.sizeDelta = new Vector2(360f, 48f);
    }

    /// <summary>Crea el rótulo de etapa superada, oculto.</summary>
    private void CreateObjectivePopupText(Transform parent, TMP_FontAsset font)
    {
        if (objectivePopupText != null)
        {
            return;
        }

        GameObject banner = new GameObject("ObjectiveBanner", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        banner.transform.SetParent(parent, false);
        objectiveBanner = banner.GetComponent<CanvasGroup>();
        objectiveBanner.alpha = 0f;
        objectiveBanner.blocksRaycasts = false;
        Image backdrop = banner.GetComponent<Image>();
        backdrop.color = new Color(0.04f, 0.08f, 0.13f, 0.88f);
        RectTransform rect = backdrop.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(420f, 56f);

        GameObject popupObject = new GameObject("ObjectivePopupText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        popupObject.transform.SetParent(banner.transform, false);
        objectivePopupText = popupObject.GetComponent<TextMeshProUGUI>();
        objectivePopupText.text = "";
        objectivePopupText.font = font;
        objectivePopupText.fontSize = 34f;
        objectivePopupText.fontStyle = FontStyles.Bold;
        objectivePopupText.alignment = TextAlignmentOptions.Center;
        objectivePopupText.color = new Color(0.42f, 1f, 0.62f);
        objectivePopupText.raycastTarget = false;

        objectivePopupText.rectTransform.sizeDelta = rect.sizeDelta;
    }

    /// <summary>Agranda el marcador y, si hay récord, también el récord.</summary>
    private IEnumerator ScorePulseRoutine(bool isNewRecord)
    {
        if (scoreText == null)
        {
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < scorePopDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / scorePopDuration);
            float scale = Mathf.Lerp(scorePopScale, 1f, progress);
            scoreText.transform.localScale = scoreTextBaseScale * scale;
            yield return null;
        }

        scoreText.transform.localScale = scoreTextBaseScale;

        if (isNewRecord && bestScoreText != null)
        {
            float recordElapsed = 0f;
            while (recordElapsed < 0.24f)
            {
                recordElapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(recordElapsed / 0.24f);
                float scale = 1f + Mathf.Sin(progress * Mathf.PI) * 0.18f;
                bestScoreText.transform.localScale = bestScoreTextBaseScale * scale;
                yield return null;
            }

            bestScoreText.transform.localScale = bestScoreTextBaseScale;
        }

        scorePulseRoutine = null;
    }

    /// <summary>Hace subir y desaparecer el "+puntos".</summary>
    private IEnumerator ScorePopupRoutine(int amount, bool isNewRecord)
    {
        scorePopupText.text = "+" + amount;
        scorePopupText.color = isNewRecord ? new Color(1f, 0.88f, 0.28f, 1f) : new Color(0.45f, 1f, 0.68f, 1f);

        if (recordPopupText != null && isNewRecord)
        {
            recordPopupText.text = "NUEVO RÉCORD";
        }

        RectTransform rect = scorePopupText.rectTransform;
        Vector2 startPosition = new Vector2(154f, -38f);
        Vector2 endPosition = startPosition + new Vector2(0f, 28f);
        float duration = isNewRecord ? 0.72f : 0.45f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float fadeProgress = Mathf.SmoothStep(0f, 1f, progress);
            rect.anchoredPosition = Vector2.Lerp(startPosition, endPosition, progress);
            Color color = scorePopupText.color;
            color.a = Mathf.Lerp(1f, 0f, fadeProgress);
            scorePopupText.color = color;

            if (recordPopupText != null && isNewRecord)
            {
                Color recordColor = recordPopupText.color;
                recordColor.a = progress < 0.72f ? 1f : Mathf.Lerp(1f, 0f, (progress - 0.72f) / 0.28f);
                recordPopupText.color = recordColor;
                float scale = 1f + Mathf.Sin(progress * Mathf.PI) * 0.08f;
                recordPopupText.transform.localScale = Vector3.one * scale;
            }

            yield return null;
        }

        scorePopupText.text = "";
        rect.anchoredPosition = startPosition;

        if (recordPopupText != null)
        {
            recordPopupText.text = "";
            recordPopupText.transform.localScale = Vector3.one;
            Color recordColor = recordPopupText.color;
            recordColor.a = 0f;
            recordPopupText.color = recordColor;
        }

        scorePopupRoutine = null;
    }

    /// <summary>Sube y desvanece el rótulo de etapa superada.</summary>
    private IEnumerator ObjectivePopupRoutine(int completedStages)
    {
        objectivePopupText.text = $"¡Etapa {completedStages} superada!";
        RectTransform rect = (RectTransform)objectiveBanner.transform;
        Vector2 startPosition = new Vector2(0f, -180f);
        Vector2 endPosition = new Vector2(0f, -160f);
        float duration = 1.4f;
        float elapsed = 0f;

        // Con la partida en pausa o terminada el tiempo no avanza y el aviso se retira.
        while (elapsed < duration && Time.timeScale > 0f)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            rect.anchoredPosition = Vector2.Lerp(startPosition, endPosition, progress);
            objectiveBanner.alpha = 1f - Mathf.InverseLerp(0.7f, 1f, progress);
            yield return null;
        }

        objectiveBanner.alpha = 0f;
        objectivePopupRoutine = null;
    }

    /// <summary>Destello rojo que se apaga.</summary>
    private IEnumerator ImpactFlashRoutine()
    {
        if (impactFlashImage == null)
        {
            yield break;
        }

        float duration = 0.28f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            Color color = impactFlashImage.color;
            color.a = Mathf.Lerp(0.32f, 0f, Mathf.SmoothStep(0f, 1f, progress));
            impactFlashImage.color = color;
            yield return null;
        }

        Color clear = impactFlashImage.color;
        clear.a = 0f;
        impactFlashImage.color = clear;
        impactFlashRoutine = null;
    }

    /// <summary>Lanza una ráfaga de partículas en el punto del choque.</summary>
    private void CreateImpactParticles(Vector3 worldPosition)
    {
        GameObject particlesObject = new GameObject("DroneImpactParticles");
        particlesObject.transform.position = worldPosition;

        ParticleSystem particles = particlesObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = particles.main;
        main.playOnAwake = false;
        main.duration = 0.45f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.18f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.35f, 0.15f, 1f), new Color(0.45f, 0.9f, 1f, 1f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 42) });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.35f;

        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
        velocity.y = new ParticleSystem.MinMaxCurve(-1.5f, 2.5f);
        velocity.z = new ParticleSystem.MinMaxCurve(-2.5f, 1.5f);

        ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.38f, 0.14f), 0f),
                new GradientColorKey(new Color(0.48f, 0.9f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = gradient;

        particles.Play();
        Destroy(particlesObject, 1.2f);
    }
}
