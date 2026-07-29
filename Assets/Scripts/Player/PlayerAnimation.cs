using UnityEngine;

public class PlayerAnimation : MonoBehaviour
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

    [SerializeField]
    private Animator animator;

    private Vector2 lastMoveDir = Vector2.down;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        leftArmDefaultPos = leftArm.localPosition;
        rightArmDefaultPos = rightArm.localPosition;
        leftLegDefaultPos = leftLeg.localPosition;
        rightLegDefaultPos = rightLeg.localPosition;
    }

    public void SetDirection(Vector2 moveDir, bool isMoving)
    {
        animator.SetBool("isMoving", isMoving);

        if (isMoving)
        {
            lastMoveDir = moveDir.normalized;
        }

        ApplyDirection(lastMoveDir);
    }

    private void ApplyDirection(Vector2 dir)
    {
        bool invert = defaultFacing == DefaultFacing.Left;

        foreach (CharacterPart part in parts)
        {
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

    void LateUpdate()
    {
        UpdateArmPosition(lastMoveDir);
        UpdateLegPosition(lastMoveDir);
    }

    private void UpdateArmPosition(Vector2 dir)
    {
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
            // Tukar posisi tangan saat melihat ke atas
            leftArm.localPosition = rightArmDefaultPos + (Vector3)upLeftArmOffset;

            rightArm.localPosition = leftArmDefaultPos + (Vector3)upRightArmOffset;
        }
        else
        {
            // Menghadap bawah
            leftArm.localPosition = leftArmDefaultPos;
            rightArm.localPosition = rightArmDefaultPos;
        }
    }

    private void UpdateLegPosition(Vector2 dir)
    {
        bool side = Mathf.Abs(dir.x) > Mathf.Abs(dir.y);
        bool flipped = side && (defaultFacing == DefaultFacing.Right ? dir.x < 0 : dir.x > 0);

        Vector3 leftPos = leftLeg.localPosition;
        Vector3 rightPos = rightLeg.localPosition;

        if (side)
        {
            if (flipped)
            {
                leftLeg.localPosition =
                    rightPos
                    + (Vector3)FlipOffset(sideRightLegOffset, true)
                    + (Vector3)leftLegFlipOffset;

                rightLeg.localPosition =
                    leftPos
                    + (Vector3)FlipOffset(sideLeftLegOffset, true)
                    + (Vector3)rightLegFlipOffset;
            }
            else
            {
                leftLeg.localPosition = leftPos + (Vector3)sideLeftLegOffset;

                rightLeg.localPosition = rightPos + (Vector3)sideRightLegOffset;
            }
        }
    }

    private Vector2 FlipOffset(Vector2 offset, bool flipped)
    {
        if (flipped)
            offset.x *= -1;

        return offset;
    }
}
