using UnityEngine;

namespace Dat
{

public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 8f;
    public float jumpForce = 12f;
    public LayerMask groundLayer;
    public Transform groundCheck;

    private Rigidbody2D rb;
    private Animator anim;
    private bool isFacingRight = true;
    private bool isGrounded;

    // Biến lưu trữ giá trị đầu vào
    private float moveInput;
    private PlayerCombat combat;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        combat = GetComponent<PlayerCombat>();
    }

    void Update()
    {
        // Kiểm tra nếu đang đánh thì khóa di chuyển
        if (combat != null && combat.IsAttackingMovement())
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            anim.SetFloat("speed", 0);
            return;
        }

        // --- 1. XỬ LÝ INPUT PHÍM MŨI TÊN ---
        moveInput = 0;

        if (Input.GetKey(KeyCode.LeftArrow))
        {
            moveInput = -1;
        }
        else if (Input.GetKey(KeyCode.RightArrow))
        {
            moveInput = 1;
        }

        // --- 2. DI CHUYỂN VẬT LÝ ---
        rb.linearVelocity = new Vector2(moveInput * moveSpeed, rb.linearVelocity.y);
        
        // Cập nhật Animator
        anim.SetFloat("speed", Mathf.Abs(moveInput));

        // --- 3. KIỂM TRA MẶT ĐẤT & NHẢY ---
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, 0.2f, groundLayer);
        anim.SetBool("isGrounded", isGrounded);
        anim.SetFloat("yVelocity", rb.linearVelocity.y);

        // Nhảy bằng phím mũi tên lên (Up Arrow)
        if (Input.GetKeyDown(KeyCode.UpArrow) && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        }

        // --- 4. XOAY HƯỚNG (FLIP) ---
        if (moveInput > 0 && !isFacingRight) Flip();
        else if (moveInput < 0 && isFacingRight) Flip();
    }

    void Flip()
    {
        isFacingRight = !isFacingRight;
        // Xoay nhân vật bằng cách lật Scale X hoặc Rotate
        Vector3 scaler = transform.localScale;
        scaler.x *= -1;
        transform.localScale = scaler;
    }

    // Vẽ công cụ hỗ trợ trong cửa sổ Scene
    private void OnDrawGizmos()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, 0.2f);
        }
    }
}

} // end namespace Dat