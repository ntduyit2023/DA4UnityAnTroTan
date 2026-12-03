using UnityEngine;

namespace Nhan
{

/// <summary>
/// ====================================================================================
/// SCRIPT ĐIỀU KHIỂN DI CHUYỂN NHÂN VẬT (PLAYER CONTROLLER)
/// ====================================================================================
/// Xử lý di chuyển ngang, nhảy, nhảy đôi, chạm tường, và tích hợp bonus tốc chạy
/// từ Skill Tree.
/// ====================================================================================
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Header("=== CÀI ĐẶT DI CHUYỂN ===")]
    [Tooltip("Tốc độ di chuyển hiện tại (đã bao gồm bonus từ Skill Tree)")]
    public float moveSpeed = 8f;
    public float jumpForce = 12f;
    public float doubleJumpForce = 18f;
    public LayerMask groundLayer;

    // ─── SKILL TREE BONUS ──────────────────────────────────────────────
    [Header("=== BONUS TỐC ĐỘ TỪ SKILL TREE ===")]
    [Tooltip("Tốc độ di chuyển gốc (trước khi cộng bonus)")]
    [SerializeField] private float _baseMoveSpeed;

    [Tooltip("% bonus tốc chạy từ Skill Tree (0.05 = +5%)")]
    [SerializeField] private float _moveSpeedPercentBonus = 0f;
    public Transform groundCheck;

    // Physics materials để bật/tắt ma sát khi chạm tường
    private PhysicsMaterial2D noFrictionMat;
    private PhysicsMaterial2D fullFrictionMat;
    private Collider2D playerCollider;

    private Rigidbody2D rb;
    private Animator anim;
    private bool isGrounded;
    public bool IsGrounded => isGrounded;

    // Trạng thái nhảy
    private bool isJumping = false;
    private bool hasDoubleJump = false;

    // Trạng thái chạm tường (cập nhật qua Collision callbacks)
    private bool isTouchingWallLeft  = false;
    private bool isTouchingWallRight = false;

    private readonly ContactPoint2D[] contacts = new ContactPoint2D[16];
    private bool jumpQueued;
    private float moveInput;
    private PlayerCombat combat;

    void Awake()
    {
        rb           = GetComponent<Rigidbody2D>();
        anim         = GetComponent<Animator>();
        combat       = GetComponent<PlayerCombat>();
        playerCollider = GetComponent<Collider2D>();

        // Lưu tốc độ gốc để tính toán bonus Skill Tree sau này
        _baseMoveSpeed = moveSpeed;

        // Tạo 2 Physics Material: không ma sát & có ma sát bình thường
        noFrictionMat            = new PhysicsMaterial2D("NoFriction");
        noFrictionMat.friction   = 0f;
        noFrictionMat.bounciness = 0f;

        fullFrictionMat            = new PhysicsMaterial2D("FullFriction");
        fullFrictionMat.friction   = 0.4f;
        fullFrictionMat.bounciness = 0f;
    }

    // -------------------------------------------------------
    // Collision callbacks — phát hiện tường qua contact normal
    // -------------------------------------------------------
    private void Update()
    {
        if (Time.timeScale <= 0f)
        {
            moveInput = 0f;
            jumpQueued = false;
            return;
        }

        moveInput = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) -
                    (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
        jumpQueued |= Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Space);
        if (moveInput != 0f && (!combat || !combat.IsAttackingMovement()))
        {
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * Mathf.Sign(moveInput);
            transform.localScale = scale;
        }
    }

    private void FixedUpdate()
    {
        Move(moveInput, jumpQueued);
        jumpQueued = false;
    }

    private void Move(float horizontal, bool jump)
    {
        isGrounded = isTouchingWallLeft = isTouchingWallRight = false;

        // 1. Kiểm tra tiếp xúc qua Contact Points của Collider
        int count = playerCollider ? playerCollider.GetContacts(contacts) : 0;
        float feetY = transform.position.y - 0.7f;
        for (int i = 0; i < count; i++)
        {
            var point = contacts[i];
            var surface = point.collider == playerCollider ? point.otherCollider : point.collider;
            if (!surface || (groundLayer.value & (1 << surface.gameObject.layer)) == 0) continue;

            // Nếu tiếp xúc có góc dốc hướng lên thì là mặt đất (không được tính là tường)
            if (point.normal.y > 0.45f)
            {
                isGrounded = true;
            }
            // Chỉ coi là tường khi mặt phẳng thẳng đứng và nằm trên phần thân (không nằm ở đáy bo tròn capsule)
            else if (point.point.y > feetY)
            {
                if (point.normal.x > 0.7f) isTouchingWallLeft = true;
                else if (point.normal.x < -0.7f) isTouchingWallRight = true;
            }
        }

        // 2. Bổ sung kiểm tra bằng GroundCheck để ổn định tuyệt đối khi trượt qua mép gạch tilemap
        if (groundCheck != null)
        {
            Collider2D groundHit = Physics2D.OverlapCircle(groundCheck.position, 0.25f, groundLayer);
            if (groundHit != null && groundHit != playerCollider)
            {
                isGrounded = true;
            }
        }

        Vector2 velocity = rb.linearVelocity;

        // Reset trạng thái nhảy khi đã tiếp đất
        if (isGrounded && velocity.y <= 0.1f)
        {
            isJumping = false;
            hasDoubleJump = false;
        }

        bool locked = combat && combat.IsAttackingMovement();
        bool blocked = (horizontal < 0f && isTouchingWallLeft) || (horizontal > 0f && isTouchingWallRight);
        velocity.x = locked || blocked ? 0f : horizontal * moveSpeed;

        if (jump && !locked)
        {
            if (isGrounded && !isJumping)
            {
                velocity.y = jumpForce;
                isJumping = hasDoubleJump = true;
            }
            else if (isJumping && hasDoubleJump)
            {
                velocity.y = doubleJumpForce;
                hasDoubleJump = false;
            }
        }

        rb.linearVelocity = velocity;

        // Dùng physics material không ma sát khi đang di chuyển để không bị vấp/nảy ở mép gạch; dùng ma sát khi đứng yên để chống trượt dốc
        if (playerCollider)
        {
            var material = (!isGrounded && (isTouchingWallLeft || isTouchingWallRight)) || horizontal != 0f ? noFrictionMat : fullFrictionMat;
            if (playerCollider.sharedMaterial != material) playerCollider.sharedMaterial = material;
        }

        if (anim)
        {
            bool animGrounded = isGrounded && !isJumping;
            anim.SetFloat("speed", Mathf.Abs(velocity.x) > 0.01f ? Mathf.Abs(horizontal) : 0f);
            anim.SetBool("isGrounded", animGrounded);
            // Khi đang chạy trên mặt sàn (animGrounded), triệt tiêu dao động micro yVelocity để không kích hoạt nhầm AnyState Jump
            anim.SetFloat("yVelocity", animGrounded ? 0f : velocity.y);
        }
    }

    internal void InheritMovementFrom(PlayerController previous)
    {
        moveInput = 0f;
        jumpQueued = false;
        isJumping = previous && previous.isJumping;
        hasDoubleJump = previous && previous.hasDoubleJump;
    }

    private void OnDisable()
    {
        moveInput = 0f;
        jumpQueued = false;
    }

    private void OnDestroy()
    {
        Destroy(noFrictionMat);
        Destroy(fullFrictionMat);
    }

    // ═══════════════════════════════════════════════════════════════════
    // SKILL TREE BONUS API — Được gọi từ SkillTreeManager.ApplyAllBonuses()
    // ═══════════════════════════════════════════════════════════════════

    /// <summary>
    /// Cập nhật % bonus tốc độ di chuyển từ Skill Tree.
    /// moveSpeed = baseMoveSpeed * (1 + percentBonus).
    /// Ví dụ: base=8, bonus=0.15 (15%) → moveSpeed = 8 * 1.15 = 9.2
    /// </summary>
    /// <param name="percentBonus">Tổng % bonus (0.05 = +5%, 0.15 = +15%).</param>
    public void SetMoveSpeedBonus(float percentBonus)
    {
        _moveSpeedPercentBonus = percentBonus;
        moveSpeed = _baseMoveSpeed * (1f + _moveSpeedPercentBonus);
        Debug.Log($"[PlayerController] Tốc chạy: {_baseMoveSpeed} * (1 + {_moveSpeedPercentBonus * 100}%) = {moveSpeed}");
    }

    private void OnDrawGizmos()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, 0.2f);
        }
    }
}

} // end namespace Nhan