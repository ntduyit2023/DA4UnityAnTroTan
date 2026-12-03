using UnityEngine;

namespace Ha
{
    /// <summary>
    /// ENCHANTRESS (PHÁP SƯ) AUDIO DATA — Khai báo clip âm thanh riêng cho nhân vật Pháp Sư.
    ///
    /// Đây là partial class của AudioManager — Unity xem đây là 1 class duy nhất.
    /// Khi nhân vật active là Enchantress, các hàm Play chung sẽ tự động dùng clip ở đây.
    ///
    /// Clip kéo thả trong Inspector (section "── Pháp Sư (Enchantress) ──"):
    ///   • enchantress_attackClip       → magic Thường.mp3  (Assets/Sprites/Ha/Audio/Phap Su/)
    ///   • enchantress_skill1Clip       → magic skill1.mp3
    ///   • enchantress_skill2Clip       → magic skill 2.mp3
    ///   • enchantress_hitEnemyClip     → đanh.mp3
    ///   • enchantress_hurtClip         → đau.mp3
    ///   • enchantress_deathClip        → player die.mp3
    ///   • enchantress_jumpClip         → nhay.mp3
    ///   • enchantress_landClip         → dap dat.mp3
    ///   • enchantress_runClip          → chạy.mp3
    ///   • enchantress_pickupHealthClip → nhat mau.mp3
    ///   • enchantress_pickupArmorClip  → nhat giap.mp3
    ///   • enchantress_pickupSwordClip  → nhat kiem.mp3
    /// </summary>
    public partial class AudioManager
    {
        // ══════════════════════════════════════════════════════
        //  PHÁP SƯ (ENCHANTRESS) — KHAI BÁO CLIP
        // ══════════════════════════════════════════════════════

        [Header("── Pháp Sư (Enchantress): Chiến Đấu ────")]
        [Tooltip("Tiếng phép thường — magic Thường.mp3")]
        public AudioClip enchantress_attackClip;

        [Tooltip("Tiếng Skill 1 Phép — magic skill1.mp3")]
        public AudioClip enchantress_skill1Clip;

        [Tooltip("Tiếng Skill 2 Phép — magic skill 2.mp3")]
        public AudioClip enchantress_skill2Clip;

        [Tooltip("Tiếng đánh trúng quái — đanh.mp3")]
        public AudioClip enchantress_hitEnemyClip;

        [Tooltip("Tiếng bị thương — đau.mp3")]
        public AudioClip enchantress_hurtClip;

        [Tooltip("Tiếng chết — player die.mp3")]
        public AudioClip enchantress_deathClip;

        [Header("── Pháp Sư (Enchantress): Di Chuyển ────")]
        [Tooltip("Tiếng nhảy — nhay.mp3")]
        public AudioClip enchantress_jumpClip;

        [Tooltip("Tiếng đáp đất — dap dat.mp3")]
        public AudioClip enchantress_landClip;

        [Tooltip("Tiếng chạy (loop) — chạy.mp3")]
        public AudioClip enchantress_runClip;

        [Header("── Pháp Sư (Enchantress): Nhặt Đồ ──────")]
        [Tooltip("Tiếng nhặt máu — nhat mau.mp3")]
        public AudioClip enchantress_pickupHealthClip;

        [Tooltip("Tiếng nhặt giáp — nhat giap.mp3")]
        public AudioClip enchantress_pickupArmorClip;

        [Tooltip("Tiếng nhặt kiếm — nhat kiem.mp3")]
        public AudioClip enchantress_pickupSwordClip;

        // ══════════════════════════════════════════════════════
        //  HÀM PHÁT ÂM THANH RIÊNG CHO PHÁP SƯ
        //  Được gọi bởi các hàm routing trong PlayerAudioData.cs
        // ══════════════════════════════════════════════════════

        #region Enchantress — Chiến Đấu

        public void PlayEnchantressAttack()        => PlaySFX(enchantress_attackClip);
        public void PlayEnchantressSkill1()        => PlaySFX(enchantress_skill1Clip);
        public void PlayEnchantressSkill2()        => PlaySFX(enchantress_skill2Clip);
        public void PlayEnchantressHitEnemy()      => PlaySFX(enchantress_hitEnemyClip);
        public void PlayEnchantressHurt()          => PlaySFX(enchantress_hurtClip);
        public void PlayEnchantressDeath()         => PlaySFX(enchantress_deathClip);

        #endregion

        #region Enchantress — Di Chuyển

        public void PlayEnchantressJump() => PlaySFX(enchantress_jumpClip);
        public void PlayEnchantressLand() => PlaySFX(enchantress_landClip);

        /// <summary>
        /// Bật tiếng chạy riêng cho Pháp Sư (loop qua runSource).
        /// </summary>
        public void StartEnchantressRunning()
        {
            if (enchantress_runClip != null && !runSource.isPlaying)
            {
                runSource.clip = enchantress_runClip;
                runSource.loop = true;
                runSource.Play();
            }
        }

        #endregion

        #region Enchantress — Nhặt Đồ

        public void PlayEnchantressPickupHealth() => PlaySFX(enchantress_pickupHealthClip);
        public void PlayEnchantressPickupArmor()  => PlaySFX(enchantress_pickupArmorClip);
        public void PlayEnchantressPickupSword()  => PlaySFX(enchantress_pickupSwordClip);

        #endregion
    }
}
