using System;
using System.Collections.Generic;
using UnityEngine;
using Nhan;
using Game.CharacterSystem;

namespace Game.InventorySystem
{
    /// <summary>
    /// EquipmentManager — Singleton quản lý trang bị của từng nhân vật.
    /// Mỗi nhân vật (Archer, Swordsman, Enchantress...) sở hữu một bộ trang bị (loadout) riêng biệt.
    /// Khi đổi nhân vật hoặc thay đổi trang bị, tự động cập nhật chỉ số và giao diện tương ứng.
    /// </summary>
    public class EquipmentManager : MonoBehaviour
    {
        // ─── Singleton ───────────────────────────────────────────────────
        public static EquipmentManager Instance { get; private set; }

        // ─── DATA ────────────────────────────────────────────────────────
        // Lưu trang bị riêng biệt cho từng nhân vật theo characterId (Archer, Swordsman, Enchantress...)
        private Dictionary<string, Dictionary<EquipSlot, ItemData>> _characterEquipment =
            new Dictionary<string, Dictionary<EquipSlot, ItemData>>(StringComparer.OrdinalIgnoreCase);

        // ─── EVENTS ──────────────────────────────────────────────────────
        /// <summary>Bắn khi trang bị thay đổi hoặc khi đổi nhân vật.</summary>
        public event Action OnEquipmentChanged;

        // ─── LIFECYCLE ───────────────────────────────────────────────────
        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Khởi tạo sẵn danh sách slot rỗng cho các nhân vật mặc định
            GetOrCreateLoadout("Archer");
            GetOrCreateLoadout("Swordsman");
            GetOrCreateLoadout("Enchantress");
        }

        void OnEnable()
        {
            CharacterManager.OnCharacterSwitched += OnCharacterSwitched;
        }

        void OnDisable()
        {
            CharacterManager.OnCharacterSwitched -= OnCharacterSwitched;
        }

        void Start()
        {
            ApplyStats();
        }

        /// <summary>
        /// Xử lý khi người chơi chuyển nhân vật:
        /// Kiểm tra tính hợp lệ trang bị của nhân vật mới, cập nhật chỉ số và bắn event làm mới UI.
        /// </summary>
        private void OnCharacterSwitched(CharacterSlot slot)
        {
            if (slot != null && slot.data != null)
            {
                string newCharId = slot.data.characterId;
                string newCharName = slot.data.displayName;
                var loadout = GetOrCreateLoadout(newCharId);

                // Kiểm tra an toàn: nếu có item nào trong slot không tương thích thì tự động tháo trả về túi
                EquipSlot[] allSlots = { EquipSlot.Head, EquipSlot.Body, EquipSlot.Weapon, EquipSlot.Boots, EquipSlot.Accessory };
                foreach (var s in allSlots)
                {
                    if (loadout.TryGetValue(s, out var item) && item != null)
                    {
                        if (!IsItemCompatibleWithCharacter(item, newCharId, newCharName))
                        {
                            Debug.LogWarning($"[EquipmentManager] {item.itemName} không phù hợp với [{newCharId}], tự động tháo trả về túi đồ!");
                            loadout[s] = null;
                            if (InventoryManager.Instance != null)
                                InventoryManager.Instance.AddItem(item, 1);
                        }
                    }
                }
            }

            ApplyStats();
            OnEquipmentChanged?.Invoke();
        }

        // ─── HELPER METHODS ──────────────────────────────────────────────

        /// <summary>
        /// Lấy ID của nhân vật đang active hiện tại.
        /// </summary>
        public string GetActiveCharacterId()
        {
            if (CharacterManager.Instance != null && CharacterManager.Instance.ActiveSlot != null && CharacterManager.Instance.ActiveSlot.data != null)
            {
                return CharacterManager.Instance.ActiveSlot.data.characterId;
            }
            if (!string.IsNullOrEmpty(CharacterManager.SelectedCharacterId))
            {
                return CharacterManager.SelectedCharacterId;
            }
            return "Archer";
        }

        /// <summary>
        /// Lấy hoặc tạo bảng trang bị cho một nhân vật.
        /// </summary>
        public Dictionary<EquipSlot, ItemData> GetOrCreateLoadout(string characterId)
        {
            if (string.IsNullOrEmpty(characterId)) characterId = "Archer";

            if (!_characterEquipment.TryGetValue(characterId, out var loadout))
            {
                loadout = new Dictionary<EquipSlot, ItemData>
                {
                    [EquipSlot.Head] = null,
                    [EquipSlot.Body] = null,
                    [EquipSlot.Weapon] = null,
                    [EquipSlot.Boots] = null,
                    [EquipSlot.Accessory] = null
                };
                _characterEquipment[characterId] = loadout;
            }
            return loadout;
        }

        /// <summary>
        /// Kiểm tra xem item có phù hợp với nhân vật hay không dựa theo requiredCharacter.
        /// </summary>
        public bool IsItemCompatibleWithCharacter(ItemData item, string characterId, string characterName = null)
        {
            if (item == null) return true;
            if (string.IsNullOrEmpty(item.requiredCharacter)) return true;

            if (!string.IsNullOrEmpty(characterId) && characterId.Equals(item.requiredCharacter, StringComparison.OrdinalIgnoreCase))
                return true;

            if (!string.IsNullOrEmpty(characterName) && characterName.Equals(item.requiredCharacter, StringComparison.OrdinalIgnoreCase))
                return true;

            if (CharacterManager.Instance != null && CharacterManager.Instance.characterSlots != null)
            {
                var slot = CharacterManager.Instance.characterSlots.Find(s => s.data != null && s.data.characterId.Equals(characterId, StringComparison.OrdinalIgnoreCase));
                if (slot != null && slot.data != null && !string.IsNullOrEmpty(slot.data.displayName))
                {
                    if (slot.data.displayName.Equals(item.requiredCharacter, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }

            return false;
        }

        // ─── PUBLIC API ──────────────────────────────────────────────────

        /// <summary>
        /// Trang bị item cho nhân vật active hiện tại. Tự xác định slot dựa vào item.equipSlot.
        /// Nếu slot đã có item, tháo item cũ trả về túi trước.
        /// </summary>
        public bool Equip(ItemData item)
        {
            if (item == null || item.equipSlot == EquipSlot.None)
            {
                Debug.LogWarning("[EquipmentManager] Item không thể trang bị được.");
                return false;
            }

            string activeId = GetActiveCharacterId();
            string activeName = CharacterManager.Instance?.ActiveSlot?.data?.displayName ?? activeId;

            // Kiểm tra giới hạn nghề / nhân vật được phép sử dụng
            if (!IsItemCompatibleWithCharacter(item, activeId, activeName))
            {
                Debug.LogWarning($"[EquipmentManager] {item.itemName} chỉ dành cho nhân vật [{item.requiredCharacter}]! ({activeName} không thể trang bị).");
                return false;
            }

            EquipSlot slot = item.equipSlot;
            var loadout = GetOrCreateLoadout(activeId);

            // Tháo item cũ nếu slot đã có đồ (trả về túi đồ)
            if (loadout.TryGetValue(slot, out var oldItem) && oldItem != null)
            {
                Unequip(slot);
            }

            // Bỏ item mới khỏi inventory
            if (InventoryManager.Instance != null)
                InventoryManager.Instance.RemoveItem(item, 1);

            // Gán item vào slot của nhân vật active
            loadout[slot] = item;

            // Cập nhật chỉ số nhân vật
            ApplyStats();

            // PHÁT ÂM THANH TRANG BỊ ITEM (VŨ KHÍ HOẶC GIÁP)
            Game.Audio.GameSFX.PlayEquipItem(slot == EquipSlot.Weapon);

            OnEquipmentChanged?.Invoke();
            Debug.Log($"[EquipmentManager] [{activeId}] Đã trang bị: {item.itemName} vào slot {slot}");
            return true;
        }

        /// <summary>
        /// Tháo trang bị ở slot của nhân vật active hiện tại và trả item về túi đồ.
        /// </summary>
        public void Unequip(EquipSlot slot)
        {
            string activeId = GetActiveCharacterId();
            UnequipForCharacter(activeId, slot);
        }

        /// <summary>
        /// Tháo trang bị ở slot của nhân vật được chỉ định và trả item về túi đồ.
        /// </summary>
        public void UnequipForCharacter(string characterId, EquipSlot slot)
        {
            var loadout = GetOrCreateLoadout(characterId);
            if (!loadout.TryGetValue(slot, out var removedItem) || removedItem == null) return;

            loadout[slot] = null;

            // Trả item về inventory
            if (InventoryManager.Instance != null)
                InventoryManager.Instance.AddItem(removedItem, 1);

            // Cập nhật chỉ số nếu đây là nhân vật đang active
            if (string.Equals(characterId, GetActiveCharacterId(), StringComparison.OrdinalIgnoreCase))
            {
                ApplyStats();
            }

            // PHÁT ÂM THANH THÁO TRANG BỊ
            Game.Audio.GameSFX.PlayUnequipItem();

            OnEquipmentChanged?.Invoke();
            Debug.Log($"[EquipmentManager] [{characterId}] Đã tháo trang bị: {removedItem.itemName} từ slot {slot}");
        }

        /// <summary>
        /// Gán trực tiếp item vào slot của nhân vật (dùng khi nạp từ Save file, không trừ item trong túi).
        /// </summary>
        public void EquipDirect(string characterId, EquipSlot slot, ItemData item)
        {
            if (item == null) return;
            var loadout = GetOrCreateLoadout(characterId);
            loadout[slot] = item;
        }

        /// <summary>
        /// Lấy item đang trang bị ở slot của nhân vật active hiện tại.
        /// </summary>
        public ItemData GetEquipped(EquipSlot slot)
        {
            return GetEquippedForCharacter(GetActiveCharacterId(), slot);
        }

        /// <summary>
        /// Lấy item đang trang bị ở slot của nhân vật cụ thể.
        /// </summary>
        public ItemData GetEquippedForCharacter(string characterId, EquipSlot slot)
        {
            var loadout = GetOrCreateLoadout(characterId);
            return loadout.TryGetValue(slot, out var item) ? item : null;
        }

        /// <summary>
        /// Lấy toàn bộ danh sách trang bị của tất cả các nhân vật để lưu Save file.
        /// </summary>
        public List<SavedEquipSlot> GetAllSavedEquipSlots()
        {
            var list = new List<SavedEquipSlot>();
            EquipSlot[] slots = { EquipSlot.Head, EquipSlot.Body, EquipSlot.Weapon, EquipSlot.Boots, EquipSlot.Accessory };

            foreach (var kvp in _characterEquipment)
            {
                string charId = kvp.Key;
                var loadout = kvp.Value;
                foreach (var slot in slots)
                {
                    if (loadout.TryGetValue(slot, out var item) && item != null)
                    {
                        list.Add(new SavedEquipSlot
                        {
                            characterId = charId,
                            slotName = slot.ToString(),
                            itemId = item.itemId
                        });
                    }
                }
            }
            return list;
        }

        /// <summary>
        /// Kích hoạt event OnEquipmentChanged ra bên ngoài (ví dụ sau khi Load Game xong).
        /// </summary>
        public void TriggerEquipmentChanged()
        {
            OnEquipmentChanged?.Invoke();
        }

        /// <summary>Tổng chỉ số cộng thêm sát thương từ trang bị của nhân vật active.</summary>
        public int GetTotalBonusAttack()
        {
            return GetTotalBonusAttack(GetActiveCharacterId());
        }

        public int GetTotalBonusAttack(string characterId)
        {
            int total = 0;
            var loadout = GetOrCreateLoadout(characterId);
            foreach (var pair in loadout)
                if (pair.Value != null) total += pair.Value.bonusAttack;
            return total;
        }

        /// <summary>Tổng chỉ số cộng thêm giáp từ trang bị của nhân vật active.</summary>
        public int GetTotalBonusArmor()
        {
            return GetTotalBonusArmor(GetActiveCharacterId());
        }

        public int GetTotalBonusArmor(string characterId)
        {
            int total = 0;
            var loadout = GetOrCreateLoadout(characterId);
            foreach (var pair in loadout)
                if (pair.Value != null) total += pair.Value.bonusArmor;
            return total;
        }

        /// <summary>Tổng chỉ số cộng thêm máu từ trang bị của nhân vật active.</summary>
        public int GetTotalBonusHealth()
        {
            return GetTotalBonusHealth(GetActiveCharacterId());
        }

        public int GetTotalBonusHealth(string characterId)
        {
            int total = 0;
            var loadout = GetOrCreateLoadout(characterId);
            foreach (var pair in loadout)
                if (pair.Value != null) total += pair.Value.bonusHealth;
            return total;
        }

        // ─── INTERNAL ────────────────────────────────────────────────────

        /// <summary>
        /// Áp dụng tổng chỉ số trang bị lên nhân vật active hiện tại.
        /// </summary>
        public void ApplyStats()
        {
            if (CharacterManager.Instance == null) return;
            var activeSlot = CharacterManager.Instance.ActiveSlot;
            if (activeSlot == null) return;

            // Cập nhật sát thương: base + bonus từ trang bị
            if (activeSlot.combat != null)
            {
                int baseDamage = activeSlot.data != null ? activeSlot.data.baseDamage : 20;
                activeSlot.combat.SetAttackDamage(baseDamage + GetTotalBonusAttack());
            }

            // Cập nhật giáp và máu từ trang bị
            if (activeSlot.health != null)
            {
                activeSlot.health.armor = GetTotalBonusArmor();
                activeSlot.health.SetEquipmentBonusHealth(GetTotalBonusHealth());
            }

            // Đồng bộ lại vào runtimeState nếu có
            if (activeSlot.runtimeState != null)
            {
                if (activeSlot.combat != null)
                    activeSlot.runtimeState.currentDamage = activeSlot.combat.attackDamage;
                if (activeSlot.health != null)
                    activeSlot.runtimeState.currentHealth = activeSlot.health.CurrentHealth;
            }
        }

        /// <summary>Tháo sạch toàn bộ trang bị của tất cả các nhân vật (dùng khi Reset New Game).</summary>
        public void UnequipAll()
        {
            _characterEquipment.Clear();
            GetOrCreateLoadout("Archer");
            GetOrCreateLoadout("Swordsman");
            GetOrCreateLoadout("Enchantress");
            ApplyStats();
            OnEquipmentChanged?.Invoke();
            Debug.Log("[EquipmentManager] Đã tháo toàn bộ trang bị của tất cả các nhân vật.");
        }
    }
}
