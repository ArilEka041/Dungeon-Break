using UnityEngine;

public class EnemyAnimation : MonoBehaviour
{
    private Animator animator;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;

    [SerializeField] private bool useRigidbodyVelocity = true;
    [SerializeField] private float movementThreshold = 0.01f;
    [SerializeField] bool canIdle;

    public enum DirectionMode
    {
        TwoDirections,
        FourDirections,
        EightDirections
    }

    [Header("Direction")]
    [SerializeField] private DirectionMode directionMode = DirectionMode.FourDirections;

    private Vector2 lastPosition;
    private Vector2 lastDir = Vector2.down;
    private Vector2 smoothedVelocity; // Smoothed velocity to prevent flicker
    
    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        lastPosition = transform.position;
    }

    private void LateUpdate()
    {
        Vector2 move;
        if (useRigidbodyVelocity && rb != null)
        {
            move = rb.linearVelocity;
        }
        else
        {
            Vector2 currentPos = transform.position;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            move = (currentPos - lastPosition) / dt;
            lastPosition = currentPos;
        }

        // Smooth the velocity to prevent single-frame drops causing animation reset
        smoothedVelocity = Vector2.Lerp(smoothedVelocity, move, 0.3f);

        bool isRunning = smoothedVelocity.sqrMagnitude > movementThreshold * movementThreshold;

        if (canIdle)
        {
            animator.SetBool("isMoving", isRunning);
        }

        // Only update direction when actually moving — keep last direction when idle
        if (isRunning)
        {
            Vector2 snapped = SnapDirection(smoothedVelocity);
            lastDir = snapped;
        }

        // Always set the animator parameters using lastDir so it never resets to default
        animator.SetFloat("MoveX", lastDir.x);
        animator.SetFloat("MoveY", lastDir.y);

        HandleFlip(move, lastDir);
    }

    private void HandleFlip(Vector2 rawMove, Vector2 snappedDir)
    {
        if (spriteRenderer == null) return;

        if (directionMode == DirectionMode.TwoDirections)
        {
            if (rawMove.x > movementThreshold)
                spriteRenderer.flipX = true;
            else if (rawMove.x < -movementThreshold)
                spriteRenderer.flipX = false;
            return;
        }

        if (directionMode == DirectionMode.FourDirections)
        {
            if (snappedDir.x == 0) return;
        }

        if (rawMove.x > movementThreshold)
            spriteRenderer.flipX = true;
        else if (rawMove.x < -movementThreshold)
            spriteRenderer.flipX = false;
    }

    private Vector2 SnapDirection(Vector2 move)
    {
        Vector2 dir = move.normalized;
        switch (directionMode)
        {
            case DirectionMode.TwoDirections:
                return Vector2.right;

            case DirectionMode.FourDirections:
                if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y))
                    return dir.x > 0 ? Vector2.right : Vector2.left;
                else
                    return dir.y > 0 ? Vector2.up : Vector2.down;

            case DirectionMode.EightDirections:
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                angle = (angle + 360f) % 360f;
                float snapped = Mathf.Round(angle / 45f) * 45f;
                return new Vector2(
                    Mathf.Cos(snapped * Mathf.Deg2Rad),
                    Mathf.Sin(snapped * Mathf.Deg2Rad)
                ).normalized;
        }
        return Vector2.down;
    }
}