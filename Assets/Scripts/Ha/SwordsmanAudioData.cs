using UnityEngine;

namespace Ha
{
    /// <summary>
    /// SWORDSMAN (KIẾM SĨ) AUDIO DATA — Khai báo clip âm thanh riêng cho nhân vật Kiếm Sĩ.
    ///
    /// Đây là partial class của AudioManager — Unity xem đây là 1 class duy nhất.
    /// Khi nhân vật active là Swordsman, các hàm Play chung sẽ tự động dùng clip ở đây.
    ///
    /// Clip kéo thả trong Inspector (section "── Kiếm Sĩ (Swordsman) ──"):
    ///   • swordsman_attackClip     → chem.mp3       (Assets/Sprites/Ha/Audio/Kiem Si/)
    ///   • swordsman_skill1Clip     → Kiếm skill 1.mp3
    ///   • swordsman_skill2Clip     → Kiếm skill 2.mp3
    ///   • swordsman_hitEnemyClip   → đanh.mp3
    ///   • swordsman_hurtClip       → đau.mp3
    ///   • swordsman_deathClip      → player die.mp3
    ///   • swordsman_jumpClip       → nhay.mp3
    ///   • swordsman_landClip       → dap dat.mp3
    ///   • swordsman_runClip        → chạy.mp3
    ///   • swordsman_pickupHealthClip → nhat mau.mp3
    ///   • swordsman_pickupArmorClip  → nhat giap.mp3
    ///   • swordsman_pickupSwordClip  → nhat kiem.mp3
    /// </summary>
    public partial class AudioManager
    {
        // ══════════════════════════════════════════════════════
        //  KIẾM SĨ (SWORDSMAN) — KHAI BÁO CLIP
        // ══════════════════════════════════════════════════════

        [Header("── Kiếm Sĩ (Swordsman): Chiến Đấu ────")]
        [Tooltip("Tiếng chém kiếm thường — chem.mp3")]
        public AudioClip swordsman_attackClip;

        [Tooltip("Tiếng Skill 1 Kiếm — Kiếm skill 1.mp3")]
        public AudioClip swordsman_skill1Clip;

        [Tooltip("Tiếng Skill 2 Kiếm — Kiếm skill 2.mp3")]
        public AudioClip swordsman_skill2Clip;

        [Tooltip("Tiếng đánh trúng quái — đanh.mp3")]
        public AudioClip swordsman_hitEnemyClip;

        [Tooltip("Tiếng bị thương — đau.mp3")]
        public AudioClip swordsman_hurtClip;

        [Tooltip("Tiếng chết — player die.mp3")]
        public AudioClip swordsman_deathClip;

        [Header("── Kiếm Sĩ (Swordsman): Di Chuyển ────")]
        [Tooltip("Tiếng nhảy — nhay.mp3")]
        public AudioClip swordsman_jumpClip;

        [Tooltip("Tiếng đáp đất — dap dat.mp3")]
        public AudioClip swordsman_landClip;

        [Tooltip("Tiếng chạy (loop) — chạy.mp3")]
        public AudioClip swordsman_runClip;

        [Header("── Kiếm Sĩ (Swordsman): Nhặt Đồ ─────")]
        [Tooltip("Tiếng nhặt máu — nhat mau.mp3")]
        public AudioClip swordsman_pickupHealthClip;

        [Tooltip("Tiếng nhặt giáp — nhat giap.mp3")]
        public AudioClip swordsman_pickupArmorClip;

        [Tooltip("Tiếng nhặt kiếm — nhat kiem.mp3")]
        public AudioClip swordsman_pickupSwordClip;

        // ══════════════════════════════════════════════════════
        //  HÀM PHÁT ÂM THANH RIÊNG CHO KIẾM SĨ
        //  Được gọi bởi các hàm routing trong PlayerAudioData.cs
        // ══════════════════════════════════════════════════════

        #region Swordsman — Chiến Đấu

        public void PlaySwordsmanAttack()        => PlaySFX(swordsman_attackClip);
        public void PlaySwordsmanSkill1()        => PlaySFX(swordsman_skill1Clip);
        public void PlaySwordsmanSkill2()        => PlaySFX(swordsman_skill2Clip);
        public void PlaySwordsmanHitEnemy()      => PlaySFX(swordsman_hitEnemyClip);
        public void PlaySwordsmanHurt()          => PlaySFX(swordsman_hurtClip);
        public void PlaySwordsmanDeath()         => PlaySFX(swordsman_deathClip);

        #endregion

        #region Swordsman — Di Chuyển

        public void PlaySwordsmanJump() => PlaySFX(swordsman_jumpClip);
        public void PlaySwordsmanLand() => PlaySFX(swordsman_landClip);

        /// <summary>
        /// Bật tiếng chạy riêng cho Kiếm Sĩ (loop qua runSource).
        /// </summary>
        public void StartSwordsmanRunning()
        {
            if (swordsman_runClip != null && !runSource.isPlaying)
            {
                runSource.clip = swordsman_runClip;
                runSource.loop = true;
                runSource.Play();
            }
        }

        #endregion

        #region Swordsman — Nhặt Đồ

        public void PlaySwordsmanPickupHealth() => PlaySFX(swordsman_pickupHealthClip);
        public void PlaySwordsmanPickupArmor()  => PlaySFX(swordsman_pickupArmorClip);
        public void PlaySwordsmanPickupSword()  => PlaySFX(swordsman_pickupSwordClip);

        #endregion
    }
}
