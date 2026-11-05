using UnityEngine;

public class BardDrummerVisual : MonoBehaviour
{
    [Header("References")]
    public BardAudition audition;
    public Transform bard;

    [Header("Recruitment movement")]
    public float moveSpeed = 2f;
    public Vector3 recruitedOffset = new Vector3(1.4f, 0f, 0f);

    private Vector3 startingPosition;

    void Start()
    {
        if (audition == null || bard == null)
        {
            Debug.LogError(
                "BardDrummerVisual: assign Audition and Bard.",
                this
            );

            enabled = false;
            return;
        }

        startingPosition = transform.position;
    }

    void Update()
    {
        // Move beside the bard after recruitment.
        // Otherwise remain at the original position.
        Vector3 destination = audition.IsRecruited
            ? bard.position + recruitedOffset
            : startingPosition;

        transform.position = Vector3.MoveTowards(
            transform.position,
            destination,
            moveSpeed * Time.unscaledDeltaTime
        );
    }
}