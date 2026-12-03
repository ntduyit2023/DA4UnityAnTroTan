using UnityEngine;

namespace Nhan
{
    /// <summary>
    /// Giúp newBoss thực hiện động tác nhảy vút lên không trung khi di chuyển/tuần tra
    /// thay vì chỉ trượt chân trên mặt đất.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class BossJumpMovement : MonoBehaviour
    {
        [Header("=== Cấu Hình Độ Cao Nhảy ===")]
        [Tooltip("Độ cao/lực bật nhảy lên trời (Càng lớn Boss nhảy càng cao, ví dụ: 8 - 14)")]
        public float jumpForce = 9.5f;

        [Tooltip("Thời gian chờ giữa 2 lần nhảy liên tiếp (giây)")]
        public float jumpInterval = 0.9f;

        [Tooltip("Trọng lực giúp Boss rơi xuống đất dứt khoát")]
        public float jumpGravity = 2.5f;

        [Header("=== Kiểm Tra Mặt Đất ===")]
        public LayerMask groundLayer;
        public float groundCheckDistance = 0.4f;
        public float groundCheckOffsetY = -1.2f;

        [Header("=== BGM Range (Nhạc đánh Boss) ===")]
        [Tooltip("Bán kính bắt đầu chuyển sang nhạc nền đánh Boss (giống Map 1)")]
        public float bgmTriggerRange = 40f;

        private Rigidbody2D rb;
        private Animator anim;
        private EnemyAI ai;
        private EnemyCombat combat;
        private EnemyHealth health;
        private float lastJumpTime;
        private bool isGrounded;
        private bool hasEncounteredBossBGM = false;
        private bool hasRestoredNormalBGM = false;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            anim = GetComponent<Animator>();
            ai = GetComponent<EnemyAI>();
            combat = GetComponent<EnemyCombat>();
            health = GetComponent<EnemyHealth>();

            if (rb != null)
            {
                rb.gravityScale = jumpGravity;
            }

            // Mặc định groundLayer gồm Ground (Layer 6) và Default (Layer 0)
            if (groundLayer.value == 0)
            {
                int ground = LayerMask.NameToLayer("Ground");
                int def = LayerMask.NameToLayer("Default");
                int mask = 0;
                if (ground != -1) mask |= (1 << ground);
                if (def != -1) mask |= (1 << def);
                groundLayer = mask;
            }
        }

        void Update()
        {
            UpdateBossBGM();

            if (health != null && health.IsDead) return;

            CheckGround();

            // Nếu Boss đang tấn công thì không nhảy
            if (combat != null && combat.IsAttacking()) return;

            // Kiểm tra xem Boss có đang di chuyển không
            bool isMoving = anim != null && anim.GetBool("isMoving");

            // Khi đang di chuyển, chạm đất và đã qua thời gian hồi nhảy -> BẬT NHẢY CAO
            if (isMoving && isGrounded && Time.time >= lastJumpTime + jumpInterval)
            {
                PerformHighJump();
            }
        }

        private void UpdateBossBGM()
        {
            if (health != null && health.IsDead)
            {
                if (hasEncounteredBossBGM && !hasRestoredNormalBGM)
                {
                    hasRestoredNormalBGM = true;
                    Ha.AudioManager.Instance?.PlayBGM(0);
                }
                return;
            }

            Transform activePlayer = null;
            if (Game.CharacterSystem.CharacterManager.Instance != null &&
                Game.CharacterSystem.CharacterManager.Instance.ActiveCharacterTransform != null)
            {
                activePlayer = Game.CharacterSystem.CharacterManager.Instance.ActiveCharacterTransform;
            }
            else if (ai != null && ai.player != null)
            {
                activePlayer = ai.player;
            }

            if (activePlayer == null) return;

            var ph = activePlayer.GetComponent<PlayerHealth>();
            bool isPlayerAlive = ph == null || !ph.isDead;
            float distanceToPlayer = Vector2.Distance(transform.position, activePlayer.position);

            if (isPlayerAlive && distanceToPlayer <= bgmTriggerRange)
            {
                if (!hasEncounteredBossBGM)
                {
                    hasEncounteredBossBGM = true;
                    hasRestoredNormalBGM = false;
                    Debug.Log($"[BossJumpMovement] Player đã vào tầm đổi nhạc ({bgmTriggerRange}m). Chuyển sang Nhạc Nền Boss (BGM 1)!");
                    Ha.AudioManager.Instance?.PlayBGM(1);
                }
            }
            else if (hasEncounteredBossBGM && (!isPlayerAlive || distanceToPlayer > bgmTriggerRange * 1.5f))
            {
                // Nếu player chết hoặc rời khỏi khu vực boss quá xa -> trả về nhạc nền bình thường
                hasEncounteredBossBGM = false;
                Ha.AudioManager.Instance?.PlayBGM(0);
            }
        }

        public void PerformHighJump()
        {
            lastJumpTime = Time.time;
            
            // Giữ nguyên vận tốc ngang X, tăng vọt vận tốc dọc Y lên cao
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);

            // Phát âm thanh nếu có
            GetComponent<Ha.EnemySoundController>()?.PlayEnemySwingSound();
        }

        private void CheckGround()
        {
            Vector2 checkPos = new Vector2(transform.position.x, transform.position.y + groundCheckOffsetY);
            RaycastHit2D hit = Physics2D.Raycast(checkPos, Vector2.down, groundCheckDistance, groundLayer);
            isGrounded = hit.collider != null && hit.collider.gameObject != gameObject;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = isGrounded ? Color.green : Color.red;
            Vector2 checkPos = new Vector2(transform.position.x, transform.position.y + groundCheckOffsetY);
            Gizmos.DrawLine(checkPos, checkPos + Vector2.down * groundCheckDistance);
        }
    }
}
