using UnityEngine;
using Nhan;
using Game.InventorySystem;

namespace Ha
{
    /// <summary>
    /// Gắn script này vào từng GameObject item (Vũ khí, Giáp, Máu...) trong Scene/Prefab.
    /// Hoặc tự động nhận diện loại Item từ ItemPickup/ItemData.
    ///
    /// NGUYÊN TẮC:
    ///   1. Vũ khí (3 loại Cung, 3 loại Kiếm, 3 loại Gậy Phép) → Dùng chung tiếng Nhặt Vũ Khí (nhat kiem.mp3).
    ///   2. Giáp (3 loại Giáp/Trang Bị) → Dùng chung tiếng Nhặt Giáp (nhat giap.mp3).
    ///   3. Máu / Thuốc → Dùng tiếng Nhặt Máu (nhat mau.mp3).
    /// </summary>
    public class ItemAudioTrigger : MonoBehaviour
    {
        public enum ItemSoundType
        {
            AutoDetect, // Tự động nhận diện từ ItemData/ItemPickup
            Weapon,     // Vũ khí (Cung, Kiếm, Gậy phép) → nhat kiem.mp3
            Armor,      // Giáp / Trang bị → nhat giap.mp3
            Health      // Máu / Thuốc → nhat mau.mp3
        }

        [Header("=== Loại Âm Thanh Khi Nhặt ===")]
        [Tooltip("Chọn loại item hoặc để AutoDetect để tự nhận diện từ ItemData")]
        public ItemSoundType soundType = ItemSoundType.AutoDetect;

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (!collision.CompareTag("Player")) return;
            if (AudioManager.Instance == null) return;

            var combat = collision.GetComponent<PlayerCombat>();
            var charType = combat != null ? combat.characterType : PlayerCombat.CharacterType.Swordsman;

            ItemSoundType resolvedType = soundType;

            // Nếu để AutoDetect → tự kiểm tra ItemPickup trên GameObject này
            if (resolvedType == ItemSoundType.AutoDetect)
            {
                resolvedType = DetectSoundTypeFromItem();
            }

            switch (resolvedType)
            {
                case ItemSoundType.Weapon:
                    AudioManager.Instance.PlayPickupSword(charType);
                    break;

                case ItemSoundType.Armor:
                    AudioManager.Instance.PlayPickupArmor(charType);
                    break;

                case ItemSoundType.Health:
                default:
                    AudioManager.Instance.PlayPickupHealth(charType);
                    break;
            }
        }

        /// <summary>
        /// Tự động phân loại item dựa trên ItemPickup hoặc ItemData gắn trên GameObject.
        /// </summary>
        private ItemSoundType DetectSoundTypeFromItem()
        {
            ItemPickup pickup = GetComponent<ItemPickup>();
            if (pickup != null && pickup.itemData != null)
            {
                ItemData data = pickup.itemData;

                // Phân loại dựa theo ItemType trong ItemData
                switch (data.itemType)
                {
                    case ItemType.Weapon:
                        return ItemSoundType.Weapon;

                    case ItemType.Armor:
                    case ItemType.Helmet:
                    case ItemType.Boots:
                    case ItemType.Accessory:
                        return ItemSoundType.Armor;

                    case ItemType.Consumable:
                        return ItemSoundType.Health;
                }

                // Kiểm tra tên hoặc ID nếu ItemType chưa rõ
                string nameLower = (data.itemName + " " + data.itemId).ToLower();
                if (nameLower.Contains("cung") || nameLower.Contains("kiếm") || nameLower.Contains("gậy") ||
                    nameLower.Contains("bow") || nameLower.Contains("sword") || nameLower.Contains("staff") || nameLower.Contains("wand"))
                {
                    return ItemSoundType.Weapon;
                }
                else if (nameLower.Contains("giáp") || nameLower.Contains("mũ") || nameLower.Contains("nón") || nameLower.Contains("giày") || nameLower.Contains("armor"))
                {
                    return ItemSoundType.Armor;
                }
            }

            // Fallback nếu dùng LegacyItemType
            if (pickup != null)
            {
                switch (pickup.legacyType)
                {
                    case ItemPickup.LegacyItemType.Damage: return ItemSoundType.Weapon;
                    case ItemPickup.LegacyItemType.Armor:  return ItemSoundType.Armor;
                    case ItemPickup.LegacyItemType.Health: return ItemSoundType.Health;
                }
            }

            return ItemSoundType.Weapon; // Mặc định nếu không phân loại được
        }
    }
}
