using UnityEngine;

/// <summary>
/// 2D Platformer player controller cho Map scene.
///
/// Setup:
///   1. Tạo Player GameObject
///   2. Thêm: Rigidbody2D, CapsuleCollider2D, SpriteRenderer, Animator (optional)
///   3. Gán script này
///   4. Tạo child GameObject "GroundCheck" đặt dưới chân player
///   5. Tag player là "Player"
///   6. Tạo Layer "Ground" cho platform/tilemap
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CapsuleCollider2D))]
public class MapPlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float jumpForce = 12f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.15f;
    public LayerMask groundLayer;

    [Header("Animator Parameters (để trống nếu không dùng)")]
    public string animSpeed = "Speed";
    public string animJump = "Jump";
    public string animGround = "IsGrounded";

    // ── Internal ──────────────────────────────────────────────
    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sr;
    private bool isGrounded;
    private bool locked;

    // ─────────────────────────────────────────────────────────
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();

        rb.freezeRotation = true;
    }

    private void Update()
    {
        if (locked) return;

        float h = Input.GetAxisRaw("Horizontal");

        // ── Move ──────────────────────────────────────────────
        rb.linearVelocity = new Vector2(h * moveSpeed, rb.linearVelocity.y);

        // ── Flip sprite ───────────────────────────────────────
        if (sr != null)
        {
            if (h > 0.01f) sr.flipX = false;
            else if (h < -0.01f) sr.flipX = true;
        }

        // ── Ground check ──────────────────────────────────────
        Vector2 checkPos = groundCheck != null
            ? (Vector2)groundCheck.position
            : (Vector2)transform.position + Vector2.down * 0.5f;

        isGrounded = Physics2D.OverlapCircle(checkPos, groundCheckRadius, groundLayer);

        // ── Jump ──────────────────────────────────────────────
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            if (anim != null) anim.SetTrigger(animJump);
        }

        // ── Animator ──────────────────────────────────────────
        if (anim != null)
        {
            if (!string.IsNullOrEmpty(animSpeed))
                anim.SetFloat(animSpeed, Mathf.Abs(h));
            if (!string.IsNullOrEmpty(animGround))
                anim.SetBool(animGround, isGrounded);
        }
    }

    // ── Lock / Unlock (gọi khi encounter bắt đầu/kết thúc) ──
    public void Lock()
    {
        locked = true;
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;
        if (anim != null && !string.IsNullOrEmpty(animSpeed))
            anim.SetFloat(animSpeed, 0);
    }

    public void Unlock()
    {
        locked = false;
        rb.bodyType = RigidbodyType2D.Dynamic;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}