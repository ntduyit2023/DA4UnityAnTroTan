using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game.InventorySystem
{
    /// <summary>
    /// InventoryManager — Singleton quản lý toàn bộ túi đồ của người chơi.
    /// Dùng chung cho tất cả nhân vật (shared inventory).
    /// </summary>
    public class InventoryManager : MonoBehaviour
    {
        // ─── Singleton ───────────────────────────────────────────────────
        public static InventoryManager Instance { get; private set; }

        [Header("=== SETTINGS ===")]
        [Tooltip("Số ô tối đa trong túi đồ")]
        public int maxSlots = 20;

        // ─── DATA ────────────────────────────────────────────────────────
        private List<ItemStack> _items = new List<ItemStack>();

        /// <summary>Danh sách item trong túi (read-only cho UI).</summary>
        public IReadOnlyList<ItemStack> Items => _items.AsReadOnly();

        /// <summary>Số ô đang được sử dụng.</summary>
        public int UsedSlots => _items.Count(s => !s.IsEmpty);

        // ─── EVENTS ──────────────────────────────────────────────────────
        /// <summary>Bắn khi túi đồ thay đổi (thêm/bỏ/sắp xếp).</summary>
        public event Action OnInventoryChanged;

        // ─── LIFECYCLE ───────────────────────────────────────────────────
        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            InitSlots();
        }

        private void InitSlots()
        {
            _items.Clear();
            for (int i = 0; i < maxSlots; i++)
                _items.Add(new ItemStack(null, 0));
        }

        private float _lastToggleTime = 0f;

        void Update()
        {
            if (Nhan.ReviveStonePickup.BlocksInput) return;
            // Bắt phím TAB (cả GetKeyDown và GetKeyUp để tránh bị EventSystem của Unity nuốt phím Tab)
            bool tabPressed = Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyUp(KeyCode.Tab);
            bool iPressed = Input.GetKeyDown(KeyCode.I);
            bool bPressed = Input.GetKeyDown(KeyCode.B);

            if (tabPressed || iPressed || bPressed)
            {
                if (Time.unscaledTime - _lastToggleTime < 0.25f) return;
                _lastToggleTime = Time.unscaledTime;

                bool toggled = false;

                // 1. Tìm tất cả script InventoryUI trong scene (kể cả inactive)
                var uis = UnityEngine.Object.FindObjectsByType<InventoryUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var ui in uis)
                {
                    if (ui != null)
                    {
                        ui.ToggleInventory();
                        toggled = true;
                        break;
                    }
                }

                // 2. Dự phòng trực tiếp: Bật/Tắt GameObject InventoryPanel nằm trong bất kỳ Canvas nào
                if (!toggled)
                {
                    var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                    foreach (var canvas in canvases)
                    {
                        var panel = canvas.transform.Find("InventoryPanel");
                        if (panel != null)
                        {
                            bool newState = !panel.gameObject.activeSelf;
                            panel.gameObject.SetActive(newState);
                            panel.SetAsLastSibling();
                            foreach (Transform child in panel) child.gameObject.SetActive(true);
                            Debug.Log($"[InventoryManager] Đã bật/tắt trực tiếp InventoryPanel: {newState}");
                            break;
                        }
                    }
                }
            }
        }

        // ─── PUBLIC API ──────────────────────────────────────────────────

        /// <summary>
        /// Thêm item vào túi đồ. Tự động xếp chồng nếu stackable.
        /// Trả về số lượng KHÔNG thể thêm vào (0 = thành công hết).
        /// </summary>
        public int AddItem(ItemData itemData, int quantity = 1)
        {
            if (itemData == null || quantity <= 0) return quantity;

            int remaining = quantity;

            // 1. Nếu stackable, thử xếp chồng vào các ô đã có item cùng loại
            if (itemData.isStackable)
            {
                foreach (var slot in _items)
                {
                    if (remaining <= 0) break;
                    if (slot.data == itemData && slot.CanAddMore)
                    {
                        int addable = Mathf.Min(remaining, slot.SpaceRemaining);
                        slot.quantity += addable;
                        remaining -= addable;
                    }
                }
            }

            // 2. Nếu vẫn còn dư, tìm ô trống
            while (remaining > 0)
            {
                int emptyIndex = _items.FindIndex(s => s.IsEmpty);
                if (emptyIndex < 0)
                {
                    Debug.LogWarning($"[InventoryManager] Túi đồ đầy! Không thể thêm {remaining}x {itemData.itemName}.");
                    break; // Túi đầy
                }

                int perSlot = itemData.isStackable
                    ? Mathf.Min(remaining, itemData.maxStackSize)
                    : 1;

                _items[emptyIndex] = new ItemStack(itemData, perSlot);
                remaining -= perSlot;
            }

            OnInventoryChanged?.Invoke();
            if (!Game.SaveSystem.GameSaveManager.isSaveLoading)
            {
                Game.SaveSystem.GameSaveManager.SaveGame();
            }
            return remaining;
        }

        /// <summary>
        /// Bỏ item khỏi túi đồ theo ItemData và số lượng.
        /// Trả về số lượng thực sự đã bỏ.
        /// </summary>
        public int RemoveItem(ItemData itemData, int quantity = 1)
        {
            if (itemData == null || quantity <= 0) return 0;

            int toRemove = quantity;

            // Xóa từ đầu danh sách để ưu tiên các món phía trước
            for (int i = 0; i < _items.Count; i++)
            {
                if (toRemove <= 0) break;
                if (_items[i].data == itemData)
                {
                    int removable = Mathf.Min(toRemove, _items[i].quantity);
                    _items[i].quantity -= removable;
                    toRemove -= removable;

                    if (_items[i].quantity <= 0)
                        _items[i].Clear();
                }
            }

            // Tự động dồn các món phía sau lên trước
            ConsolidateInventoryInternal();

            OnInventoryChanged?.Invoke();
            return quantity - toRemove;
        }

        /// <summary>Bỏ item tại ô index cụ thể.</summary>
        public void RemoveItemAt(int slotIndex, int quantity = 1)
        {
            if (slotIndex < 0 || slotIndex >= _items.Count) return;
            var slot = _items[slotIndex];
            if (slot.IsEmpty) return;

            slot.quantity -= quantity;
            if (slot.quantity <= 0)
                slot.Clear();

            ConsolidateInventoryInternal();

            OnInventoryChanged?.Invoke();
        }

        /// <summary>Dồn các ô vật phẩm lên phía trước, loại bỏ khoảng trống giữa các ô.</summary>
        private void ConsolidateInventoryInternal()
        {
            var nonEmpty = _items.Where(s => !s.IsEmpty).ToList();
            _items.Clear();
            _items.AddRange(nonEmpty);
            while (_items.Count < maxSlots)
            {
                _items.Add(new ItemStack(null, 0));
            }
        }

        /// <summary>Kiểm tra có item trong túi không.</summary>
        public bool HasItem(ItemData itemData)
        {
            return _items.Any(s => s.data == itemData && s.quantity > 0);
        }

        /// <summary>Đếm tổng số lượng item loại này trong túi.</summary>
        public int GetItemCount(ItemData itemData)
        {
            return _items.Where(s => s.data == itemData).Sum(s => s.quantity);
        }

        /// <summary>Lấy ItemStack tại ô index.</summary>
        public ItemStack GetItemAt(int index)
        {
            if (index < 0 || index >= _items.Count) return null;
            return _items[index];
        }

        /// <summary>Sắp xếp túi đồ: theo loại → rarity → tên.</summary>
        public void SortInventory()
        {
            // Tách item có dữ liệu và ô trống
            var filled = _items.Where(s => !s.IsEmpty)
                               .OrderBy(s => s.data.itemType)
                               .ThenByDescending(s => s.data.rarity)
                               .ThenBy(s => s.data.itemName)
                               .ToList();

            _items.Clear();
            _items.AddRange(filled);

            // Bổ sung ô trống cho đủ maxSlots
            while (_items.Count < maxSlots)
                _items.Add(new ItemStack(null, 0));

            OnInventoryChanged?.Invoke();
        }

        /// <summary>Xóa toàn bộ túi đồ (dùng khi reset game).</summary>
        public void ClearAll()
        {
            InitSlots();
            OnInventoryChanged?.Invoke();
        }
    }
}
