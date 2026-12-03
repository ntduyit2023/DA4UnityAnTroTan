using UnityEngine;

namespace Ha
{
    /// <summary>
    /// ARCHER (CUNG THỦ) AUDIO DATA — Khai báo clip âm thanh riêng cho nhân vật Cung Thủ.
    ///
    /// Đây là partial class của AudioManager — Unity xem đây là 1 class duy nhất.
    /// Khi nhân vật active là Archer, các hàm Play chung sẽ tự động dùng clip ở đây.
    ///
    /// Clip kéo thả trong Inspector (section "── Cung Thủ (Archer) ──"):
    ///   • archer_attackClip       → Cung _Thường.mp3    (Assets/Sprites/Ha/Audio/Cung Thu/)
    ///   • archer_skill1Clip       → Cung skill 1.mp3
    ///   • archer_skill2Clip       → cung Skill 2.mp3
    ///   • archer_hitEnemyClip     → đanh.mp3
    ///   • archer_hurtClip         → đau.mp3
    ///   • archer_deathClip        → player die.mp3
    ///   • archer_jumpClip         → nhay.mp3
    ///   • archer_landClip         → dap dat.mp3
    ///   • archer_runClip          → chạy.mp3
    ///   • archer_pickupHealthClip → nhat mau.mp3
    ///   • archer_pickupArmorClip  → nhat giap.mp3
    ///   • archer_pickupSwordClip  → nhat kiem.mp3
    /// </summary>
    public partial class AudioManager
    {
        // ══════════════════════════════════════════════════════
        //  CUNG THỦ (ARCHER) — KHAI BÁO CLIP
        // ══════════════════════════════════════════════════════

        [Header("── Cung Thủ (Archer): Chiến Đấu ──────")]
        [Tooltip("Tiếng bắn cung thường — Cung _Thường.mp3")]
        public AudioClip archer_attackClip;

        [Tooltip("Tiếng Skill 1 Cung — Cung skill 1.mp3")]
        public AudioClip archer_skill1Clip;

        [Tooltip("Tiếng Skill 2 Cung — cung Skill 2.mp3")]
        public AudioClip archer_skill2Clip;

        [Tooltip("Tiếng đánh trúng quái — đanh.mp3")]
        public AudioClip archer_hitEnemyClip;

        [Tooltip("Tiếng bị thương — đau.mp3")]
        public AudioClip archer_hurtClip;

        [Tooltip("Tiếng chết — player die.mp3")]
        public AudioClip archer_deathClip;

        [Header("── Cung Thủ (Archer): Di Chuyển ──────")]
        [Tooltip("Tiếng nhảy — nhay.mp3")]
        public AudioClip archer_jumpClip;

        [Tooltip("Tiếng đáp đất — dap dat.mp3")]
        public AudioClip archer_landClip;

        [Tooltip("Tiếng chạy (loop) — chạy.mp3")]
        public AudioClip archer_runClip;

        [Header("── Cung Thủ (Archer): Nhặt Đồ ────────")]
        [Tooltip("Tiếng nhặt máu — nhat mau.mp3")]
        public AudioClip archer_pickupHealthClip;

        [Tooltip("Tiếng nhặt giáp — nhat giap.mp3")]
        public AudioClip archer_pickupArmorClip;

        [Tooltip("Tiếng nhặt kiếm — nhat kiem.mp3")]
        public AudioClip archer_pickupSwordClip;

        // ══════════════════════════════════════════════════════
        //  HÀM PHÁT ÂM THANH RIÊNG CHO CUNG THỦ
        //  Được gọi bởi các hàm routing trong PlayerAudioData.cs
        // ══════════════════════════════════════════════════════

        #region Archer — Chiến Đấu

        public void PlayArcherAttack()        => PlaySFX(archer_attackClip);
        public void PlayArcherSkill1()        => PlaySFX(archer_skill1Clip);
        public void PlayArcherSkill2()        => PlaySFX(archer_skill2Clip);
        public void PlayArcherHitEnemy()      => PlaySFX(archer_hitEnemyClip);
        public void PlayArcherHurt()          => PlaySFX(archer_hurtClip);
        public void PlayArcherDeath()         => PlaySFX(archer_deathClip);

        #endregion

        #region Archer — Di Chuyển

        public void PlayArcherJump() => PlaySFX(archer_jumpClip);
        public void PlayArcherLand() => PlaySFX(archer_landClip);

        /// <summary>
        /// Bật tiếng chạy riêng cho Cung Thủ (loop qua runSource).
        /// </summary>
        public void StartArcherRunning()
        {
            if (archer_runClip != null && !runSource.isPlaying)
            {
                runSource.clip = archer_runClip;
                runSource.loop = true;
                runSource.Play();
            }
        }

        #endregion

        #region Archer — Nhặt Đồ

        public void PlayArcherPickupHealth() => PlaySFX(archer_pickupHealthClip);
        public void PlayArcherPickupArmor()  => PlaySFX(archer_pickupArmorClip);
        public void PlayArcherPickupSword()  => PlaySFX(archer_pickupSwordClip);

        #endregion
    }
}
