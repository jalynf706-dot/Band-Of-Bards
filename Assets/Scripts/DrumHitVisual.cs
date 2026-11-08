using UnityEngine;

public class DrumHitVisual : MonoBehaviour
{
    public enum DrumOwner
    {
        Guide,
        Player,
        Manual
    }

    [Header("References")]
    public BardAudition audition;
    public DrumOwner owner = DrumOwner.Guide;

    [Tooltip("The drum artwork that should bounce.")]
    public Transform drumVisual;

    [Tooltip("The SpriteRenderer that should highlight.")]
    public SpriteRenderer drumRenderer;

    [Header("Animation")]
    public float bounceHeight = 0.08f;
    public float animationDuration = 0.18f;
    public Color highlightColor = Color.yellow;

    private Vector3 restingPosition;
    private Color restingColor;
    private float elapsed;
    private bool animating;
    private bool initialized;

    private BardAudition subscribedAudition;
    private DrumOwner subscribedOwner;

    void OnEnable()
    {
        if (drumVisual == null)
            drumVisual = transform;

        if (drumRenderer == null)
            drumRenderer = drumVisual.GetComponent<SpriteRenderer>();

        if (drumRenderer == null)
        {
            Debug.LogError(
                "DrumHitVisual: assign the drum's SpriteRenderer.",
                this
            );
            return;
        }

        if (owner != DrumOwner.Manual && audition == null)
        {
            Debug.LogError(
                "DrumHitVisual: assign Bard Audition.",
                this
            );
            return;
        }

        restingPosition = drumVisual.localPosition;
        restingColor = drumRenderer.color;
        initialized = true;

        subscribedAudition = audition;
        subscribedOwner = owner;

        if (subscribedAudition != null)
        {
            if (subscribedOwner == DrumOwner.Guide)
                subscribedAudition.GuideDrumHit += PlayHit;
            else if (subscribedOwner == DrumOwner.Player)
                subscribedAudition.PlayerDrumHit += PlayHit;
        }
    }

    // Future NPC playback can call this directly.
    public void PlayHit()
    {
        if (!isActiveAndEnabled || !initialized)
            return;

        elapsed = 0f;
        animating = true;

        drumRenderer.color = highlightColor;
    }

    void Update()
    {
        if (!initialized || !animating)
            return;

        if (drumVisual == null || drumRenderer == null)
            return;

        elapsed += Time.unscaledDeltaTime;

        float duration = Mathf.Max(0.01f, animationDuration);
        float progress = Mathf.Clamp01(elapsed / duration);

        float lift =
            Mathf.Sin(progress * Mathf.PI) * bounceHeight;

        drumVisual.localPosition =
            restingPosition + Vector3.up * lift;

        drumRenderer.color = Color.Lerp(
            highlightColor,
            restingColor,
            progress
        );

        if (progress >= 1f)
        {
            animating = false;
            RestoreVisual();
        }
    }

    void RestoreVisual()
    {
        if (drumVisual != null)
            drumVisual.localPosition = restingPosition;

        if (drumRenderer != null)
            drumRenderer.color = restingColor;
    }

    void OnDisable()
    {
        if (subscribedAudition != null)
        {
            if (subscribedOwner == DrumOwner.Guide)
                subscribedAudition.GuideDrumHit -= PlayHit;
            else if (subscribedOwner == DrumOwner.Player)
                subscribedAudition.PlayerDrumHit -= PlayHit;
        }

        subscribedAudition = null;

        if (initialized)
            RestoreVisual();

        initialized = false;
        animating = false;
    }
}