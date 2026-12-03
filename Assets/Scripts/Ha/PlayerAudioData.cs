using UnityEngine;
using Nhan;

namespace Ha
{
    /// <summary>
    /// PLAYER AUDIO DATA — Routing âm thanh chuẩn xác 100% cho 3 nhân vật.
    /// Swordsman -> CHỈ dùng bộ clip Swordsman.
    /// Archer -> CHỈ dùng bộ clip Archer.
    /// Enchantress -> CHỈ dùng bộ clip Enchantress.
    /// </summary>
    public partial class AudioManager
    {
        public enum ActiveCharacterAudio
        {
            Swordsman,
            Archer,
            Enchantress
        }

        [Header("── Trạng Thái Nhân Vật Active ─────────")]
        public ActiveCharacterAudio activeCharacterAudio = ActiveCharacterAudio.Swordsman;

        // ══════════════════════════════════════════════════════
        //  HÀM ROUTING 100% CHÍNH XÁC THEO CharacterType
        // ══════════════════════════════════════════════════════

        #region Routing Tấn Công & Kỹ Năng

        public void PlayAttack(PlayerCombat.CharacterType charType)
        {
            switch (charType)
            {
                case PlayerCombat.CharacterType.Swordsman:
                    if (swordsman_attackClip != null) PlaySFX(swordsman_attackClip);
                    break;
                case PlayerCombat.CharacterType.Archer:
                    if (archer_attackClip != null) PlaySFX(archer_attackClip);
                    break;
                case PlayerCombat.CharacterType.Enchantress:
                    if (enchantress_attackClip != null) PlaySFX(enchantress_attackClip);
                    break;
            }
        }

        public void PlaySkill1(PlayerCombat.CharacterType charType)
        {
            switch (charType)
            {
                case PlayerCombat.CharacterType.Swordsman:
                    if (swordsman_skill1Clip != null) PlaySFX(swordsman_skill1Clip);
                    break;
                case PlayerCombat.CharacterType.Archer:
                    if (archer_skill1Clip != null) PlaySFX(archer_skill1Clip);
                    break;
                case PlayerCombat.CharacterType.Enchantress:
                    if (enchantress_skill1Clip != null) PlaySFX(enchantress_skill1Clip);
                    break;
            }
        }

        public void PlayFireSkill(PlayerCombat.CharacterType charType) => PlaySkill1(charType);

        public void PlaySkill2(PlayerCombat.CharacterType charType)
        {
            switch (charType)
            {
                case PlayerCombat.CharacterType.Swordsman:
                    if (swordsman_skill2Clip != null) PlaySFX(swordsman_skill2Clip);
                    break;
                case PlayerCombat.CharacterType.Archer:
                    if (archer_skill2Clip != null) PlaySFX(archer_skill2Clip);
                    break;
                case PlayerCombat.CharacterType.Enchantress:
                    if (enchantress_skill2Clip != null) PlaySFX(enchantress_skill2Clip);
                    break;
            }
        }

        public void PlayLightningSkill(PlayerCombat.CharacterType charType) => PlaySkill2(charType);

        public void PlayHitEnemy(PlayerCombat.CharacterType charType)
        {
            switch (charType)
            {
                case PlayerCombat.CharacterType.Swordsman:
                    if (swordsman_hitEnemyClip != null) PlaySFX(swordsman_hitEnemyClip);
                    break;
                case PlayerCombat.CharacterType.Archer:
                    if (archer_hitEnemyClip != null) PlaySFX(archer_hitEnemyClip);
                    break;
                case PlayerCombat.CharacterType.Enchantress:
                    if (enchantress_hitEnemyClip != null) PlaySFX(enchantress_hitEnemyClip);
                    break;
            }
        }

        public void PlayHurt(PlayerCombat.CharacterType charType)
        {
            switch (charType)
            {
                case PlayerCombat.CharacterType.Swordsman:
                    if (swordsman_hurtClip != null) PlaySFX(swordsman_hurtClip);
                    break;
                case PlayerCombat.CharacterType.Archer:
                    if (archer_hurtClip != null) PlaySFX(archer_hurtClip);
                    break;
                case PlayerCombat.CharacterType.Enchantress:
                    if (enchantress_hurtClip != null) PlaySFX(enchantress_hurtClip);
                    break;
            }
        }

        public void PlayDeath(PlayerCombat.CharacterType charType)
        {
            switch (charType)
            {
                case PlayerCombat.CharacterType.Swordsman:
                    if (swordsman_deathClip != null) PlaySFX(swordsman_deathClip);
                    break;
                case PlayerCombat.CharacterType.Archer:
                    if (archer_deathClip != null) PlaySFX(archer_deathClip);
                    break;
                case PlayerCombat.CharacterType.Enchantress:
                    if (enchantress_deathClip != null) PlaySFX(enchantress_deathClip);
                    break;
            }
        }

        #endregion

        #region Routing Di Chuyển

        public void PlayJump(PlayerCombat.CharacterType charType)
        {
            switch (charType)
            {
                case PlayerCombat.CharacterType.Swordsman:
                    if (swordsman_jumpClip != null) PlaySFX(swordsman_jumpClip);
                    break;
                case PlayerCombat.CharacterType.Archer:
                    if (archer_jumpClip != null) PlaySFX(archer_jumpClip);
                    break;
                case PlayerCombat.CharacterType.Enchantress:
                    if (enchantress_jumpClip != null) PlaySFX(enchantress_jumpClip);
                    break;
            }
        }

        public void PlayLand(PlayerCombat.CharacterType charType)
        {
            switch (charType)
            {
                case PlayerCombat.CharacterType.Swordsman:
                    if (swordsman_landClip != null) PlaySFX(swordsman_landClip);
                    break;
                case PlayerCombat.CharacterType.Archer:
                    if (archer_landClip != null) PlaySFX(archer_landClip);
                    break;
                case PlayerCombat.CharacterType.Enchantress:
                    if (enchantress_landClip != null) PlaySFX(enchantress_landClip);
                    break;
            }
        }

        public void StartRunning(PlayerCombat.CharacterType charType)
        {
            AudioClip clipToUse = null;

            switch (charType)
            {
                case PlayerCombat.CharacterType.Swordsman:
                    clipToUse = swordsman_runClip;
                    break;
                case PlayerCombat.CharacterType.Archer:
                    clipToUse = archer_runClip;
                    break;
                case PlayerCombat.CharacterType.Enchantress:
                    clipToUse = enchantress_runClip;
                    break;
            }

            if (clipToUse != null && runSource != null)
            {
                if (runSource.clip != clipToUse || !runSource.isPlaying)
                {
                    runSource.clip = clipToUse;
                    runSource.loop = true;
                    runSource.volume = 1f;
                    runSource.mute = false;
                    runSource.Play();
                }
            }
        }

        public void StopRunning()
        {
            if (runSource != null && runSource.isPlaying)
                runSource.Stop();
        }

        #endregion

        #region Routing Nhặt Đồ

        public void PlayPickupHealth(PlayerCombat.CharacterType charType)
        {
            switch (charType)
            {
                case PlayerCombat.CharacterType.Swordsman:
                    if (swordsman_pickupHealthClip != null) PlaySFX(swordsman_pickupHealthClip);
                    break;
                case PlayerCombat.CharacterType.Archer:
                    if (archer_pickupHealthClip != null) PlaySFX(archer_pickupHealthClip);
                    break;
                case PlayerCombat.CharacterType.Enchantress:
                    if (enchantress_pickupHealthClip != null) PlaySFX(enchantress_pickupHealthClip);
                    break;
            }
        }

        public void PlayPickupArmor(PlayerCombat.CharacterType charType)
        {
            switch (charType)
            {
                case PlayerCombat.CharacterType.Swordsman:
                    if (swordsman_pickupArmorClip != null) PlaySFX(swordsman_pickupArmorClip);
                    break;
                case PlayerCombat.CharacterType.Archer:
                    if (archer_pickupArmorClip != null) PlaySFX(archer_pickupArmorClip);
                    break;
                case PlayerCombat.CharacterType.Enchantress:
                    if (enchantress_pickupArmorClip != null) PlaySFX(enchantress_pickupArmorClip);
                    break;
            }
        }

        public void PlayPickupSword(PlayerCombat.CharacterType charType)
        {
            switch (charType)
            {
                case PlayerCombat.CharacterType.Swordsman:
                    if (swordsman_pickupSwordClip != null) PlaySFX(swordsman_pickupSwordClip);
                    break;
                case PlayerCombat.CharacterType.Archer:
                    if (archer_pickupSwordClip != null) PlaySFX(archer_pickupSwordClip);
                    break;
                case PlayerCombat.CharacterType.Enchantress:
                    if (enchantress_pickupSwordClip != null) PlaySFX(enchantress_pickupSwordClip);
                    break;
            }
        }

        #endregion

        #region Overload Parameterless

        private PlayerCombat.CharacterType ActiveCharTypeToPlayerCombatType()
        {
            switch (activeCharacterAudio)
            {
                case ActiveCharacterAudio.Swordsman: return PlayerCombat.CharacterType.Swordsman;
                case ActiveCharacterAudio.Archer: return PlayerCombat.CharacterType.Archer;
                case ActiveCharacterAudio.Enchantress: return PlayerCombat.CharacterType.Enchantress;
                default: return PlayerCombat.CharacterType.Swordsman;
            }
        }

        public void PlayAttack()        => PlayAttack(ActiveCharTypeToPlayerCombatType());
        public void PlayFireSkill()     => PlaySkill1(ActiveCharTypeToPlayerCombatType());
        public void PlayLightningSkill()=> PlaySkill2(ActiveCharTypeToPlayerCombatType());
        public void PlayHitEnemy()      => PlayHitEnemy(ActiveCharTypeToPlayerCombatType());
        public void PlayHurt()          => PlayHurt(ActiveCharTypeToPlayerCombatType());
        public void PlayDeath()         => PlayDeath(ActiveCharTypeToPlayerCombatType());
        public void PlayJump()          => PlayJump(ActiveCharTypeToPlayerCombatType());
        public void PlayLand()          => PlayLand(ActiveCharTypeToPlayerCombatType());
        public void StartRunning()      => StartRunning(ActiveCharTypeToPlayerCombatType());
        public void PlayPickupHealth()  => PlayPickupHealth(ActiveCharTypeToPlayerCombatType());
        public void PlayPickupArmor()   => PlayPickupArmor(ActiveCharTypeToPlayerCombatType());
        public void PlayPickupSword()   => PlayPickupSword(ActiveCharTypeToPlayerCombatType());

        #endregion
    }
}
