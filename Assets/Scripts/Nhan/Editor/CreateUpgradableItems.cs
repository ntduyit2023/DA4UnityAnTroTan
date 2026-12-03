#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Game.InventorySystem;
using System.IO;

namespace Nhan.EditorTools
{
    public class CreateUpgradableItems
    {
        [MenuItem("Tools/Game/Tự Động Tạo 12 Items Nâng Cấp (Cung, Kiếm, Gậy, Giáp)")]
        public static void CreateAllItems()
        {
            string folderPath = "Assets/Data/Items";
            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            // ─── 1. CUNG (Bow) ───
            var bow1 = CreateOrUpdateItem(folderPath, "Bow_Lv1", "Cung Gỗ Lv.1", "Assets/Sprites/Nhan/Items/Cung_level1.png", EquipSlot.Weapon, ItemType.Weapon, 1, 12, 0, 0, "Archer");
            var bow2 = CreateOrUpdateItem(folderPath, "Bow_Lv2", "Cung Sắt Lv.2", "Assets/Sprites/Nhan/Items/Cung_level2.png", EquipSlot.Weapon, ItemType.Weapon, 2, 28, 0, 0, "Archer");
            var bow3 = CreateOrUpdateItem(folderPath, "Bow_Lv3", "Cung Thần Lv.3", "Assets/Sprites/Nhan/Items/Cung_level3.png", EquipSlot.Weapon, ItemType.Weapon, 3, 60, 0, 0, "Archer");
            LinkNextLevel(bow1, bow2);
            LinkNextLevel(bow2, bow3);

            // ─── 2. KIẾM (Sword) ───
            var sword1 = CreateOrUpdateItem(folderPath, "Sword_Lv1", "Kiếm Sắt Lv.1", "Assets/Sprites/Nhan/Items/kiem_level1.png", EquipSlot.Weapon, ItemType.Weapon, 1, 15, 0, 0, "Swordsman");
            var sword2 = CreateOrUpdateItem(folderPath, "Sword_Lv2", "Kiếm Thép Lv.2", "Assets/Sprites/Nhan/Items/kiem_level2.png", EquipSlot.Weapon, ItemType.Weapon, 2, 35, 0, 0, "Swordsman");
            var sword3 = CreateOrUpdateItem(folderPath, "Sword_Lv3", "Kiếm Rồng Lv.3", "Assets/Sprites/Nhan/Items/kiem_level3.png", EquipSlot.Weapon, ItemType.Weapon, 3, 75, 0, 0, "Swordsman");
            LinkNextLevel(sword1, sword2);
            LinkNextLevel(sword2, sword3);

            // ─── 3. GẬY PHÉP (Staff) ───
            var staff1 = CreateOrUpdateItem(folderPath, "Staff_Lv1", "Gậy Phép Lv.1", "Assets/Sprites/Nhan/Items/Gậy_level1.png", EquipSlot.Weapon, ItemType.Weapon, 1, 18, 0, 0, "Enchantress");
            var staff2 = CreateOrUpdateItem(folderPath, "Staff_Lv2", "Gậy Ngọc Lv.2", "Assets/Sprites/Nhan/Items/Gậy_level2.png", EquipSlot.Weapon, ItemType.Weapon, 2, 40, 0, 0, "Enchantress");
            var staff3 = CreateOrUpdateItem(folderPath, "Staff_Lv3", "Gậy Tối Cao Lv.3", "Assets/Sprites/Nhan/Items/Gậy_level3.png", EquipSlot.Weapon, ItemType.Weapon, 3, 85, 0, 0, "Enchantress");
            LinkNextLevel(staff1, staff2);
            LinkNextLevel(staff2, staff3);

            // ─── 4. GIÁP (Armor) ───
            var armor1 = CreateOrUpdateItem(folderPath, "Armor_Lv1", "Áo Giáp Lv.1", "Assets/Sprites/Nhan/Items/Giap_level1.png", EquipSlot.Body, ItemType.Armor, 1, 0, 8, 20, "");
            var armor2 = CreateOrUpdateItem(folderPath, "Armor_Lv2", "Áo Giáp Lv.2", "Assets/Sprites/Nhan/Items/Giap_level2.png", EquipSlot.Body, ItemType.Armor, 2, 0, 20, 50, "");
            var armor3 = CreateOrUpdateItem(folderPath, "Armor_Lv3", "Áo Giáp Lv.3", "Assets/Sprites/Nhan/Items/Giap_level3.png", EquipSlot.Body, ItemType.Armor, 3, 0, 45, 120, "");
            LinkNextLevel(armor1, armor2);
            LinkNextLevel(armor2, armor3);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CreateUpgradableItems] TỰ ĐỘNG TẠO THÀNH CÔNG 12 ITEMS VÀ CẤU HÌNH LIÊN KẾT NÂNG CẤP!");
        }

        private static ItemData CreateOrUpdateItem(string folder, string id, string name, string spritePath, EquipSlot slot, ItemType type, int level, int atk, int def, int hp, string reqChar)
        {
            string assetPath = $"{folder}/{id}.asset";
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(assetPath);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemData>();
                AssetDatabase.CreateAsset(item, assetPath);
            }

            item.itemId = id.ToLower();
            item.itemName = name;
            item.equipSlot = slot;
            item.itemType = type;
            item.itemLevel = level;
            item.bonusAttack = atk;
            item.bonusArmor = def;
            item.bonusHealth = hp;
            item.requiredCharacter = reqChar;
            item.rarity = level == 1 ? ItemRarity.Common : (level == 2 ? ItemRarity.Rare : ItemRarity.Legendary);

            Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (icon != null)
                item.icon = icon;

            EditorUtility.SetDirty(item);
            return item;
        }

        private static void LinkNextLevel(ItemData current, ItemData next)
        {
            if (current != null && next != null)
            {
                current.nextLevelItem = next;
                EditorUtility.SetDirty(current);
            }
        }
    }
}
#endif
