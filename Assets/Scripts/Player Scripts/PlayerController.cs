using UnityEngine;
using static TutorialPanels;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public Rigidbody2D rb;

    public float moveSpeed = 2.5f;
    public float runSpeed = 5f;
    public float deceleration = 10f;

    // Running state
    private bool isRunning = false;

    // Puase state
    private bool paused;

    // Control flags
    private bool canRun = true;
    private bool canInteract = true;

    [Header("Components")]
    public Animator anim;

    private Vector2 movement;
    private Vector2 lastDirection = Vector2.down;

    // Animator parameter hashes
    private static readonly int MoveX = Animator.StringToHash("MoveX");
    private static readonly int MoveY = Animator.StringToHash("MoveY");
    private static readonly int IsMoving = Animator.StringToHash("isMoving");

    [Header("After Images")]
    private SpriteRenderer spriteRenderer;

    public GameObject afterImagePrefab;
    public float afterImageInterval = 0.05f;

    private float afterImageTimer;

    [Header("RGB After Image Effect")]
    public bool useRGBAfterImages = true;

    private readonly Color[] rgbColors =
    {
        new Color(0f, 1f, 1f, 0.4f), // Cyan
        new Color(1f, 0f, 1f, 0.4f), // Magenta
        new Color(0.4f, 0.8f, 1f, 0.4f), // Electric Blue
        new Color(1f, 1f, 0f, 0.4f), // Yellow
        new Color(0f, 1f, 0f, 0.4f), // Green
        new Color(1f, 0f, 0f, 0.4f), // Red
        new Color(0f, 0.5f, 1f, 0.4f) // Blue
    };
    private int colorIndex = 0;

    // STAIRS TEST
    private bool onStairs = false;
    private bool onStairsInverse = false;
    private Vector2 stairDirection = new Vector2(1f, 0.4f);

    // JOYSTICK
    public Joystick joystick;

    // === Mobile interact button ===
    private static float interactPressedTime = -1f;



    private RigidbodyConstraints2D defaultConstraints;








    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        defaultConstraints = rb.constraints;
        TutorialState.Shown = false;
    }

    public void SetPaused(bool value)
    {
        paused = value;

        if (paused)
        {
            rb.linearVelocity = Vector2.zero;
            rb.constraints = RigidbodyConstraints2D.FreezePosition | RigidbodyConstraints2D.FreezeRotation;
        }
        else
        {
            rb.constraints = defaultConstraints;
        }
    }

    void Update()
    {
        // if game is paused, stop all movement and input
        if (GameState.IsPaused)
        {
            rb.linearVelocity = Vector2.zero;
            anim.SetBool(IsMoving, false);
            return;
        }

        // Stop movement during dialogue
        if (DialogueManager.Instance != null &&
            DialogueManager.Instance.IsDialogueActive())
        {
            rb.linearVelocity = Vector2.zero;
            anim.SetBool(IsMoving, false);
            return;
        }

        // Movement input (always allowed)
        movement.x = Input.GetAxisRaw("Horizontal") + joystick.Horizontal;
        movement.y = Input.GetAxisRaw("Vertical") + joystick.Vertical;
        movement = movement.normalized;

        if (movement != Vector2.zero)
        {
            rb.linearVelocity = movement * moveSpeed;
            lastDirection = movement;

            anim.SetBool(IsMoving, true);
            anim.SetFloat(MoveX, movement.x);
            anim.SetFloat(MoveY, movement.y);
        }
        else
        {
            rb.linearVelocity = Vector2.Lerp(
                rb.linearVelocity,
                Vector2.zero,
                deceleration * Time.deltaTime
            );

            anim.SetBool(IsMoving, false);
            anim.SetFloat(MoveX, lastDirection.x);
            anim.SetFloat(MoveY, lastDirection.y);
        }

        // Run (only if allowed)
        if ((Input.GetKey(KeyCode.LeftShift) || isRunning) && canRun)
        {
            moveSpeed = runSpeed;
        }
        else
        {
            moveSpeed = 2.5f;
        }

        // Spawn afterimages while running
        if ((Input.GetKey(KeyCode.LeftShift) || isRunning) && movement != Vector2.zero && canRun)
        {
            afterImageTimer -= Time.deltaTime;

            if (afterImageTimer <= 0)
            {
                SpawnAfterImage();
                afterImageTimer = afterImageInterval;
            }
        }

        // STAIRS MOVEMENT
        stairDirection = stairDirection.normalized;
        if (onStairs)
        {
            if (movement.x > 0)
                rb.linearVelocity = new Vector2(1f, 0.4f).normalized * moveSpeed;
            else if (movement.x < 0)
                rb.linearVelocity = new Vector2(-1f, -0.4f).normalized * moveSpeed;
        }
        else if (onStairsInverse)
        {
            if (movement.x < 0)
                rb.linearVelocity = new Vector2(-1f, 0.4f).normalized * moveSpeed;
            else if (movement.x > 0)
                rb.linearVelocity = new Vector2(1f, -0.4f).normalized * moveSpeed;
        }
        else
        {
            rb.linearVelocity = movement * moveSpeed;
        }
    }

    // Running (for mobile) just a bool
    public void OnRunButtonDown()
    {
        if (canRun) isRunning = true;
    }

    public void OnRunButtonUp()
    {
        isRunning = false;
    }

    // STAIR MOVEMENT TAGS
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("StairRightUp"))
            onStairs = true;

        if (other.CompareTag("StairLeftUp"))
            onStairsInverse = true;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("StairRightUp"))
            onStairs = false;

        if (other.CompareTag("StairLeftUp"))
            onStairsInverse = false;
    }

    void SpawnAfterImage()
    {
        GameObject ghost = Instantiate(
            afterImagePrefab,
            transform.position,
            Quaternion.identity
        );

        SpriteRenderer ghostSR = ghost.GetComponent<SpriteRenderer>();
        ghostSR.sprite = spriteRenderer.sprite;
        ghostSR.flipX = spriteRenderer.flipX;
        ghostSR.sortingLayerID = spriteRenderer.sortingLayerID;
        ghostSR.sortingOrder = spriteRenderer.sortingOrder;
        ghost.transform.localScale = transform.localScale;

        if (useRGBAfterImages)
        {
            ghostSR.color = rgbColors[colorIndex];
            colorIndex++;
            if (colorIndex >= rgbColors.Length) colorIndex = 0;
        }
    }

    // === Control Toggles ===
    public void SetRunAndInteractEnabled(bool enabled)
    {
        canRun = enabled;
        canInteract = enabled;
        if (!enabled) isRunning = false;
    }

    public bool CanInteract()
    {
        return canInteract;
    }


    public void OnInteractButton()
    {
        if (!canInteract) return;
        interactPressedTime = Time.unscaledTime;
    }

    // returns true once per press (and only if the press was very recent)
    public static bool ConsumeInteract()
    {
        if (Time.unscaledTime - interactPressedTime < 0.2f)
        {
            interactPressedTime = -1f;
            return true;
        }
        return false;
    }

}
