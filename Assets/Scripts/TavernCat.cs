using UnityEngine;
using UnityEngine.InputSystem;

public class TavernCat : MonoBehaviour
{
    [Header("Assign these in the Inspector")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform otherRestSpot;
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer catRenderer;

    [Header("Settings")]
    [SerializeField] private float interactionDistance = 1.5f;
    [SerializeField] private float runSpeed = 2f;
    [SerializeField] private bool artworkFacesRight = true;

    private Vector3 startingPosition;
    private Vector3 destination;
    private bool running;
    private bool atOtherSpot;

    private static readonly int IsRunning =
        Animator.StringToHash("IsRunning");

    private void Start()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (catRenderer == null)
            catRenderer = GetComponentInChildren<SpriteRenderer>();

        if (player == null || otherRestSpot == null ||
            animator == null || catRenderer == null)
        {
            Debug.LogError(
                "Assign all four references on the TavernCat script.",
                this
            );

            enabled = false;
            return;
        }

        startingPosition = transform.position;
        animator.SetBool(IsRunning, false);
    }

    private void Update()
    {
        if (running)
        {
            MoveCat();
            return;
        }

        Keyboard keyboard = Keyboard.current;

        if (keyboard != null &&
            PlayerIsNearby() &&
            keyboard.eKey.wasPressedThisFrame)
        {
            destination = atOtherSpot
                ? startingPosition
                : otherRestSpot.position;

            // Keep the cat on its existing 2D depth.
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
    }

    private void MoveCat()
    {
        transform.position = Vector3.MoveTowards(
            transform.position,
            destination,
            runSpeed * Time.deltaTime
        );

        if (Vector3.Distance(transform.position, destination) < 0.01f)
        {
            transform.position = destination;
            running = false;
            atOtherSpot = !atOtherSpot;

            animator.SetBool(IsRunning, false);
        }
    }

    private bool PlayerIsNearby()
    {
        return player != null &&
            Vector2.Distance(player.position, transform.position)
            <= interactionDistance;
    }

    private void OnGUI()
    {
        if (!enabled || running || !PlayerIsNearby())
            return;

        GUI.Box(
            new Rect(
                Screen.width / 2f - 130f,
                Screen.height - 80f,
                260f,
                40f
            ),
            "Press E to approach the cat"
        );
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(
            transform.position,
            interactionDistance
        );
    }
}