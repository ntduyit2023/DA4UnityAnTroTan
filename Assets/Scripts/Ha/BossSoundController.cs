using UnityEngine;
using System.Collections;

namespace Ha
{
    /// <summary>
    /// Controller âm thanh Boss cuối — gắn vào GameObject Boss.
    ///
    /// 5 loại âm thanh:
    ///   1. Thoại (Talk)        → tự phát ngẫu nhiên giữa bossTalkClips[0..2] theo định kỳ
    ///   2. Bắn đạn lửa         → OnBossFireball()   (gọi từ Animation Event khi phóng Fireball)
    ///   3. Spawn / teleport    → OnBossSpawn()      (gọi từ Animation Event Event_ShowBoss)
    ///   4. Boss bị đánh trúng  → OnBossHurt()       (gọi từ BossHealth.TakeDamage())
    ///   5. Boss chết           → OnBossDeath()      (gọi từ Animation Event trên anim Dead)
    ///
    /// TẤT CẢ clip âm thanh được khai báo tập trung tại AudioManager (Inspector).
    /// Script này CHỈ điều phối thời điểm gọi — không giữ AudioClip nào.
    /// </summary>
    public class BossSoundController : MonoBehaviour
    {
        // ══════════════════════════════════════════════════════
        //  CÀI ĐẶT INSPECTOR
        // ══════════════════════════════════════════════════════

        [Header("=== Thoại Boss (Talk) ===")]
        [Tooltip("Bật để Boss tự phát thoại ngẫu nhiên theo định kỳ")]
        public bool autoTalk = true;

        [Tooltip("Thời gian NGHỈ tối thiểu giữa 2 lần thoại (giây)")]
        public float talkIntervalMin = 6f;

        [Tooltip("Thời gian NGHỈ tối đa giữa 2 lần thoại (giây) — ngẫu nhiên để không bị cứng nhắc")]
        public float talkIntervalMax = 12f;

        [Tooltip("Chờ bao lâu sau khi game bắt đầu mới nói lần đầu")]
        public float firstTalkDelay = 2f;

        // ══════════════════════════════════════════════════════
        //  BIẾN NỘI BỘ & COMPONENT
        // ══════════════════════════════════════════════════════

        private bool isDead = false; // Dừng vòng lặp thoại khi boss chết
        private AudioSource audioSource; // Tự động thêm để làm âm thanh 3D

        // ══════════════════════════════════════════════════════
        //  KHỞI TẠO
        // ══════════════════════════════════════════════════════

        void Awake()
        {
            // Thiết lập AudioSource 3D trực tiếp trên Boss
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();

            // Phạm vi rất rộng vì là Boss (gấp 2-3 lần quái thường)
            audioSource.spatialBlend = 1f;
            audioSource.rolloffMode = AudioRolloffMode.Linear;
            audioSource.minDistance = 15f; // Dưới 15m nghe to nhất
            audioSource.maxDistance = 35f; // Quá 35m mới hết nghe thấy
        }

        void Start()
        {
            if (AudioManager.Instance == null)
            {
                Debug.LogWarning("[BossSoundController] Không tìm thấy AudioManager.Instance! Hãy đảm bảo AudioManager đã có trong scene.");
                return;
            }

            // Gán AudioSource 3D này cho AudioManager để nó mượn nguồn phát
            AudioManager.Instance.currentBossSource = audioSource;

            // Khởi động vòng lặp thoại tự động
            if (autoTalk && AudioManager.Instance.bossTalkClips != null && AudioManager.Instance.bossTalkClips.Length > 0)
                StartCoroutine(TalkLoop());
        }

        // ══════════════════════════════════════════════════════
        //  CÁC HÀM GỌI TỪ ANIMATION EVENTS (hoặc script Dat)
        // ══════════════════════════════════════════════════════

        /// <summary>
        /// [Animation Event] Gọi trên frame Boss phóng Fireball.
        /// Gắn vào animation "boss_cindera_attack" tại frame quả cầu lửa xuất hiện.
        /// </summary>
        public void OnBossFireball()
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayBossFireball();
        }

        /// <summary>
        /// [Animation Event] Gọi trong animation "Spawn" khi Boss lộ diện (Event_ShowBoss).
        /// Phát âm thanh Boss xuất hiện / tụ sét.
        /// Cách thêm: Mở Animator → clip "Spawn" → chọn frame Event_ShowBoss → Add Event → trỏ tới OnBossSpawn()
        /// </summary>
        public void OnBossSpawn()
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayBossSpawn();
        }

        /// <summary>
        /// [Gọi từ BossHealth.TakeDamage()] Phát âm thanh Boss bị đánh trúng.
        /// Thêm dòng này vào BossHealth.TakeDamage():
        ///     GetComponent<Ha.BossSoundController>()?.OnBossHurt();
        /// </summary>
        public void OnBossHurt()
        {
            if (isDead) return;
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayBossHurt();
        }

        /// <summary>
        /// [Animation Event] Gọi ở frame đầu của animation "Dead".
        /// Dừng vòng lặp thoại tự động.
        /// (Âm thanh chết được phát trực tiếp từ BossHealth.Die() → AudioManager.PlayBossDeath())
        /// </summary>
        public void OnBossDeath()
        {
            isDead = true; // Dừng TalkLoop coroutine
        }

        // ══════════════════════════════════════════════════════
        //  VÒNG LẶP THOẠI TỰ ĐỘNG
        // ══════════════════════════════════════════════════════

        /// <summary>
        /// Coroutine: Chờ rồi phát ngẫu nhiên 1 trong bossTalkClips, lặp lại cho đến khi boss chết.
        /// Khoảng cách giữa các lần thoại ngẫu nhiên trong [talkIntervalMin, talkIntervalMax] giây.
        /// </summary>
        IEnumerator TalkLoop()
        {
            // Chờ một chút trước khi nói lần đầu (tránh Boss nói ngay khi scene load)
            yield return new WaitForSeconds(firstTalkDelay + Random.Range(0f, 3f));

            while (!isDead)
            {
                // Phát một clip thoại ngẫu nhiên qua AudioManager
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlayBossTalk();

                // Chờ khoảng nghỉ ngẫu nhiên trước khi nói lần tiếp theo
                float waitTime = Random.Range(talkIntervalMin, talkIntervalMax);
                yield return new WaitForSeconds(waitTime);
            }
        }
    }
}
