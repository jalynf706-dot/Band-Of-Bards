using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField]
    private float moveSpeed = 4f;

    [Header("CharacterArt references")]
    [SerializeField]
    private Animator animator;

    [SerializeField]
    private SpriteRenderer characterRenderer;

    [Header("Direction of the original artwork")]
    [SerializeField]
    private bool artworkFacesRight = true;

    private Rigidbody2D rb;
    private Vector2 movement;

    private static readonly int IsMoving =
        Animator.StringToHash("IsMoving");

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (characterRenderer == null && animator != null)
            characterRenderer = animator.GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        movement = Vector2.zero;

        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;

        // Keyboard
        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed)
                movement.y += 1;

            if (keyboard.sKey.isPressed)
                movement.y -= 1;

            if (keyboard.aKey.isPressed)
                movement.x -= 1;

            if (keyboard.dKey.isPressed)
                movement.x += 1;
        }

        // Xbox Left Stick
        if (gamepad != null)
        {
            Vector2 stickInput = gamepad.leftStick.ReadValue();

            if (stickInput.magnitude > 0.1f)
            {
                movement = stickInput;
            }
        }

        movement = movement.normalized;

        if (animator != null)
            animator.SetBool(IsMoving, movement.sqrMagnitude > 0f);

        if (characterRenderer != null && movement.x != 0f)
        {
            bool movingRight = movement.x > 0f;

            characterRenderer.flipX = artworkFacesRight
                ? !movingRight
                : movingRight;
        }
    }

    private void FixedUpdate()
    {
        rb.MovePosition(
            rb.position +
            movement * moveSpeed * Time.fixedDeltaTime
        );
    }

    private void OnDisable()
    {
        movement = Vector2.zero;

        if (animator != null)
            animator.SetBool(IsMoving, false);
    }
}