using UnityEngine;

public class PlayerAnimation : MonoBehaviour
{
    Animator animator;
    SpriteRenderer spriteRenderer;

    Vector2 lastMoveDir = Vector2.down;

    void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void SetDirection(Vector2 moveDir, bool isMoving)
    {
        animator.SetBool("isMoving", isMoving);

        // Handle flipping
        if (moveDir.x > 0)
        {
            spriteRenderer.flipX = true;
        }
        else if (moveDir.x < 0)
        {
            spriteRenderer.flipX = false;
        }

        if (!isMoving)
        {
            animator.SetFloat("MoveX", 0);
            animator.SetFloat("MoveY", 0);

            animator.SetFloat("LastMoveX", lastMoveDir.x);
            animator.SetFloat("LastMoveY", lastMoveDir.y);
        }
        else
        {
            Vector2 normalizedDir = moveDir.normalized;

            animator.SetFloat("MoveX", normalizedDir.x);
            animator.SetFloat("MoveY", normalizedDir.y);

            animator.SetFloat("LastMoveX", normalizedDir.x);
            animator.SetFloat("LastMoveY", normalizedDir.y);

            lastMoveDir = normalizedDir;
        }
    }
}
