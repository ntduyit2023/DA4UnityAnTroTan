using System.Collections.Generic;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// GameSFX — Hệ thống phát âm thanh hiệu ứng (SFX) tập trung, tự động tải từ Resources.
    /// Đảm bảo không bao giờ bị lỗi NullReference hoặc thiếu slot kéo thả trong Inspector.
    /// Hỗ trợ Pitch Variance nhẹ giúp âm thanh không bị đơn điệu khi phát lặp lại.
    /// </summary>
    public static class GameSFX
    {
        private static readonly Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>();
        private static AudioSource _sfxSource2D;

        // Đường dẫn tương đối trong thư mục Resources:
        private const string RootPath = "Audio/Generated_SFX/";

        #region Clip Paths
        // 01. Phản Ứng Nguyên Tố
        public const string SfxOverloadExplosion = RootPath + "01_PhanUngNguyenTo/sfx_overload_explosion";
        public const string SfxToxicLightningZap = RootPath + "01_PhanUngNguyenTo/sfx_toxic_lightning_zap";
        public const string SfxToxicFireIgnite   = RootPath + "01_PhanUngNguyenTo/sfx_toxic_fire_ignite";
        public const string SfxMeltSizzle        = RootPath + "01_PhanUngNguyenTo/sfx_melt_sizzle";
        public const string SfxFractureCrack     = RootPath + "01_PhanUngNguyenTo/sfx_fracture_crack";
        public const string SfxFrostMistHiss     = RootPath + "01_PhanUngNguyenTo/sfx_frost_mist_hiss";

        // 02. Skill Tree & Keys
        public const string SfxKeyPickup           = RootPath + "02_SkillTree/sfx_key_pickup";
        public const string SfxSkillUnlockSuccess  = RootPath + "02_SkillTree/sfx_skill_unlock_success";
        public const string SfxSkillUnlockFail     = RootPath + "02_SkillTree/sfx_skill_unlock_fail";
        public const string SfxSkillRefund         = RootPath + "02_SkillTree/sfx_skill_refund";
        public const string SfxSkillTabClick       = RootPath + "02_SkillTree/sfx_skill_tab_click";
        public const string SfxSkillBookOpen       = RootPath + "02_SkillTree/sfx_skill_book_open";
        public const string SfxBerserkRoar         = RootPath + "02_SkillTree/sfx_berserk_roar";

        // 03. Thợ Rèn & Upgrade
        public const string SfxBlacksmithAnvil     = RootPath + "03_ThoRen_Upgrade/sfx_blacksmith_anvil_hammer";
        public const string SfxUpgradeItemPlace    = RootPath + "03_ThoRen_Upgrade/sfx_upgrade_item_place";
        public const string SfxUpgradeItemRemove   = RootPath + "03_ThoRen_Upgrade/sfx_upgrade_item_remove";
        public const string SfxUpgradeTabSwitch    = RootPath + "03_ThoRen_Upgrade/sfx_upgrade_tab_switch";

        // 04. Túi Đồ & Trang Bị
        public const string SfxPotionDrink         = RootPath + "04_Inventory_Equipment/sfx_potion_drink";
        public const string SfxInventoryOpen       = RootPath + "04_Inventory_Equipment/sfx_inventory_open";
        public const string SfxInventoryClose      = RootPath + "04_Inventory_Equipment/sfx_inventory_close";
        public const string SfxInventorySort       = RootPath + "04_Inventory_Equipment/sfx_inventory_sort";
        public const string SfxEquipArmor          = "Audio/Equipment/sfx_equip_armor";
        public const string SfxEquipWeapon         = "Audio/Equipment/sfx_equip_weapon";

        // 05. Combat & Đổi Tướng
        public const string SfxCharacterSwap       = RootPath + "05_Character_Combat/sfx_character_swap_whoosh";
        public const string SfxUndyingBell         = RootPath + "05_Character_Combat/sfx_undying_bell";
        public const string SfxIceSpikeCast        = RootPath + "05_Character_Combat/sfx_ice_spike_cast";
        public const string SfxPoisonSpitCast      = RootPath + "05_Character_Combat/sfx_poison_spit_cast";

        // 06. Hồi Sinh & UI
        public const string SfxReviveStonePickup   = RootPath + "06_Revive_UI/sfx_revive_stone_pickup";
        public const string SfxReviveHeroSpell     = RootPath + "06_Revive_UI/sfx_revive_hero_spell";
        public const string SfxPauseMenuToggle     = RootPath + "06_Revive_UI/sfx_pause_menu_toggle";
        public const string SfxUIButtonClick       = RootPath + "06_Revive_UI/sfx_ui_button_click";

        // 07. Thoại NPC (NPC Voice Lines)
        public const string SfxGatekeeperGreeting  = RootPath + "06_Revive_UI/sfx_gatekeeper_greeting";
        public const string SfxBlacksmithGreeting  = RootPath + "03_ThoRen_Upgrade/sfx_blacksmith_greeting";
        public const string SfxScoutGreeting       = RootPath + "06_Revive_UI/sfx_scout_greeting";
        #endregion

        /// <summary>
        /// Tải hoặc lấy từ Cache một AudioClip trong Resources.
        /// </summary>
        public static AudioClip GetClip(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;

            if (_clipCache.TryGetValue(resourcePath, out var cachedClip) && cachedClip != null)
            {
                return cachedClip;
            }

            var clip = Resources.Load<AudioClip>(resourcePath);
            if (clip != null)
            {
                _clipCache[resourcePath] = clip;
            }
            else
            {
                Debug.LogWarning($"[GameSFX] ⚠️ Không tìm thấy file âm thanh tại: Resources/{resourcePath}");
            }
            return clip;
        }

        /// <summary>
        /// Phát âm thanh 2D dùng chung, ưu tiên AudioManager của Ha nếu có sẵn.
        /// </summary>
        public static void Play(string resourcePath, float volume = 1f, float pitchRandomness = 0f)
        {
            var clip = GetClip(resourcePath);
            if (clip == null) return;

            Play(clip, volume, pitchRandomness);
        }

        public static void Play(AudioClip clip, float volume = 1f, float pitchRandomness = 0f)
        {
            if (clip == null) return;

            // Nếu Ha.AudioManager có sẵn, kiểm tra phát qua nó
            if (Ha.AudioManager.Instance != null && Ha.AudioManager.Instance.sfxSource != null)
            {
                var sfxSource = Ha.AudioManager.Instance.sfxSource;
                if (pitchRandomness > 0.001f)
                {
                    float originalPitch = sfxSource.pitch;
                    sfxSource.pitch = 1f + Random.Range(-pitchRandomness, pitchRandomness);
                    sfxSource.PlayOneShot(clip, volume);
                    sfxSource.pitch = originalPitch;
                }
                else
                {
                    sfxSource.PlayOneShot(clip, volume);
                }
                return;
            }

            // Fallback: Tự tạo AudioSource 2D không bị hủy giữa các Scene
            if (_sfxSource2D == null)
            {
                var go = new GameObject("[GameSFX_AudioSource]");
                Object.DontDestroyOnLoad(go);
                _sfxSource2D = go.AddComponent<AudioSource>();
                _sfxSource2D.spatialBlend = 0f;
                _sfxSource2D.playOnAwake = false;
            }

            if (pitchRandomness > 0.001f)
            {
                _sfxSource2D.pitch = 1f + Random.Range(-pitchRandomness, pitchRandomness);
                _sfxSource2D.PlayOneShot(clip, volume);
                _sfxSource2D.pitch = 1f;
            }
            else
            {
                _sfxSource2D.pitch = 1f;
                _sfxSource2D.PlayOneShot(clip, volume);
            }
        }

        /// <summary>
        /// Phát âm thanh tại vị trí không gian 3D/2D trong thế giới game.
        /// </summary>
        public static void PlayAtPoint(string resourcePath, Vector3 position, float volume = 1f)
        {
            var clip = GetClip(resourcePath);
            if (clip == null) return;
            AudioSource.PlayClipAtPoint(clip, position, volume);
        }

        #region Helper Methods theo Danh Mục

        // 1. Phản Ứng Nguyên Tố
        public static void PlayOverload() => Play(SfxOverloadExplosion, 1.0f);
        public static void PlayToxicLightning() => Play(SfxToxicLightningZap, 0.95f);
        public static void PlayToxicFire() => Play(SfxToxicFireIgnite, 0.95f);
        public static void PlayMelt() => Play(SfxMeltSizzle, 0.9f);
        public static void PlayFracture() => Play(SfxFractureCrack, 1.0f);
        public static void PlayFrostMist() => Play(SfxFrostMistHiss, 0.85f);
        public static void PlayTripleSeal()
        {
            Play(SfxOverloadExplosion, 0.8f);
            Play(SfxUndyingBell, 0.9f);
        }

        // 2. Skill Tree & Keys
        public static void PlayKeyPickup() => Play(SfxKeyPickup, 1.0f, 0.05f);
        public static void PlaySkillUnlockSuccess() => Play(SfxSkillUnlockSuccess, 1.0f);
        public static void PlaySkillUnlockFail() => Play(SfxSkillUnlockFail, 0.85f);
        public static void PlaySkillRefund() => Play(SfxSkillRefund, 0.95f);
        public static void PlaySkillTabClick() => Play(SfxSkillTabClick, 0.7f, 0.03f);
        public static void PlaySkillBookOpen() => Play(SfxSkillBookOpen, 0.85f);
        public static void PlayBerserkRoar() => Play(SfxBerserkRoar, 1.0f);

        // 3. Thợ Rèn & Upgrade
        public static void PlayAnvilHammer() => Play(SfxBlacksmithAnvil, 1.0f, 0.04f);
        public static void PlayUpgradeItemPlace() => Play(SfxUpgradeItemPlace, 0.8f, 0.04f);
        public static void PlayUpgradeItemRemove() => Play(SfxUpgradeItemRemove, 0.75f, 0.04f);
        public static void PlayUpgradeTabSwitch() => Play(SfxUpgradeTabSwitch, 0.7f, 0.02f);

        // 4. Túi Đồ & Trang Bị
        public static void PlayPotionDrink() => Play(SfxPotionDrink, 0.95f);
        public static void PlayInventoryOpen() => Play(SfxInventoryOpen, 0.85f);
        public static void PlayInventoryClose() => Play(SfxInventoryClose, 0.8f);
        public static void PlayInventorySort() => Play(SfxInventorySort, 0.85f, 0.05f);
        public static void PlayEquipItem(bool isWeapon) => Play(isWeapon ? SfxEquipWeapon : SfxEquipArmor, 0.95f, 0.04f);
        public static void PlayUnequipItem() => Play(SfxUpgradeItemRemove, 0.85f, 0.05f);

        // 5. Combat & Đổi Tướng
        public static void PlayCharacterSwap() => Play(SfxCharacterSwap, 0.95f, 0.05f);
        public static void PlayUndyingBell() => Play(SfxUndyingBell, 1.0f);
        public static void PlayIceSpikeCast() => Play(SfxIceSpikeCast, 0.95f, 0.05f);
        public static void PlayPoisonSpitCast() => Play(SfxPoisonSpitCast, 0.95f, 0.05f);

        // 6. Hồi Sinh & UI
        public static void PlayReviveStonePickup() => Play(SfxReviveStonePickup, 1.0f);
        public static void PlayReviveHeroSpell() => Play(SfxReviveHeroSpell, 1.0f);
        public static void PlayPauseMenuToggle() => Play(SfxPauseMenuToggle, 0.8f);
        public static void PlayUIButtonClick() => Play(SfxUIButtonClick, 0.75f, 0.02f);

        // 7. Thoại Lồng Tiếng NPC (Voice Lines)
        private static AudioSource _voiceSource;
        private static float _lastVoiceTime = -99f;

        public static void PlayVoice(string resourcePath, float volume = 1f)
        {
            var clip = GetClip(resourcePath);
            if (clip == null) return;

            if (_voiceSource == null)
            {
                var go = new GameObject("[GameSFX_VoiceSource]");
                Object.DontDestroyOnLoad(go);
                _voiceSource = go.AddComponent<AudioSource>();
                _voiceSource.spatialBlend = 0f;
                _voiceSource.playOnAwake = false;
            }

            // Tránh spam liên tục dưới 0.4s gây giật tiếng
            if (_voiceSource.isPlaying && Time.unscaledTime - _lastVoiceTime < 0.4f) return;

            _lastVoiceTime = Time.unscaledTime;
            _voiceSource.Stop();
            _voiceSource.clip = clip;
            _voiceSource.volume = volume;
            _voiceSource.pitch = 1f;
            _voiceSource.Play();
        }

        public static void StopVoice()
        {
            if (_voiceSource != null && _voiceSource.isPlaying)
            {
                _voiceSource.Stop();
            }
        }

        public static void PlayGatekeeperGreeting() => PlayVoice(SfxGatekeeperGreeting, 1.0f);
        public static void PlayBlacksmithGreeting() => PlayVoice(SfxBlacksmithGreeting, 1.0f);
        public static void PlayScoutGreeting() => PlayVoice(SfxScoutGreeting, 1.0f);

        #endregion
    }
}
