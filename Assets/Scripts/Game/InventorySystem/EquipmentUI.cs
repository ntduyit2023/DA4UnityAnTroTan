using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game.CharacterSystem;

namespace Game.InventorySystem
{
    /// <summary>
    /// EquipmentUI — Script gắn vào panel Equipment (bên trái).
    /// Hiển thị hình nhân vật, tên, chỉ số, và 5 ô trang bị.
    /// </summary>
    public class EquipmentUI : MonoBehaviour
    {
        [Header("=== NHÂN VẬT ===")]
        [Tooltip("Image hiển thị avatar nhân vật active")]
        public Image characterPreview;

        [Tooltip("Tên nhân vật")]
        public TextMeshProUGUI characterNameText;

        [Header("=== CHỈ SỐ ===")]
        [Tooltip("Text hiển thị chỉ số tổng hợp (ATK, DEF, HP)")]
        public TextMeshProUGUI statsText;

        [Header("=== EQUIP SLOTS ===")]
        public EquipSlotUI headSlot;
        public EquipSlotUI bodySlot;
        public EquipSlotUI weaponSlot;
        public EquipSlotUI bootsSlot;
        public EquipSlotUI accessorySlot;

        // ─── LIFECYCLE ───────────────────────────────────────────────────

        void Start()
        {
            // Khởi tạo các EquipSlot
            if (headSlot != null) headSlot.Init(this);
            if (bodySlot != null) bodySlot.Init(this);
            if (weaponSlot != null) weaponSlot.Init(this);
            if (bootsSlot != null) bootsSlot.Init(this);
            if (accessorySlot != null) accessorySlot.Init(this);

            // Đăng ký event
            if (EquipmentManager.Instance != null)
                EquipmentManager.Instance.OnEquipmentChanged += RefreshDisplay;

            RefreshDisplay();
        }

        private void OnEnable() => CharacterManager.OnCharacterSwitched += OnCharacterSwitched;
        private void OnDisable() => CharacterManager.OnCharacterSwitched -= OnCharacterSwitched;

        private void OnCharacterSwitched(CharacterSlot slot) => RefreshDisplay();

        void OnDestroy()
        {
            if (EquipmentManager.Instance != null)
                EquipmentManager.Instance.OnEquipmentChanged -= RefreshDisplay;
        }

        // ─── REFRESH ─────────────────────────────────────────────────────

        public void RefreshDisplay()
        {
            RefreshCharacterInfo();
            RefreshEquipSlots();
            RefreshStats();
        }

        private void RefreshCharacterInfo()
        {
            if (CharacterManager.Instance == null) return;
            var activeSlot = CharacterManager.Instance.ActiveSlot;
            if (activeSlot == null) return;

            if (characterPreview != null && activeSlot.data != null && activeSlot.data.icon != null)
            {
                characterPreview.sprite = activeSlot.data.hudPortrait ? activeSlot.data.hudPortrait : activeSlot.data.icon;
                characterPreview.color = Color.white;
            }

            if (characterNameText != null && activeSlot.data != null)
                characterNameText.text = activeSlot.data.displayName;
        }

        private void RefreshEquipSlots()
        {
            if (EquipmentManager.Instance == null) return;

            if (headSlot != null)
                headSlot.UpdateDisplay(EquipmentManager.Instance.GetEquipped(EquipSlot.Head));
            if (bodySlot != null)
                bodySlot.UpdateDisplay(EquipmentManager.Instance.GetEquipped(EquipSlot.Body));
            if (weaponSlot != null)
                weaponSlot.UpdateDisplay(EquipmentManager.Instance.GetEquipped(EquipSlot.Weapon));
            if (bootsSlot != null)
                bootsSlot.UpdateDisplay(EquipmentManager.Instance.GetEquipped(EquipSlot.Boots));
            if (accessorySlot != null)
                accessorySlot.UpdateDisplay(EquipmentManager.Instance.GetEquipped(EquipSlot.Accessory));
        }

        private void RefreshStats()
        {
            if (statsText == null) return;

            int baseATK = 0, baseDEF = 0, baseHP = 0;

            if (CharacterManager.Instance != null)
            {
                var activeSlot = CharacterManager.Instance.ActiveSlot;
                if (activeSlot?.data != null)
                {
                    baseATK = activeSlot.data.baseDamage;
                    baseHP = activeSlot.data.maxHealth;
                }
                if (activeSlot?.health != null)
                    baseDEF = 0; // Base armor is 0
            }

            int bonusATK = EquipmentManager.Instance != null ? EquipmentManager.Instance.GetTotalBonusAttack() : 0;
            int bonusDEF = EquipmentManager.Instance != null ? EquipmentManager.Instance.GetTotalBonusArmor() : 0;
            int bonusHP  = EquipmentManager.Instance != null ? EquipmentManager.Instance.GetTotalBonusHealth() : 0;

            string atkStr = bonusATK > 0 ? $"Tấn công: {baseATK} <color=#4AFF4A>(+{bonusATK})</color>" : $"Tấn công: {baseATK}";
            string defStr = bonusDEF > 0 ? $"Giáp: {baseDEF} <color=#4AFF4A>(+{bonusDEF})</color>" : $"Giáp: {baseDEF}";
            string hpStr  = bonusHP  > 0 ? $"Máu: {baseHP} <color=#4AFF4A>(+{bonusHP})</color>"    : $"Máu: {baseHP}";

            statsText.text = $"{atkStr}\n{defStr}\n{hpStr}";
        }
    }
}
