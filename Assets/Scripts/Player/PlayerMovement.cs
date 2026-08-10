using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : Sortable
{
    public const float DEFAULT_MOVESPEED = 2f;

    [HideInInspector]
    public float moveH,
        moveV;

    [HideInInspector]
    public Vector2 moveDir;

    [HideInInspector]
    public Vector2 lastMovedVector;

    [HideInInspector]
    public float lastHorizontalVector;

    [HideInInspector]
    public float lastVerticalVector;

    [HideInInspector]
    public bool isMoving;

    [HideInInspector]
    private Camera mainCam;

    [HideInInspector]
    private Vector3 mousePos;

    Rigidbody2D rb;
    PlayerStats player;
    PlayerAnimation playerAnim;

    public static PlayerMovement instance;

    private void Awake()
    {
        instance = this;
    }

    protected override void Start()
    {
        base.Start();
        player = FindAnyObjectByType<PlayerStats>();
        rb = GetComponent<Rigidbody2D>();
        playerAnim = GetComponentInChildren<PlayerAnimation>();
        lastMovedVector = Vector2.right;

        mainCam = GameObject.FindGameObjectWithTag("MainCamera").GetComponent<Camera>();
    }

    void Update()
    {
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            Vector2 mouseScreenPosition = Mouse.current.position.ReadValue();

            Vector3 mouseWorldPosition = Camera.main.ScreenToWorldPoint(mouseScreenPosition);

            mouseWorldPosition.z = transform.position.z;

            rb.position = mouseWorldPosition;
        }

        InputManagement();
    }

    void FixedUpdate()
    {
        Move();
        playerAnim.SetDirection(lastMovedVector, isMoving);
    }

    void InputManagement()
    {
        if (GameManager.instance.isGameOver)
        {
            isMoving = false;
            return;
        }

        // New Input System
        Vector2 rawInput =
            Keyboard.current != null
                ? new Vector2(
                    (
                        Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed
                            ? 1f
                            : 0f
                    )
                        + (
                            Keyboard.current.aKey.isPressed
                            || Keyboard.current.leftArrowKey.isPressed
                                ? -1f
                                : 0f
                        ),
                    (
                        Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed
                            ? 1f
                            : 0f
                    )
                        + (
                            Keyboard.current.sKey.isPressed
                            || Keyboard.current.downArrowKey.isPressed
                                ? -1f
                                : 0f
                        )
                )
                : Vector2.zero;

        // Also support gamepad
        if (Gamepad.current != null)
        {
            Vector2 stick = Gamepad.current.leftStick.ReadValue();
            if (stick.magnitude > 0.1f)
                rawInput = stick;
        }

        moveH = rawInput.x;
        moveV = rawInput.y;
        moveDir = rawInput.normalized;
        isMoving = rawInput != Vector2.zero;

        if (moveDir.x != 0)
        {
            lastHorizontalVector = moveDir.x;
            lastMovedVector = new Vector2(lastHorizontalVector, 0f);
        }
        if (moveDir.y != 0)
        {
            lastVerticalVector = moveDir.y;
            lastMovedVector = new Vector2(0f, lastVerticalVector);
        }
        if (moveDir.x != 0 && moveDir.y != 0)
        {
            lastMovedVector = new Vector2(lastHorizontalVector, lastVerticalVector);
        }
    }

    void Move()
    {
        if (GameManager.instance.isGameOver)
            return;
        rb.linearVelocity = moveDir * DEFAULT_MOVESPEED * player.Stats.moveSpeed;
    }
}
