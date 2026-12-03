using UnityEngine;
using System.Collections; // Cần cho Coroutine

namespace Ha
{
    /// <summary>
    /// Âm thanh quái vật — gắn vào Prefab "Skeleton Enemy" (hoặc bất kỳ quái nào).
    /// 
    /// 4 âm thanh:
    ///   1. Gầm gừ        → OnEnemyGrowl()        (Animation Event)
    ///   2. Vung không trúng → OnEnemyAttackCheck() (Animation Event — tự kiểm tra)
    ///   3. Chết          → OnEnemyDeath()         (Animation Event)
    ///   [Đánh trúng Player: PlayerAudioController tự phát tiếng đau — không cần làm gì thêm]
    /// 
    /// LOGIC ĐÃ XỬ LÝ:
    ///   Khi Animation Event OnEnemyAttackCheck() được gọi:
    ///     - Nếu Player KHÔNG trong tầm  → phát tiếng VUNG (không trúng)
    ///     - Nếu Player CÓ trong tầm     → im lặng (player hurt sound tự phát qua HP tracking)
    /// </summary>
    public class EnemySoundController : MonoBehaviour
    {
        [Header("=== Nguồn Phát Âm Thanh ===")]
        [Tooltip("AudioSource gắn trên chính GameObject quái này — Add Component AudioSource vào quái rồi kéo vào đây")]
        public AudioSource audioSource;

        [Header("=== Cài Đặt Tiếng Gầm Tự Động ===")]
        [Tooltip("Bật để quái tự gầm gừ định kỳ")]
        public bool autoGrowl = true;

        [Tooltip("Thời gian NGHỈ tối thiểu giữa 2 lần gầm (giây)")]
        public float growlIntervalMin = 4f;

        [Tooltip("Thời gian NGHỈ tối đa giữa 2 lần gầm (giây) — ngẫu nhiên trong khoảng này để nhiều quái không gầm đồng loạt")]
        public float growlIntervalMax = 7f;

        [Tooltip("Chờ bao lâu sau khi game bắt đầu mới gầm lần đầu (tránh nhiều quái gầm cùng lúc khi vào scene)")]
        public float firstGrowlDelay = 1f;

        [Header("=== 4 Âm Thanh Quái ===")]
        [Tooltip("Tiếng quái GẦM GỪ — tự phát định kỳ, không cần Animation Event")]
        public AudioClip growlClip;

        [Tooltip("Tiếng quái VUNG VŨ KHÍ KHÔNG TRÚNG — tự phát khi đánh hụt")]
        public AudioClip attackMissClip;

        [Tooltip("Tiếng quái CHẾT — gọi từ Animation Event của animation Death")]
        public AudioClip deathClip;

        [Header("=== Tham Chiếu Để Kiểm Tra Tầm Đánh ===")]
        [Tooltip("Kéo thả Transform 'attackPoint' (con của quái) vào đây — khớp với EnemyCombat")]
        public Transform attackPoint;

        [Tooltip("Bán kính tầm đánh — khớp với attackRange trong EnemyCombat")]
        public float attackRange = 0.6f;

        [Tooltip("Layer của Player — khớp với playerLayer trong EnemyCombat")]
        public LayerMask playerLayer;

        // --- Biến nội bộ ---
        private bool isDead = false;  // Dùng để dừng vòng lặp gầm khi quái chết

        // ══════════════════════════════════════════════════════
        //  CÁC HÀM GỌI TỪ ANIMATION EVENTS
        // ══════════════════════════════════════════════════════

        /// <summary>
        /// Gọi thủ công 1 lần tiếng gầm (tùy chọn, nếu không dùng autoGrowl).
        /// </summary>
        public void OnEnemyGrowl()
        {
            PlaySound(growlClip);
        }

        /// <summary>
        /// Phát âm thanh vung vũ khí của quái.
        /// Kích hoạt trực tiếp từ EnemyCombat.Attack() để khỏi cần Animation Event.
        /// </summary>
        public void PlayEnemySwingSound()
        {
            PlaySound(attackMissClip);
        }

        /// <summary>
        /// Gọi từ Animation Event ở frame KIẾM/VŨ KHÍ CHẠM ĐÍCH trong animation Attack.
        /// 
        /// LOGIC:
        ///   - Kiểm tra có Player trong tầm đánh không
        ///   - KHÔNG trúng → phát tiếng vung hụt (attackMissClip)
        ///   - CÓ trúng    → im lặng (PlayerAudioController tự phát tiếng đau của Player qua HP tracking)
        /// </summary>
        public void OnEnemyAttackCheck()
        {
            if (attackPoint == null) return;

            // Kiểm tra xem có Player trong vùng tầm đánh không
            Collider2D hit = Physics2D.OverlapCircle(attackPoint.position, attackRange, playerLayer);

            if (hit == null)
            {
                // Đánh HỤT → phát tiếng vung vũ khí vào không khí
                PlaySound(attackMissClip);
            }
            // Đánh TRÚNG → không cần làm gì
            // PlayerAudioController.HandleHurtSound() sẽ tự phát tiếng đau khi phát hiện HP giảm
        }

        /// <summary>
        /// Gọi từ Animation Event ở frame đầu của animation Death.
        /// Phát tiếng quái chết.
        /// </summary>
        public void OnEnemyDeath()
        {
            isDead = true;          // Dừng vòng lặp GrowlLoop
            PlaySound(deathClip);
        }

        // ══════════════════════════════════════════════════════
        //  HÀM NỘI BỘ
        // ══════════════════════════════════════════════════════

        void Awake()
        {
            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();

            if (audioSource == null)
            {
                Debug.LogWarning($"[EnemySoundController] {gameObject.name}: Thiếu AudioSource! Đang tự động thêm...");
                audioSource = gameObject.AddComponent<AudioSource>();
            }

            // --- THIẾT LẬP ÂM THANH 3D ---
            // Đảm bảo âm thanh phát ra có tính chất không gian (lại gần mới nghe thấy)
            audioSource.spatialBlend = 1f; // 100% 3D
            audioSource.rolloffMode = AudioRolloffMode.Linear; // Giảm âm thanh tuyến tính theo khoảng cách
            audioSource.minDistance = 5f;  // Dưới 5 khoảng cách: nghe âm lượng tối đa
            audioSource.maxDistance = 15f; // Ngoài 15 khoảng cách: sẽ không còn nghe thấy gì
        }

        void Start()
        {
            // Khởi động vòng lặp gầm tự động nếu bật
            if (autoGrowl && growlClip != null)
                StartCoroutine(GrowlLoop());
        }

        /// <summary>
        /// Coroutine: chờ rồi gầm, lặp lại mãi cho đến khi quái chết.
        /// Khoảng cách giữa các lần gầm là ngẫu nhiên trong [growlIntervalMin, growlIntervalMax]
        /// để nhiều quái không gầm đồng loạt gây cảm giác cứng nhắc.
        /// </summary>
        IEnumerator GrowlLoop()
        {
            // Chờ một chút trước khi gầm lần đầu (tránh nhiều quái gầm cùng lúc khi vào scene)
            yield return new WaitForSeconds(firstGrowlDelay + Random.Range(0f, 2f));

            while (!isDead)
            {
                // Phát tiếng gầm
                PlaySound(growlClip);

                // Chờ: đợi hết tiếng gầm (clip length) + khoảng nghỉ ngẫu nhiên
                float waitTime = growlClip.length
                               + Random.Range(growlIntervalMin, growlIntervalMax);
                yield return new WaitForSeconds(waitTime);
            }
        }

        void PlaySound(AudioClip clip)
        {
            if (clip == null || audioSource == null) return;
            audioSource.PlayOneShot(clip);
        }

        // Vẽ vòng hitbox để dễ canh chỉnh trong Scene view
        private void OnDrawGizmosSelected()
        {
            if (attackPoint == null) return;
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(attackPoint.position, attackRange);
        }
    }
}
