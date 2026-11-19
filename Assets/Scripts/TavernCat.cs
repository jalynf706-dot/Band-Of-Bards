using UnityEngine;

public class TavernCat : MonoBehaviour
{
    [Header("Assign these in the Inspector")]
    [SerializeField] private Transform otherRestSpot;
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer catRenderer;

    [Header("Settings")]
    [SerializeField] private float runSpeed = 2f;
    [SerializeField] private bool artworkFacesRight = true;

    private Vector3 startingPosition;
    private Vector3 destination;

    private bool running;
    private bool atOtherSpot;
    private bool initialized;

    public bool IsRunningAway => running;

    private static readonly int IsRunning =
        Animator.StringToHash("IsRunning");

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (catRenderer == null)
            catRenderer = GetComponentInChildren<SpriteRenderer>();

        startingPosition = transform.position;
        destination = startingPosition;

        if (otherRestSpot == null ||
            animator == null ||
            catRenderer == null)
        {
            Debug.LogError(
                "Assign Other Rest Spot, Animator, and Cat Renderer "
                + "on TavernCat.",
                this
            );

            enabled = false;
            return;
        }

        initialized = true;
        animator.SetBool(IsRunning, false);
    }

    private void Update()
    {
        if (running)
            MoveCat();
    }

    // Call this ONLY when the singing challenge fails.
    public void RunAway()
    {
        if (!initialized || !isActiveAndEnabled || running)
            return;

        destination = atOtherSpot
            ? startingPosition
            : otherRestSpot.position;

        destination.z = transform.position.z;

        float horizontalDirection =
            destination.x - transform.position.x;

        if (Mathf.Abs(horizontalDirection) > 0.01f)
        {
            bool movingRight = horizontalDirection > 0f;

            catRenderer.flipX = artworkFacesRight
                ? !movingRight
                : movingRight;
        }

        running = true;
        animator.SetBool(IsRunning, true);
    }

    private void MoveCat()
    {
        transform.position = Vector3.MoveTowards(
            transform.position,
            destination,
            Mathf.Max(0f, runSpeed) * Time.deltaTime
        );

        if (Vector3.Distance(transform.position, destination) < 0.01f)
        {
            transform.position = destination;
            running = false;
            atOtherSpot = !atOtherSpot;

            animator.SetBool(IsRunning, false);
        }
    }
}