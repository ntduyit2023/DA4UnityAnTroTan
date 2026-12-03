using UnityEngine;

namespace Game.InventorySystem
{
    /// <summary>
    /// Enum xác định loại item.
    /// </summary>
    public enum ItemType
    {
        Consumable,   // Thuốc hồi máu, buff tạm thời
        Weapon,       // Kiếm, Cung, Gậy phép
        Armor,        // Áo giáp
        Helmet,       // Nón/Mũ
        Boots,        // Giày
        Accessory,    // Phụ kiện (nhẫn, vòng cổ)
        Material      // Nguyên liệu (không trang bị được)
    }

    /// <summary>
    /// Enum xác định ô trang bị nào chấp nhận item này.
    /// </summary>
    public enum EquipSlot
    {
        None,       // Không trang bị được (Consumable, Material)
        Head,       // Ô nón
        Body,       // Ô áo giáp
        Weapon,     // Ô vũ khí
        Boots,      // Ô giày
        Accessory   // Ô phụ kiện
    }

    /// <summary>
    /// Enum cấp độ hiếm có của item.
    /// </summary>
    public enum ItemRarity
    {
        Common,     // Trắng
        Uncommon,   // Xanh lá
        Rare,       // Xanh dương
        Epic,       // Tím
        Legendary   // Vàng cam
    }

    /// <summary>
    /// ScriptableObject chứa dữ liệu TĨNH của mỗi loại item.
    /// Tạo asset: chuột phải trong Project > Create > Game > Item Data
    /// </summary>
    [CreateAssetMenu(fileName = "NewItemData", menuName = "Game/Item Data")]
    public class ItemData : ScriptableObject
    {
        [Header("=== THÔNG TIN CƠ BẢN ===")]
        [Tooltip("ID duy nhất để nhận dạng item (không dấu, không khoảng trắng)")]
        public string itemId = "item_default";

        [Tooltip("Tên hiển thị trên UI")]
        public string itemName = "Item";

        [Tooltip("Mô tả item")]
        [TextArea(2, 4)]
        public string description = "Mô tả item";

        [Tooltip("Icon hiển thị trong ô lưới Inventory")]
        public Sprite icon;

        [Header("=== PHÂN LOẠI ===")]
        [Tooltip("Loại item")]
        public ItemType itemType = ItemType.Material;

        [Tooltip("Ô trang bị nào chấp nhận item me này")]
        public EquipSlot equipSlot = EquipSlot.None;

        [Tooltip("Cấp độ hiếm có")]
        public ItemRarity rarity = ItemRarity.Common;

        [Tooltip("ID/Tên nhân vật bắt buộc để mặc item này: Archer, Swordsman, Enchantress (để trống = tất cả nhân vật đều dùng được)")]
        public string requiredCharacter = "";

        [Header("=== XẾP CHỒNG ===")]
        [Tooltip("Có thể xếp chồng nhiều item trong 1 ô không")]
        public bool isStackable = false;

        [Tooltip("Số lượng tối đa mỗi chồng")]
        public int maxStackSize = 99;

        [Header("=== CHỈ SỐ TRANG BỊ ===")]
        [Tooltip("Cộng sát thương khi trang bị")]
        public int bonusAttack = 0;

        [Tooltip("Cộng phòng thủ (giáp) khi trang bị")]
        public int bonusArmor = 0;

        [Tooltip("Cộng máu tối đa khi trang bị")]
        public int bonusHealth = 0;

        [Tooltip("Cộng tốc độ di chuyển khi trang bị")]
        public float bonusMoveSpeed = 0f;

        [Header("=== CONSUMABLE ===")]
        [Tooltip("Lượng HP hồi phục khi sử dụng (chỉ dùng cho Consumable)")]
        public int healAmount = 0;

        [Header("=== NÂNG CẤP & GHÉP TRANG BỊ ===")]
        [Tooltip("Cấp độ trang bị (1, 2, 3)")]
        public int itemLevel = 1;

        [Tooltip("Trang bị cấp cao hơn tiếp theo sau khi ghép 3 món cùng loại")]
        public ItemData nextLevelItem;

        /// <summary>Lấy màu tương ứng với cấp độ hiếm có.</summary>
        public Color GetRarityColor()
        {
            switch (rarity)
            {
                case ItemRarity.Common:    return Color.white;
                case ItemRarity.Uncommon:  return new Color(0.2f, 0.8f, 0.2f);  // Xanh lá
                case ItemRarity.Rare:      return new Color(0.2f, 0.5f, 1.0f);  // Xanh dương
                case ItemRarity.Epic:      return new Color(0.7f, 0.3f, 0.9f);  // Tím
                case ItemRarity.Legendary: return new Color(1.0f, 0.6f, 0.0f);  // Vàng cam
                default: return Color.white;
            }
        }
    }
}
