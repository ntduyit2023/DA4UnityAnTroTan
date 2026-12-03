using UnityEngine;

namespace Nhan
{
/// <summary>
/// EnemyAI — Tuần tra A↔B, rượt Player khi vào tầm, tự quay về khi Player thoát.
///
/// ⚠️ GHI CHÚ QUAN TRỌNG:
///   PatrolA và PatrolB có thể là CON của enemy (thường gặp khi setup prefab).
///   Script tự cache lại vị trí WORLD cố định của chúng lúc Start().
///   Sau đó enemy dùng vị trí đó — không bị lệch dù patrol points di chuyển theo enemy.
/// </summary>
public class EnemyAI : MonoBehaviour
{
    [Header("=== Detection ===")]
    public Transform player;
    public float detectionRange = 5f;

    [Header("=== Patrol ===")]
    public Transform pointA;
    public Transform pointB;
    public float speed = 2f;
    [Tooltip("Khoảng cách X để đổi điểm patrol")]
    public float waypointThreshold = 0.4f;

    [Header("=== Leash (Giới Hạn Vùng Rượt) ===")]
    [Tooltip("Khoảng thêm ra ngoài patrol zone mà enemy được phép rượt Player")]
    public float leashBuffer = 1.5f;

    [Header("=== Edge Detection (Tuỳ chọn) ===")]
    [Tooltip("Không gán = bỏ qua, enemy tuần tra bình thường")]
    public LayerMask groundLayer;
    public float edgeCheckDistance = 0.5f;
    public float edgeCheckOffsetX  = 0.4f;

    // ── Vị trí world CỐ ĐỊNH cache lúc Start() ───────────────────────────
    private Vector3 fixedPatrolA;
    private Vector3 fixedPatrolB;
    private bool    patrolReady = false;
    private bool    targetIsB   = true;

    private Rigidbody2D rb;
    private Animator    anim;
    private EnemyCombat combat;
    private bool isFacingRight = true;

    // ── BIẾN DEBUFF (Thay đổi bởi StatusEffectReceiver) ──
    [HideInInspector] public float speedMultiplier = 1f;
    [HideInInspector] public bool isStunned = false;

    // ─────────────────────────────────────────────────────────────────────
    void Awake()
    {
        rb     = GetComponent<Rigidbody2D>();
        anim   = GetComponent<Animator>();
        if (anim == null) anim = GetComponentInChildren<Animator>();
        combat = GetComponent<EnemyCombat>();
    }

    void Start()
    {
        if (pointA != null && pointB != null)
        {
            fixedPatrolA = pointA.position;
            fixedPatrolB = pointB.position;
            patrolReady  = true;
            targetIsB    = true;
        }

        // Nếu chưa gán player thủ công trong Inspector,
        // tự lấy nhân vật đang active từ CharacterManager
        if (player == null && Game.CharacterSystem.CharacterManager.Instance != null)
            player = Game.CharacterSystem.CharacterManager.Instance.ActiveCharacterTransform;
    }

    void OnEnable()
    {
        // Đăng ký lắng nghe event đổi nhân vật — tự cập nhật target
        Game.CharacterSystem.CharacterManager.OnCharacterSwitched += OnCharacterSwitched;
    }

    void OnDisable()
    {
        Game.CharacterSystem.CharacterManager.OnCharacterSwitched -= OnCharacterSwitched;
    }

    // Gọi tự động khi người chơi đổi nhân vật — cập nhật target ngay lập tức
    private void OnCharacterSwitched(Game.CharacterSystem.CharacterSlot newSlot)
    {
        if (newSlot != null)
            player = newSlot.Transform;
    }

    void Update()
    {
        if (combat == null) return;

        if (isStunned)
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            if (anim != null) anim.SetBool("isMoving", false);
            return;
        }

        if (combat.IsAttacking())
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            if (anim != null) anim.SetBool("isMoving", false);
            return;
        }

        bool isPlayerAlive = player != null && player.CompareTag("Player");
        float distToPlayer = isPlayerAlive
            ? Vector2.Distance(transform.position, player.position)
            : float.MaxValue;

        bool canChase = isPlayerAlive
                     && distToPlayer <= detectionRange
                     && IsWithinLeash();

        if (canChase)
            HandleCombat(distToPlayer);
        else
            Patrol();

        if (anim != null) anim.SetBool("isMoving", Mathf.Abs(rb.linearVelocity.x) > 0.1f);
    }

    // ─────────────────────────────────────────────────────────────────────

    private bool IsPlayerInAttackRange(float distToPlayer)
    {
        if (combat == null || player == null) return false;

        // 1. Khoảng cách Euclidean thông thường
        if (distToPlayer <= combat.attackRange)
            return true;

        // 2. Khoảng cách ngang (dx) và dọc (dy) trong game 2D platformer:
        // Xử lý chênh lệch điểm neo (pivot Y) giữa Player (ngang hông) và Enemy (dưới chân)
        float dx = Mathf.Abs(player.position.x - transform.position.x);
        float dy = Mathf.Abs(player.position.y - transform.position.y);
        if (dx <= combat.attackRange && dy <= 2.2f)
            return true;

        // 3. Khoảng cách từ AttackPoint tới mép Collider gần nhất của Player
        if (combat.attackPoint != null)
        {
            var playerCol = player.GetComponent<Collider2D>();
            if (playerCol != null)
            {
                float distFromAttackPoint = Vector2.Distance(combat.attackPoint.position, playerCol.ClosestPoint(combat.attackPoint.position));
                if (distFromAttackPoint <= combat.attackRange)
                    return true;
            }
        }

        return false;
    }

    void HandleCombat(float dist)
    {
        if (IsPlayerInAttackRange(dist))
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            FaceTarget(player.position);
            if (combat.CanAttack()) combat.Attack();
        }
        else
        {
            if (GroundCheckEnabled() && !IsGroundAhead())
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            else
                MoveTowards(player.position);
        }
    }

    void Patrol()
    {
        if (!patrolReady)
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            return;
        }

        if (GroundCheckEnabled() && !IsGroundAhead())
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            targetIsB = !targetIsB;
            return;
        }

        Vector3 goal = targetIsB ? fixedPatrolB : fixedPatrolA;
        MoveTowards(goal);

        if (Mathf.Abs(transform.position.x - goal.x) < waypointThreshold)
            targetIsB = !targetIsB;
    }

    bool IsWithinLeash()
    {
        if (!patrolReady) return true;
        float minX = Mathf.Min(fixedPatrolA.x, fixedPatrolB.x) - leashBuffer;
        float maxX = Mathf.Max(fixedPatrolA.x, fixedPatrolB.x) + leashBuffer;
        return transform.position.x >= minX && transform.position.x <= maxX;
    }

    bool GroundCheckEnabled() => groundLayer.value != 0;

    bool IsGroundAhead()
    {
        float dir = isFacingRight ? 1f : -1f;
        Vector2 checkPos = new Vector2(
            transform.position.x + dir * edgeCheckOffsetX,
            transform.position.y);
        RaycastHit2D hit = Physics2D.Raycast(checkPos, Vector2.down, edgeCheckDistance, groundLayer);
        Debug.DrawRay(checkPos, Vector2.down * edgeCheckDistance,
            hit.collider != null ? Color.green : Color.red);
        return hit.collider != null;
    }

    void MoveTowards(Vector3 target)
    {
        float dirX = target.x - transform.position.x;
        rb.linearVelocity = new Vector2(Mathf.Sign(dirX) * speed * speedMultiplier, rb.linearVelocity.y);
        FaceTarget(target);
    }

    void FaceTarget(Vector3 target)
    {
        float dirX = target.x - transform.position.x;
        if      (dirX >  0.1f && !isFacingRight) Flip();
        else if (dirX < -0.1f &&  isFacingRight) Flip();
    }

    void Flip()
    {
        isFacingRight = !isFacingRight;
        transform.localScale = new Vector3(
            -transform.localScale.x,
             transform.localScale.y,
             transform.localScale.z);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 a = Application.isPlaying ? fixedPatrolA : (pointA != null ? pointA.position : transform.position);
        Vector3 b = Application.isPlaying ? fixedPatrolB : (pointB != null ? pointB.position : transform.position);

        Gizmos.color = Color.green;
        Gizmos.DrawLine(a, b);
        Gizmos.DrawSphere(a, 0.15f);
        Gizmos.DrawSphere(b, 0.15f);

        float minX = Mathf.Min(a.x, b.x) - leashBuffer;
        float maxX = Mathf.Max(a.x, b.x) + leashBuffer;
        float y    = transform.position.y;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(new Vector3(minX, y - 0.4f), new Vector3(minX, y + 0.4f));
        Gizmos.DrawLine(new Vector3(maxX, y - 0.4f), new Vector3(maxX, y + 0.4f));
        Gizmos.DrawLine(new Vector3(minX, y),         new Vector3(maxX, y));

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
    }
}

} // end namespace Nhan