using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game.CharacterSystem;

namespace Nhan
{
    /// <summary>
    /// ====================================================================================
    /// PLAYER HUD CONTROLLER — HOÀN CHỈNH & ỔN ĐỊNH 100%
    /// ====================================================================================
    /// Quản lý hiển thị khung thông tin nhân vật góc trên bên trái:
    ///   1. Ảnh avatar + Tên nhân vật đang Active.
    ///   2. Thanh Máu (HP Bar - Màu Đỏ) hiển thị theo % máu thực tế.
    ///   3. Thanh Sức Mạnh / Năng Lượng (Dame/Mana Bar - Màu Xanh) trượt mượt mà.
    /// ====================================================================================
    /// </summary>
    public class PlayerHUDController : MonoBehaviour
    {
        [Header("=== HEALTH BAR (HP - MÀU ĐỎ) ===")]
        public Image healthFill;
        public Image healthBG;
        public TextMeshProUGUI healthText;

        [Header("=== MANA BAR (MP - MÀU XANH DƯƠNG) ===")]
        public Image damageFill; // Giữ nguyên tên biến Image để không mất liên kết trong Inspector
        public Image damageBG;
        public TextMeshProUGUI damageText;
        public string damageTextPrefix = "";
        public int maxDamageDisplay = 100;

        [Header("=== THÔNG TIN NHÂN VẬT ===")]
        public Image avatarImage;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI levelText;

        [Header("=== TỐC ĐỘ TRƯỢT MƯỢT ===")]
        public float lerpSpeed = 12f;

        [Header("=== MÀU SẮC ĐỊNH DẠNG ===")]
        public Color healthColorFull = new Color(0.85f, 0.12f, 0.12f, 1f); // Đỏ rực
        public Color damageColorFull = new Color(0.18f, 0.52f, 1.00f, 1f); // Xanh dương rực

        private PlayerHealth boundHealth;
        private PlayerCombat boundCombat;
        internal PlayerHealth StatsHealth => boundHealth;
        internal PlayerCombat StatsCombat => boundCombat;

        private float targetHealthRatio = 1f;
        private float currentHealthRatio = 1f;
        private float targetDamageRatio = 1f;
        private float currentDamageRatio = 1f;

        private int cachedMaxHealth = 100;
        private int cachedMaxMana = 50;

        private string CleanPrefix(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return text.Replace("ATK:", "")
                       .Replace("ATK", "")
                       .Replace("atk:", "")
                       .Replace("atk", "")
                       .Replace("MP:", "")
                       .Replace("MP :", "")
                       .Replace("mp:", "")
                       .Replace("MP", "")
                       .Trim();
        }

        void Awake()
        {
            damageTextPrefix = "";
            if (damageText != null && !string.IsNullOrEmpty(damageText.text))
            {
                damageText.text = CleanPrefix(damageText.text);
            }
        }

        void OnValidate()
        {
            damageTextPrefix = "";
            if (damageText != null && !string.IsNullOrEmpty(damageText.text))
            {
                damageText.text = CleanPrefix(damageText.text);
            }
        }

        void OnEnable()
        {
            CharacterManager.OnCharacterSwitched += OnCharacterSwitched;
        }

        void OnDisable()
        {
            CharacterManager.OnCharacterSwitched -= OnCharacterSwitched;
            UnbindCurrent();
        }

        void Start()
        {
            CharacterStatsPanel.Attach(this);
            SetPivotLeft(healthFill);
            SetPivotLeft(damageFill);

            // Gán màu mặc định ngay lập tức
            if (healthFill != null) healthFill.color = healthColorFull;
            if (damageFill != null) damageFill.color = damageColorFull;

            // Thử kết nối với nhân vật active hiện tại
            SyncWithActiveCharacter();
        }

        void Update()
        {
            if (boundHealth == null || boundCombat == null)
            {
                SyncWithActiveCharacter();
            }

            // Lerp mượt tỉ lệ co giãn không bị giật nhấp nháy
            currentHealthRatio = Mathf.Lerp(currentHealthRatio, targetHealthRatio, Time.deltaTime * lerpSpeed);
            currentDamageRatio = Mathf.Lerp(currentDamageRatio, targetDamageRatio, Time.deltaTime * lerpSpeed);

            ApplyFill();
            UpdateTexts();
        }

        private void SyncWithActiveCharacter()
        {
            if (CharacterManager.Instance != null && CharacterManager.Instance.ActiveSlot != null)
            {
                var slot = CharacterManager.Instance.ActiveSlot;
                UpdateCharacterInfo(slot);
                BindToCharacter(slot.health, slot.combat);
            }
            else
            {
                // Tự động tìm nhân vật trong Scene nếu Scene chưa gắn CharacterManager
                PlayerHealth fallbackHp = FindFirstObjectByType<PlayerHealth>();
                if (fallbackHp != null)
                {
                    PlayerCombat fallbackCombat = fallbackHp.GetComponent<PlayerCombat>();
                    BindToCharacter(fallbackHp, fallbackCombat);

                    // Tự động lấy tên nhân vật từ GameObject
                    if (nameText != null)
                    {
                        nameText.text = fallbackCombat?.GetEffectiveCharacterType() switch
                        {
                            PlayerCombat.CharacterType.Archer => "Cung Thủ",
                            PlayerCombat.CharacterType.Swordsman => "Kiếm Sĩ",
                            PlayerCombat.CharacterType.Enchantress => "Pháp Sư",
                            _ => "Nhân vật"
                        };
                    }
                }
            }
        }

        public void BindToCharacter(PlayerHealth newHealth, PlayerCombat newCombat)
        {
            UnbindCurrent();

            boundHealth = newHealth;
            boundCombat = newCombat;

            if (boundHealth != null)
            {
                cachedMaxHealth = boundHealth.maxHealth > 0 ? boundHealth.maxHealth : 100;
                cachedMaxMana = boundHealth.maxMana > 0 ? boundHealth.maxMana : 50;
                boundHealth.OnHealthChanged += OnHealthChanged;
                boundHealth.OnManaChanged += OnManaChanged;

                int curHp = boundHealth.CurrentHealth;
                targetHealthRatio = Mathf.Clamp01((float)curHp / cachedMaxHealth);
                currentHealthRatio = targetHealthRatio;

                int curMana = boundHealth.CurrentMana;
                targetDamageRatio = Mathf.Clamp01((float)curMana / cachedMaxMana);
                currentDamageRatio = targetDamageRatio;
            }

            if (boundCombat != null)
            {
                // Giữ tham chiếu boundCombat
            }

            ApplyFill();
            UpdateTexts();
        }

        private void OnCharacterSwitched(CharacterSlot newSlot)
        {
            if (newSlot != null)
            {
                UpdateCharacterInfo(newSlot);
                BindToCharacter(newSlot.health, newSlot.combat);
            }
        }

        private void OnHealthChanged(int current, int max)
        {
            cachedMaxHealth = max > 0 ? max : 100;
            targetHealthRatio = Mathf.Clamp01((float)current / cachedMaxHealth);
        }

        private void OnManaChanged(int currentMana, int maxMana)
        {
            cachedMaxMana = maxMana > 0 ? maxMana : 50;
            targetDamageRatio = Mathf.Clamp01((float)currentMana / cachedMaxMana);
        }

        private void UpdateCharacterInfo(CharacterSlot slot)
        {
            if (slot == null || slot.data == null) return;

            Sprite portrait = slot.data.hudPortrait != null ? slot.data.hudPortrait : slot.data.icon;
            if (avatarImage != null && portrait != null)
                avatarImage.sprite = portrait;

            if (nameText != null)
                nameText.text = slot.data.displayName;

            if (levelText != null)
                levelText.text = $"Cấp {slot.data.level}";
        }

        private void UnbindCurrent()
        {
            if (boundHealth != null)
            {
                boundHealth.OnHealthChanged -= OnHealthChanged;
                boundHealth.OnManaChanged -= OnManaChanged;
                boundHealth = null;
            }
            if (boundCombat != null)
            {
                boundCombat = null;
            }
        }

        private void ApplyFill()
        {
            if (healthFill != null)
            {
                healthFill.transform.localScale = new Vector3(Mathf.Clamp01(currentHealthRatio), 1f, 1f);
                healthFill.color = healthColorFull;
            }

            if (damageFill != null)
            {
                damageFill.transform.localScale = new Vector3(Mathf.Clamp01(currentDamageRatio), 1f, 1f);
                damageFill.color = damageColorFull;
            }
        }

        private void UpdateTexts()
        {
            if (healthText != null && boundHealth != null)
                healthText.text = $"{boundHealth.CurrentHealth} / {cachedMaxHealth}";

            if (damageText != null)
            {
                if (boundHealth != null)
                {
                    // Chỉ hiển thị dạng số thuần túy (e.g. "50 / 50") đồng bộ tuyệt đối với thanh máu
                    damageText.text = $"{boundHealth.CurrentMana} / {cachedMaxMana}";
                }
                else if (!string.IsNullOrEmpty(damageText.text))
                {
                    damageText.text = CleanPrefix(damageText.text);
                }
            }
        }

        private void SetPivotLeft(Image img)
        {
            if (img != null)
            {
                RectTransform rt = img.GetComponent<RectTransform>();
                if (rt != null)
                    rt.pivot = new Vector2(0f, 0.5f);
            }
        }
    }
}
 // compile
