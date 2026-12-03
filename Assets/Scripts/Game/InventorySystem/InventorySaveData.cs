using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Game.InventorySystem
{
    // ─── Cấu trúc dữ liệu để Serialize ───────────────────────────────
    [Serializable]
    public class SavedItemStack
    {
        public string itemId;
        public int quantity;
    }

    [Serializable]
    public class SavedEquipSlot
    {
        public string characterId; // "Archer", "Swordsman", "Enchantress"
        public string slotName;    // "Head", "Body", "Weapon", "Boots", "Accessory"
        public string itemId;      // itemId của item đang trang bị
    }

    [Serializable]
    public class InventorySavePayload
    {
        public List<SavedItemStack> inventoryItems = new List<SavedItemStack>();
        public List<SavedEquipSlot> equippedItems = new List<SavedEquipSlot>();
    }

    /// <summary>
    /// InventorySaveData — Save/Load Inventory + Equipment sang file JSON.
    /// File lưu tại Application.persistentDataPath/inventory_save.json
    /// </summary>
    public static class InventorySaveData
    {
        private static string SavePath => Path.Combine(Application.persistentDataPath, "inventory_save.json");

        /// <summary>
        /// Lưu trạng thái Inventory + Equipment hiện tại vào file JSON.
        /// </summary>
        public static void Save()
        {
            var payload = new InventorySavePayload();

            // 1. Lưu Inventory
            if (InventoryManager.Instance != null && InventoryManager.Instance.Items != null)
            {
                var items = InventoryManager.Instance.Items;
                foreach (var stack in items)
                {
                    if (!stack.IsEmpty && stack.data != null)
                    {
                        payload.inventoryItems.Add(new SavedItemStack
                        {
                            itemId = stack.data.itemId,
                            quantity = stack.quantity
                        });
                    }
                }
            }

            // 2. Lưu Equipment của tất cả nhân vật
            if (EquipmentManager.Instance != null)
            {
                payload.equippedItems = EquipmentManager.Instance.GetAllSavedEquipSlots();
            }

            // 3. Serialize sang JSON và ghi file
            string json = JsonUtility.ToJson(payload, true);
            File.WriteAllText(SavePath, json);
            Debug.Log($"[InventorySaveData] Đã lưu inventory tại: {SavePath}");
        }

        /// <summary>
        /// Đọc file JSON và khôi phục trạng thái Inventory + Equipment.
        /// Cần có tất cả ItemData assets đã load sẵn trong itemDatabase.
        /// </summary>
        public static void Load(ItemData[] itemDatabase)
        {
            if (!File.Exists(SavePath))
            {
                Debug.Log("[InventorySaveData] Không tìm thấy file save. Bắt đầu game mới.");
                return;
            }

            string json = File.ReadAllText(SavePath);
            var payload = JsonUtility.FromJson<InventorySavePayload>(json);
            if (payload == null)
            {
                Debug.LogWarning("[InventorySaveData] File save bị lỗi.");
                return;
            }

            Restore(payload.inventoryItems, payload.equippedItems, itemDatabase);
        }

        /// <summary>
        /// Khôi phục trạng thái Inventory & Equipment từ danh sách dữ liệu truyền vào.
        /// </summary>
        public static void Restore(List<SavedItemStack> savedInventory, List<SavedEquipSlot> savedEquips, ItemData[] itemDatabase)
        {
            if (itemDatabase == null || itemDatabase.Length == 0) return;

            // Tạo dictionary tra cứu nhanh theo itemId
            Dictionary<string, ItemData> lookup = new Dictionary<string, ItemData>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in itemDatabase)
            {
                if (item != null && !string.IsNullOrEmpty(item.itemId))
                    lookup[item.itemId] = item;
            }

            // 1. Khôi phục Inventory
            if (InventoryManager.Instance != null && savedInventory != null)
            {
                InventoryManager.Instance.ClearAll();
                foreach (var saved in savedInventory)
                {
                    if (lookup.TryGetValue(saved.itemId, out var itemData))
                        InventoryManager.Instance.AddItem(itemData, saved.quantity);
                    else
                        Debug.LogWarning($"[InventorySaveData] Không tìm thấy ItemData: {saved.itemId}");
                }
            }

            // 2. Khôi phục Equipment
            if (EquipmentManager.Instance != null && savedEquips != null)
            {
                EquipmentManager.Instance.UnequipAll();
                foreach (var savedEquip in savedEquips)
                {
                    if (string.IsNullOrEmpty(savedEquip.itemId)) continue;

                    if (lookup.TryGetValue(savedEquip.itemId, out var itemData))
                    {
                        if (Enum.TryParse<EquipSlot>(savedEquip.slotName, true, out var slot))
                        {
                            string targetCharId = savedEquip.characterId;
                            // Backwards compatibility cho save file cũ chưa có characterId
                            if (string.IsNullOrEmpty(targetCharId))
                            {
                                if (!string.IsNullOrEmpty(itemData.requiredCharacter))
                                    targetCharId = itemData.requiredCharacter;
                                else
                                    targetCharId = EquipmentManager.Instance.GetActiveCharacterId();
                            }

                            EquipmentManager.Instance.EquipDirect(targetCharId, slot, itemData);
                        }
                    }
                    else
                    {
                        Debug.LogWarning($"[InventorySaveData] Không tìm thấy ItemData: {savedEquip.itemId}");
                    }
                }

                EquipmentManager.Instance.ApplyStats();
                EquipmentManager.Instance.TriggerEquipmentChanged();
            }

            Debug.Log("[InventorySaveData] Đã khôi phục inventory và equipment từ save file.");
        }

        /// <summary>Xóa file save.</summary>
        public static void Delete()
        {
            if (File.Exists(SavePath))
            {
                File.Delete(SavePath);
                Debug.Log("[InventorySaveData] Đã xóa file save.");
            }
        }
    }
}
