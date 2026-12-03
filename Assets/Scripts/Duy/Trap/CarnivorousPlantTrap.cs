using UnityEngine;
using System.Collections;

namespace Nhan
{
    /// <summary>
    /// ═══════════════════════════════════════════════════════════════════════
    /// BỤI CÂY ĂN THỊT (CARNIVOROUS PLANT TRAP)
    /// ═══════════════════════════════════════════════════════════════════════
    /// Quy tắc hoạt động:
    /// 1. ĐỨNG YÊN HOÀN TOÀN: Khi người chơi ở ngoài tầm, cây đứng im bất động 
    ///    100% (không nhúc nhích, không thở, không xoay), đóng vai trò bụi cây ngụy trang.
    /// 2. KHI VÀO TẦM: Ngay khi người chơi di chuyển vào tầm (attackRange),
    ///    cây lập tức xoay mặt theo người chơi và táp một cú dứt khoát.
    /// 3. CHU KỲ TÁP CHẬM: Táp xong, cây thu người về và lại ĐỨNG YÊN trong 
    ///    thời gian hồi chiêu (attackCooldown ~3.5s - 4.0s).
    /// 4. ĐẢM BẢO GÂY SÁT THƯƠNG: Tự động sửa LayerMask + Fallback quét PlayerHealth.
    /// ═══════════════════════════════════════════════════════════════════════
    /// </summary>
    public class CarnivorousPlantTrap : MonoBehaviour
    {
        // ─── THÔNG SỐ SÁT THƯƠNG ──────────────────────────────────────────
        [Header("=== SÁT THƯƠNG ===")]
        [Tooltip("Lượng sát thương gây ra mỗi lần táp")]
        public int damage = 20;

        [Tooltip("Lực đẩy lùi người chơi khi bị cắn")]
        public float knockbackForce = 5f;

        // ─── THÔNG SỐ PHẠM VI ─────────────────────────────────────────────
        [Header("=== PHẠM VI HOẠT ĐỘNG ===")]
        [Tooltip("Tầm của cây: Cây đứng im cho đến khi người chơi di chuyển vào tầm này mới bắt đầu xoay mặt và táp")]
        public float attackRange = 2.2f;

        [Tooltip("Offset tâm vùng phát hiện so với gốc cây")]
        public Vector2 centerOffset = Vector2.zero;

        // ─── THÔNG SỐ THỜI GIAN ───────────────────────────────────────────
        [Header("=== THỜI GIAN ===")]
        [Tooltip("Thời gian báo hiệu vươn cổ trước khi táp xuống (giây) - telegraph window cho người chơi né")]
        public float telegraphDuration = 0.35f;

        [Tooltip("Thời gian hồi chiêu giữa các lần táp (giây) - chu kỳ táp chậm")]
        public float attackCooldown = 3.5f;

        // ─── HƯỚNG CÂY ────────────────────────────────────────────────────
        [Header("=== HƯỚNG CÂY ===")]
        [Tooltip("Tự động xoay mặt theo hướng người chơi khi vào tầm?")]
        public bool autoFacePlayer = true;

        [Tooltip("Cây đang quay sang phải? (false = quay trái)")]
        public bool isFacingRight = true;

        // ─── LAYER LỌC ────────────────────────────────────────────────────
        [Header("=== LAYER ===")]
        [Tooltip("Layer của người chơi (nếu để 0/Nothing sẽ tự động sửa thành Layer Player)")]
        public LayerMask playerLayer;

        // ─── TRẠNG THÁI NỘI BỘ ────────────────────────────────────────────
        private enum PlantState { Idle, Telegraphing, Attacking, Cooldown }
        private PlantState currentState = PlantState.Idle;

        private float cooldownTimer = 0f;
        private Animator anim;
        private SpriteRenderer spriteRenderer;

        private static readonly int ANIM_ATTACK = Animator.StringToHash("attack");
        private static readonly int ANIM_IS_IDLE = Animator.StringToHash("isIdle");

        // ═══════════════════════════════════════════════════════════════════
        // KHỞI TẠO
        // ═══════════════════════════════════════════════════════════════════

        void Awake()
        {
            anim = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();

            // Tự động sửa layer nếu chưa gán hoặc bị set thành Nothing (0)
            if (playerLayer.value == 0)
            {
                playerLayer = LayerMask.GetMask("Player");
                if (playerLayer.value == 0)
                {
                    playerLayer = 1 << 8; // Layer 8 chuẩn của Player
                }
            }
        }

        void Start()
        {
            ApplyFacingDirection();
            FreezeToRestingPose();
        }

        /// <summary>
        /// Đưa cây về tư thế đứng yên hoàn toàn (dừng animation ở frame ngậm miệng).
        /// </summary>
        private void FreezeToRestingPose()
        {
            if (anim != null)
            {
                anim.Play("Idle", 0, 0f);
                anim.speed = 0f; // Đứng yên 100%, không nhúc nhích
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // VÒNG LẶP CHÍNH
        // ═══════════════════════════════════════════════════════════════════

        void Update()
        {
            // Kiểm tra xem người chơi có bước vào tầm của cây không
            PlayerHealth targetPlayer = FindPlayerInRange(out Transform targetTransform, out float distance);

            switch (currentState)
            {
                case PlantState.Idle:
                    if (targetPlayer != null && distance <= attackRange)
                    {
                        // Người chơi đã bước vào tầm của nó -> Thức giấc, xoay mặt và táp!
                        StartCoroutine(AttackSequence(targetPlayer, targetTransform));
                    }
                    else
                    {
                        // Ngoài tầm -> Đảm bảo cây đứng yên hoàn toàn
                        if (anim != null && anim.speed > 0f)
                        {
                            FreezeToRestingPose();
                        }
                    }
                    break;

                case PlantState.Cooldown:
                    cooldownTimer -= Time.deltaTime;

                    // Trong lúc hồi chiêu, nếu người chơi vẫn ở trong tầm thì có thể xoay mặt theo
                    if (autoFacePlayer && targetTransform != null && distance <= attackRange)
                    {
                        FacePlayer(targetTransform.position.x);
                    }

                    if (cooldownTimer <= 0f)
                    {
                        currentState = PlantState.Idle;
                    }
                    break;

                default:
                    break;
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // DÒ TÌM NGƯỜI CHƠI TRONG TẦM CỦA CÂY
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Tìm người chơi còn sống trong phạm vi attackRange.
        /// </summary>
        private PlayerHealth FindPlayerInRange(out Transform targetTransform, out float distance)
        {
            targetTransform = null;
            distance = float.MaxValue;
            Vector2 center = (Vector2)transform.position + centerOffset;

            // 1. Quét qua Physics2D.OverlapCircle trong tầm attackRange
            if (playerLayer.value != 0)
            {
                Collider2D hit = Physics2D.OverlapCircle(center, attackRange, playerLayer);
                if (hit != null)
                {
                    PlayerHealth hp = hit.GetComponent<PlayerHealth>() ?? hit.GetComponentInParent<PlayerHealth>();
                    if (hp != null && !hp.isDead && hp.gameObject.activeInHierarchy)
                    {
                        targetTransform = hp.transform;
                        distance = Vector2.Distance(center, hp.transform.position);
                        return hp;
                    }
                }
            }

            // 2. Dự phòng: Quét trực tiếp các PlayerHealth active trong Scene
            PlayerHealth[] allPlayers = Object.FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None);
            PlayerHealth closest = null;
            float minD = float.MaxValue;

            foreach (var p in allPlayers)
            {
                if (p == null || p.isDead || !p.gameObject.activeInHierarchy) continue;

                float d = Vector2.Distance(center, p.transform.position);
                if (d <= attackRange && d < minD)
                {
                    minD = d;
                    closest = p;
                }
            }

            if (closest != null)
            {
                targetTransform = closest.transform;
                distance = minD;
                return closest;
            }

            return null;
        }

        // ═══════════════════════════════════════════════════════════════════
        // XOAY MẶT THEO NGƯỜI CHƠI
        // ═══════════════════════════════════════════════════════════════════

        private void FacePlayer(float playerX)
        {
            float diffX = playerX - transform.position.x;
            if (Mathf.Abs(diffX) > 0.15f)
            {
                bool shouldFaceRight = diffX > 0f;
                if (isFacingRight != shouldFaceRight)
                {
                    isFacingRight = shouldFaceRight;
                    ApplyFacingDirection();
                }
            }
        }

        private void ApplyFacingDirection()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = !isFacingRight;
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // CHUỖI TẤN CÔNG: XOAY HƯỚNG → TELEGRAPH → SNAP BITE → NGHỈ ĐỨNG YÊN
        // ═══════════════════════════════════════════════════════════════════

        private IEnumerator AttackSequence(PlayerHealth playerHP, Transform playerTransform)
        {
            // ── BƯỚC 1: BẬT HOẠT ẢNH & XOAY THEO NGƯỜI CHƠI ───────────
            currentState = PlantState.Telegraphing;

            if (autoFacePlayer && playerTransform != null)
            {
                FacePlayer(playerTransform.position.x);
            }

            if (anim != null)
            {
                anim.speed = 1f; // Bật hoạt ảnh chạy
                anim.SetBool(ANIM_IS_IDLE, false);
                anim.SetTrigger(ANIM_ATTACK);
            }

            yield return new WaitForSeconds(telegraphDuration);

            // ── BƯỚC 2: TÁP XUỐNG & GÂY SÁT THƯƠNG ─────────────────────
            currentState = PlantState.Attacking;

            if (playerHP != null && !playerHP.isDead && playerTransform != null)
            {
                Vector2 center = (Vector2)transform.position + centerOffset;
                float dist = Vector2.Distance(center, playerTransform.position);

                // Kiểm tra hướng: cây táp về phía trước mặt (hướng đang quay), không thể cắn trúng người ở sau lưng
                float forwardOffset = (playerTransform.position.x - center.x) * (isFacingRight ? 1f : -1f);
                bool isInFront = forwardOffset >= -0.3f;

                // Kiểm tra tầm cắn chuẩn xác: người chơi chỉ cần lùi ra ngoài attackRange là né thành công 100%
                bool isInRange = dist <= attackRange;

                if (isInRange && isInFront)
                {
                    playerHP.TakeDamage(damage);
                    Debug.Log($"[CarnivorousPlant] 🌿 Cây táp trúng! Gây {damage} sát thương (Khoảng cách: {dist:F2}m)");

                    ApplyKnockback(playerTransform);
                }
                else
                {
                    Debug.Log($"[CarnivorousPlant] ✅ Người chơi đã né đòn táp thành công! (Khoảng cách: {dist:F2}m, Tầm: {attackRange:F2}m, Phía trước: {isInFront})");
                }
            }

            // Đợi animation táp thu cổ về vị trí cũ
            yield return new WaitForSeconds(0.45f);

            // ── BƯỚC 3: HỒI CHIÊU CHẬM RÃI & ĐỨNG YÊN HOÀN TOÀN ────────
            currentState = PlantState.Cooldown;
            cooldownTimer = attackCooldown;

            // Đưa về tư thế đứng yên tĩnh lặng trong lúc hồi chiêu
            FreezeToRestingPose();

            Debug.Log($"[CarnivorousPlant] Cây đứng yên hồi chiêu trong {attackCooldown}s...");
        }

        // ═══════════════════════════════════════════════════════════════════
        // ĐẨY LÙI NGƯỜI CHƠI (KNOCKBACK)
        // ═══════════════════════════════════════════════════════════════════

        private void ApplyKnockback(Transform playerTransform)
        {
            if (knockbackForce <= 0f || playerTransform == null) return;

            Rigidbody2D playerRb = playerTransform.GetComponent<Rigidbody2D>() ?? playerTransform.GetComponentInParent<Rigidbody2D>();
            if (playerRb != null)
            {
                Vector2 dir = ((Vector2)playerTransform.position - (Vector2)transform.position).normalized;

                if (Mathf.Abs(dir.x) < 0.15f)
                {
                    dir.x = isFacingRight ? 1f : -1f;
                }

                dir.y = 0.4f;
                dir = dir.normalized;

                playerRb.linearVelocity = Vector2.zero;
                playerRb.AddForce(dir * knockbackForce, ForceMode2D.Impulse);
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // GIZMOS TRỰC QUAN TRONG SCENE VIEW
        // ═══════════════════════════════════════════════════════════════════

        private void OnDrawGizmosSelected()
        {
            Vector2 center = (Vector2)transform.position + centerOffset;

            // Vòng tròn tầm cắn chuẩn xác của cây (Đỏ)
            Gizmos.color = new Color(1f, 0f, 0f, 0.6f);
            Gizmos.DrawWireSphere(center, attackRange);
            Gizmos.color = new Color(1f, 0f, 0f, 0.08f);
            Gizmos.DrawSphere(center, attackRange);

            // Tia vàng chỉ hướng cắn phía trước
            Vector2 forwardDir = (isFacingRight ? Vector2.right : Vector2.left);
            Gizmos.color = new Color(1f, 0.9f, 0f, 0.8f);
            Gizmos.DrawLine(center, center + forwardDir * attackRange);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 0.8f, 0.2f, 0.6f);
            Gizmos.DrawSphere(transform.position, 0.12f);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (spriteRenderer == null)
                spriteRenderer = GetComponent<SpriteRenderer>();

            ApplyFacingDirection();
        }
#endif
    }
}
