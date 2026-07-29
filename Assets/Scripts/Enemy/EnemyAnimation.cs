using UnityEngine;

public enum DefaultFacing
{
    Right,
    Left,
}

public class EnemyAnimation : MonoBehaviour
{
    [System.Serializable]
    public class DirectionSprites
    {
        public Sprite up;
        public Sprite down;
        public Sprite side;
    }

    [System.Serializable]
    public class CharacterPart
    {
        public SpriteRenderer renderer;
        public DirectionSprites sprites;
    }

    [Header("Sprite Settings")]
    [SerializeField]
    private DefaultFacing defaultFacing = DefaultFacing.Right;

    [Header("Character Parts")]
    [SerializeField]
    private CharacterPart[] parts;

    [Header("Arm Transforms")]
    [SerializeField]
    private Transform leftArm;

    [SerializeField]
    private Transform rightArm;

    [Header("Arm Offsets")]
    [SerializeField]
    private Vector2 sideLeftArmOffset;

    [SerializeField]
    private Vector2 sideRightArmOffset;

    [SerializeField]
    private Vector2 upLeftArmOffset;

    [SerializeField]
    private Vector2 upRightArmOffset;

    private Vector3 leftArmDefaultPos;
    private Vector3 rightArmDefaultPos;

    [Header("Leg Transforms")]
    [SerializeField]
    private Transform leftLeg;

    [SerializeField]
    private Transform rightLeg;

    [Header("Leg Offsets")]
    [SerializeField]
    private Vector2 sideLeftLegOffset;

    [SerializeField]
    private Vector2 sideRightLegOffset;

    [SerializeField]
    private Vector2 upLeftLegOffset;

    [SerializeField]
    private Vector2 upRightLegOffset;

    private Vector3 leftLegDefaultPos;
    private Vector3 rightLegDefaultPos;

    [Header("Flip Offsets")]
    [SerializeField]
    private Vector2 leftArmFlipOffset;

    [SerializeField]
    private Vector2 rightArmFlipOffset;

    [SerializeField]
    private Vector2 leftLegFlipOffset;

    [SerializeField]
    private Vector2 rightLegFlipOffset;

    [Header("Optional Animator")]
    [SerializeField]
    private Animator animator;

    [SerializeField]
    private bool canIdle;

    [Header("Movement Detection")]
    [SerializeField]
    private bool useRigidbodyVelocity = true;

    [SerializeField]
    private float movementThreshold = 0.01f;

    private Rigidbody2D rb;
    private Vector2 lastPosition;
    private Vector2 lastMoveDir = Vector2.down;
    private Vector2 smoothedVelocity; // Smoothed velocity to prevent flicker

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        lastPosition = transform.position;

        if (leftArm != null)
            leftArmDefaultPos = leftArm.localPosition;
        if (rightArm != null)
            rightArmDefaultPos = rightArm.localPosition;
        if (leftLeg != null)
            leftLegDefaultPos = leftLeg.localPosition;
        if (rightLeg != null)
            rightLegDefaultPos = rightLeg.localPosition;
    }

    // Runs in Update (not LateUpdate) so that Animator evaluates AFTER this and
    // can apply walk-cycle curves (e.g. leg bob on localPosition.y) on top of
    // the direction-based pose we set here, instead of being overwritten by it.
    private void Update()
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

        bool isMoving = smoothedVelocity.sqrMagnitude > movementThreshold * movementThreshold;

        if (animator != null && canIdle)
        {
            animator.SetBool("isMoving", isMoving);
        }

        // Only update direction when actually moving — keep last direction when idle
        if (isMoving)
        {
            lastMoveDir = smoothedVelocity.normalized;
        }

        ApplyDirection(lastMoveDir);
        UpdateArmPosition(lastMoveDir);
        UpdateLegPosition(lastMoveDir);
    }

    private void ApplyDirection(Vector2 dir)
    {
        bool invert = defaultFacing == DefaultFacing.Left;

        foreach (CharacterPart part in parts)
        {
            if (part.renderer == null)
                continue;

            if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y))
            {
                part.renderer.sprite = part.sprites.side;

                // If sprite artwork faces left by default,
                // invert the flip logic.
                part.renderer.flipX = invert ? dir.x > 0 : dir.x < 0;
            }
            else
            {
                part.renderer.flipX = false;
                part.renderer.sprite = dir.y > 0 ? part.sprites.up : part.sprites.down;
            }
        }
    }

    private void UpdateArmPosition(Vector2 dir)
    {
        if (leftArm == null || rightArm == null)
            return;

        bool side = Mathf.Abs(dir.x) > Mathf.Abs(dir.y);
        bool up = dir.y > 0 && !side;
        bool flipped = side && (defaultFacing == DefaultFacing.Right ? dir.x < 0 : dir.x > 0);

        if (side)
        {
            if (flipped)
            {
                leftArm.localPosition =
                    rightArmDefaultPos
                    + (Vector3)FlipOffset(sideRightArmOffset, true)
                    + (Vector3)leftArmFlipOffset;

                rightArm.localPosition =
                    leftArmDefaultPos
                    + (Vector3)FlipOffset(sideLeftArmOffset, true)
                    + (Vector3)rightArmFlipOffset;
            }
            else
            {
                leftArm.localPosition = leftArmDefaultPos + (Vector3)sideLeftArmOffset;

                rightArm.localPosition = rightArmDefaultPos + (Vector3)sideRightArmOffset;
            }
        }
        else if (up)
        {
            // Swap arm positions when facing up
            leftArm.localPosition = rightArmDefaultPos + (Vector3)upLeftArmOffset;

            rightArm.localPosition = leftArmDefaultPos + (Vector3)upRightArmOffset;
        }
        else
        {
            // Facing down
            leftArm.localPosition = leftArmDefaultPos;
            rightArm.localPosition = rightArmDefaultPos;
        }
    }

    private void UpdateLegPosition(Vector2 dir)
    {
        if (leftLeg == null || rightLeg == null)
            return;

        bool side = Mathf.Abs(dir.x) > Mathf.Abs(dir.y);
        bool up = dir.y > 0 && !side;
        bool flipped = side && (defaultFacing == DefaultFacing.Right ? dir.x < 0 : dir.x > 0);

        if (side)
        {
            if (flipped)
            {
                leftLeg.localPosition =
                    rightLegDefaultPos
                    + (Vector3)FlipOffset(sideRightLegOffset, true)
                    + (Vector3)leftLegFlipOffset;

                rightLeg.localPosition =
                    leftLegDefaultPos
                    + (Vector3)FlipOffset(sideLeftLegOffset, true)
                    + (Vector3)rightLegFlipOffset;
            }
            else
            {
                leftLeg.localPosition = leftLegDefaultPos + (Vector3)sideLeftLegOffset;
                rightLeg.localPosition = rightLegDefaultPos + (Vector3)sideRightLegOffset;
            }
        }
        else if (up)
        {
            // Swap, same pattern as arms
            leftLeg.localPosition = rightLegDefaultPos + (Vector3)upLeftLegOffset;
            rightLeg.localPosition = leftLegDefaultPos + (Vector3)upRightLegOffset;
        }
        else
        {
            // Facing down
            leftLeg.localPosition = leftLegDefaultPos;
            rightLeg.localPosition = rightLegDefaultPos;
        }
    }

    private Vector2 FlipOffset(Vector2 offset, bool flipped)
    {
        if (flipped)
            offset.x *= -1;

        return offset;
    }
}
