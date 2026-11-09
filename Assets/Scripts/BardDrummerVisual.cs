using UnityEngine;

public class BardDrummerVisual : MonoBehaviour
{
    public BardAudition audition;
    public BardClapDetector clapDetector;
    public Transform bard;

    public float moveSpeed = 2f;
    public float bounceHeight = 0.18f;

    private Vector3 startingPosition;
    private Vector3 groundPosition;
    private float bounce;

    void Start()
    {
        if (audition == null || clapDetector == null || bard == null)
        {
            Debug.LogError(
                "Connect Audition, Clap Detector, and Bard."
            );

            enabled = false;
            return;
        }
        audition.PlayerDrumHit += ReactToClap;

        startingPosition = transform.position;
        groundPosition = startingPosition;

    }

    void ReactToClap()
    {
        Debug.Log("Visual Bounce");
        if (isActiveAndEnabled)
            bounce = bounceHeight;
    }

    void Update()
    {
        // After recruitment, stand beside the bard.
        // On replay, return to the original position.
        Vector3 destination = audition.IsRecruited
            ? bard.position + new Vector3(1.4f, 0f, 0f)
            : startingPosition;

        groundPosition = Vector3.MoveTowards(
            groundPosition,
            destination,
            moveSpeed * Time.deltaTime
        );

        bounce = Mathf.MoveTowards(
            bounce,
            0f,
            Time.deltaTime * 0.8f
        );

        transform.position =
            groundPosition + Vector3.up * bounce;
    }

    void OnDestroy()
    {
        if (audition != null)
            audition.PlayerDrumHit -= ReactToClap;
    }
}