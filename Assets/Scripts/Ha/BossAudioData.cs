using UnityEngine;
using System.Collections.Generic;

namespace Ha
{
    /// <summary>
    /// BOSS AUDIO DATA — Khai báo tất cả clip âm thanh của Boss Cuối.
    ///
    /// Đây là partial class của AudioManager — Unity xem đây là 1 class duy nhất.
    /// Mọi hàm trong file này gọi được qua: AudioManager.Instance.PlayBossXxx()
    ///
    /// Các script gọi:
    ///   • BossSoundController.cs (Ha/) — Controller tự động gắn vào Boss GameObject
    ///
    /// CÁCH GẮN VÀO SCENE:
    ///   1. Chọn GameObject AudioManager → Inspector sẽ hiện section "Boss" bên dưới.
    ///   2. Kéo các AudioClip vào đúng slot.
    ///   3. Gắn BossSoundController.cs vào GameObject Boss và thiết lập Animation Events.
    /// </summary>
    public partial class AudioManager
    {
        // ══════════════════════════════════════════════════════
        //  KHAI BÁO CLIP (kéo thả trong Inspector)
        // ══════════════════════════════════════════════════════

        [Header("── Boss: Thoại (Talk) ─────────────────")]
        [Tooltip("Gắn 3 clip thoại của Boss vào đây — sẽ phát ngẫu nhiên luân phiên")]
        public AudioClip[] bossTalkClips;   // talk1, talk2, talk3

        [Header("── Boss: Skill & Hành Động ────────────")]
        [Tooltip("Âm thanh Boss bắn đạn lửa")]
        public AudioClip bossFireballClip;

        [Tooltip("Âm thanh Boss BẮT ĐẦU dùng skill Spawn — phát khi Boss bắt đầu bốc hơi/teleport")]
        public AudioClip bossSpawnStartClip;

        [Tooltip("Âm thanh Boss XUẤT HIỆN sau khi Teleport xong — phát khi hình Boss lộ diện")]
        public AudioClip bossSpawnClip;

        [Header("── Boss: Nhận Sát Thương & Chết ───────")]
        [Tooltip("Âm thanh Boss bị Player đánh trúng")]
        public AudioClip bossHurtClip;

        [Tooltip("Âm thanh Boss chết")]
        public AudioClip bossDeathClip;

        // ══════════════════════════════════════════════════════
        //  HÀM PHÁT ÂM THANH BOSS
        // ══════════════════════════════════════════════════════

        [Header("── Boss: 3D Audio Source ──────────────")]
        [Tooltip("Không cần kéo — BossSoundController sẽ tự gán AudioSource 3D của nó vào đây khi game bắt đầu.")]
        [HideInInspector] public AudioSource currentBossSource;

        /// <summary>
        /// Hàm nội bộ: Ưu tiên phát qua AudioSource trên người của Boss (dạng 3D).
        /// Nếu không tìm thấy, sẽ phát fallback toàn cục (2D).
        /// </summary>
        private void PlayBossSFX(AudioClip clip)
        {
            if (clip != null)
            {
                if (currentBossSource != null)
                    currentBossSource.PlayOneShot(clip);
                else
                    PlaySFX(clip); // Phát 2D toàn cục nếu lỗi
            }
        }

        #region Boss — Thoại

        /// <summary>
        /// Phát ngẫu nhiên 1 trong các clip thoại của Boss (bossTalkClips).
        /// Gọi từ BossSoundController (tự động theo thời gian) hoặc Animation Event.
        /// </summary>
        public void PlayBossTalk()
        {
            if (bossTalkClips == null || bossTalkClips.Length == 0) return;

            // Lọc các clip không null rồi chọn ngẫu nhiên
            List<AudioClip> valid = new List<AudioClip>();
            foreach (AudioClip c in bossTalkClips)
                if (c != null) valid.Add(c);

            if (valid.Count == 0) return;
            PlayBossSFX(valid[Random.Range(0, valid.Count)]);
        }

        #endregion

        #region Boss — Skill & Hành Động

        /// <summary>
        /// Âm thanh Boss phóng đạn lửa.
        /// Kích hoạt từ: BossCombat.ShootFireball()
        /// </summary>
        public void PlayBossFireball() => PlayBossSFX(bossFireballClip);

        /// <summary>
        /// Âm thanh Boss BẮT ĐẦU dùng skill Spawn (lúc bốc hơi/biến mất).
        /// Kích hoạt từ: BossAI.StartTeleportRoutine()
        /// </summary>
        public void PlayBossSpawnStart() => PlayBossSFX(bossSpawnStartClip);

        /// <summary>
        /// Âm thanh Boss XUẤT HIỆN sau khi Teleport xong (lúc lộ diện).
        /// Kích hoạt từ: BossAI.Event_ShowBoss()
        /// </summary>
        public void PlayBossSpawn() => PlayBossSFX(bossSpawnClip);

        #endregion

        #region Boss — Nhận Sát Thương & Chết

        /// <summary>
        /// Âm thanh Boss bị Player đánh trúng.
        /// Kích hoạt từ: BossHealth.TakeDamage()
        /// </summary>
        public void PlayBossHurt() => PlayBossSFX(bossHurtClip);

        /// <summary>
        /// Âm thanh Boss chết.
        /// Kích hoạt từ: BossHealth.Die()
        /// </summary>
        public void PlayBossDeath() => PlayBossSFX(bossDeathClip);

        #endregion
    }
}
