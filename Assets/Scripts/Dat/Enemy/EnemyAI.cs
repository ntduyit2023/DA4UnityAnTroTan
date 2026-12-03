using UnityEngine;

namespace Dat
{
/// <summary>
/// EnemyAI — Tuần tra A↔B, rượt Player khi vào tầm, tự quay về khi Player thoát.
///
/// ⚠️ GHI CHÚ QUAN TRỌNG:
///   PatrolA và PatrolB có thể là CON của enemy (thường gặp khi setup prefab).
///   Script tự cache lại vị trí WORLD cố định của chúng lúc Start().
///   Sau đó enemy dùng vị trí đó — không bị lệch dù patrol points di chuyển theo enemy.
///
/// CÁCH HOẠT ĐỘNG:
///   1. Start(): Ghi nhớ world position của PointA và PointB (1 lần, không đổi)
///   2. PATROL: Di chuyển A→B→A, so sánh X để đổi điểm (không dùng Y)
///   3. CHASE:  Chỉ rượt khi Player trong tầm VÀ enemy còn trong leash zone cố định
///   4. ATTACK: Đứng lại đánh khi đủ gần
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

    // ── Vị trí world CỐ ĐỊNH được cache lúc Start() ──────────────────────
    // Quan trọng: PatrolA/B có thể là con của enemy → .position thay đổi khi enemy đi.
    // Dùng biến này thay vì pointA.position / pointB.position để giữ cố định.
    private Vector3 fixedPatrolA;
    private Vector3 fixedPatrolB;
    private bool    patrolReady = false;    // true khi đã cache xong

    // Điểm patrol hiện tại (là fixedPatrolA hoặc fixedPatrolB)
    private bool targetIsB = true;          // đang đi về B?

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
        combat = GetComponent<EnemyCombat>();
    }

    void Start()
    {
        // Cache world position 1 lần — giữ nguyên dù patrol points là con của enemy
        if (pointA != null && pointB != null)
        {
            fixedPatrolA = pointA.position;
            fixedPatrolB = pointB.position;
            patrolReady  = true;
            targetIsB    = true;   // bắt đầu đi về B
        }
    }

    void Update()
    {
        if (combat == null) return;

        if (isStunned)
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            anim.SetBool("isMoving", false);
            return;
        }

        if (combat.IsAttacking())
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            anim.SetBool("isMoving", false);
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

        anim.SetBool("isMoving", Mathf.Abs(rb.linearVelocity.x) > 0.1f);
    }

    // ─────────────────────────────────────────────────────────────────────
    //  COMBAT
    // ─────────────────────────────────────────────────────────────────────

    void HandleCombat(float dist)
    {
        if (dist <= combat.attackRange)
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            FaceTarget(player.position);
            if (combat.CanAttack()) combat.Attack();
        }
        else
        {
            MoveTowards(player.position);
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    //  PATROL — dùng fixedPatrolA / fixedPatrolB (không phụ thuộc .position)
    // ─────────────────────────────────────────────────────────────────────

    void Patrol()
    {
        if (!patrolReady)
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            return;
        }

        Vector3 currentGoal = targetIsB ? fixedPatrolB : fixedPatrolA;
        MoveTowards(currentGoal);

        // So sánh chỉ X để tránh Y offset gây không trigger
        if (Mathf.Abs(transform.position.x - currentGoal.x) < waypointThreshold)
            targetIsB = !targetIsB;   // đổi sang điểm kia
    }

    // ─────────────────────────────────────────────────────────────────────
    //  LEASH — dùng vị trí cố định, không bị trôi theo enemy
    // ─────────────────────────────────────────────────────────────────────

    bool IsWithinLeash()
    {
        if (!patrolReady) return true;

        float minX = Mathf.Min(fixedPatrolA.x, fixedPatrolB.x) - leashBuffer;
        float maxX = Mathf.Max(fixedPatrolA.x, fixedPatrolB.x) + leashBuffer;

        return transform.position.x >= minX && transform.position.x <= maxX;
    }

    // ─────────────────────────────────────────────────────────────────────
    //  HELPERS
    // ─────────────────────────────────────────────────────────────────────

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

    // ─────────────────────────────────────────────────────────────────────
    //  DEBUG GIZMOS — vẽ vùng patrol và leash trong Scene View
    // ─────────────────────────────────────────────────────────────────────
    void OnDrawGizmosSelected()
    {
        // Khi chưa Play: dùng .position trực tiếp để preview
        Vector3 a = Application.isPlaying ? fixedPatrolA : (pointA != null ? pointA.position : transform.position);
        Vector3 b = Application.isPlaying ? fixedPatrolB : (pointB != null ? pointB.position : transform.position);

        // Đường patrol (xanh lá)
        Gizmos.color = Color.green;
        Gizmos.DrawLine(a, b);
        Gizmos.DrawSphere(a, 0.15f);
        Gizmos.DrawSphere(b, 0.15f);

        // Leash zone (vàng)
        float minX = Mathf.Min(a.x, b.x) - leashBuffer;
        float maxX = Mathf.Max(a.x, b.x) + leashBuffer;
        float y    = transform.position.y;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(new Vector3(minX, y - 0.4f), new Vector3(minX, y + 0.4f));
        Gizmos.DrawLine(new Vector3(maxX, y - 0.4f), new Vector3(maxX, y + 0.4f));
        Gizmos.DrawLine(new Vector3(minX, y),         new Vector3(maxX, y));

        // Detection range (đỏ)
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
    }
}

} // end namespace Dat