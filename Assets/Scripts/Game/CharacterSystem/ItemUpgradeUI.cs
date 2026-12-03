using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game.InventorySystem;

namespace Game.CharacterSystem
{
    /// <summary>
    /// ItemUpgradeUI — Quản lý giao diện Ghép/Nâng cấp Trang bị tại Thợ Rèn (NPC Smith).
    /// Quy tắc: 3 món cấp 1 ghép thành 1 món cấp 2, 3 món cấp 2 ghép thành 1 món cấp 3.
    /// </summary>
    [AddComponentMenu("Game/Item Upgrade UI")]
    public class ItemUpgradeUI : MonoBehaviour
    {
        public static ItemUpgradeUI Instance { get; private set; }

        [Header("=== PANELS & BUTTONS ===")]
        [Tooltip("Panel tổng ghép trang bị (ẩn mặc định)")]
        public GameObject upgradePanel;

        [Tooltip("Nút X đóng panel")]
        public Button closeButton;

        [Tooltip("Nút GHÉP trang bị")]
        public Button combineButton;

        [Header("=== TABS CẤP ĐỘ ===")]
        public Button tabLevel1;
        public Button tabLevel2;
        public Button tabLevel3;

        [Header("=== Ô NGUYÊN LIỆU (3 Ô TRÊN) ===")]
        public Image slot1Icon;
        public Image slot2Icon;
        public Image slot3Icon;

        [Header("=== Ô KẾT QUẢ (1 Ô DƯỚI) ===")]
        public Image resultIcon;

        [Header("=== INVENTORY TÚI ĐỒ BÊN PHẢI ===")]
        public Transform gridContainer;
        public GameObject slotPrefab;

        // ─── Runtime ──────────────────────────────────────────────────────
        private ItemData[] _inputSlots = new ItemData[3];
        private ItemData _resultItem = null;
        private List<InventorySlotUI> _inventorySlotUIs = new List<InventorySlotUI>();
        private bool _isOpen = false;
        private int _selectedLevelFilter = 1; // 1, 2, hoặc 3

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        void Start()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(() =>
                {
                    Game.Audio.GameSFX.PlayUIButtonClick();
                    ClosePanel();
                });
            if (combineButton != null)
                combineButton.onClick.AddListener(OnCombineClicked);

            if (tabLevel1 != null) tabLevel1.onClick.AddListener(() => SetLevelFilter(1));
            if (tabLevel2 != null) tabLevel2.onClick.AddListener(() => SetLevelFilter(2));
            if (tabLevel3 != null) tabLevel3.onClick.AddListener(() => SetLevelFilter(3));

            SetupSlotClick(slot1Icon, 0);
            SetupSlotClick(slot2Icon, 1);
            SetupSlotClick(slot3Icon, 2);

            if (_inventorySlotUIs == null || _inventorySlotUIs.Count == 0)
            {
                CreateInventorySlots();
            }

            ClearInputSlots(returnToInventory: false);
            UpdateTabVisuals();
            RefreshUI();

            // Chỉ tự động ẩn nếu bảng chưa được yêu cầu mở
            if (upgradePanel != null && !_isOpen)
                upgradePanel.SetActive(false);
        }

        void OnEnable()
        {
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.OnInventoryChanged += RefreshUI;
                RefreshUI();
            }
        }

        void OnDisable()
        {
            if (InventoryManager.Instance != null)
                InventoryManager.Instance.OnInventoryChanged -= RefreshUI;
        }

        // ─── PUBLIC API ──────────────────────────────────────────────────

        public void OpenPanel()
        {
            Debug.Log("[ItemUpgradeUI] Mở bảng Ghép Trang Bị thành công!");
            _isOpen = true;
            if (upgradePanel != null)
                upgradePanel.SetActive(true);

            ClearInputSlots(returnToInventory: true);
            RefreshUI();

            // Phát lời thoại chào mừng của Thợ Rèn
            Game.Audio.GameSFX.PlayBlacksmithGreeting();
        }

        public void ClosePanel()
        {
            Game.Audio.GameSFX.StopVoice();
            _isOpen = false;
            ClearInputSlots(returnToInventory: true);
            if (upgradePanel != null)
                upgradePanel.SetActive(false);
        }

        public void TogglePanel()
        {
            if (_isOpen) ClosePanel();
            else OpenPanel();
        }

        /// <summary>Thêm trang bị vào ô ghép khi click trong túi đồ.</summary>
        public void AddItemToUpgrade(ItemData item)
        {
            if (item == null || item.nextLevelItem == null)
            {
                Debug.LogWarning("[ItemUpgradeUI] Vật phẩm này không thể ghép nâng cấp (Đã tối đa hoặc không có cấp tiếp theo).");
                return;
            }

            if (item.itemLevel != _selectedLevelFilter)
            {
                Debug.LogWarning($"[ItemUpgradeUI] Vật phẩm cấp {item.itemLevel} không khớp với Tab Cấp {_selectedLevelFilter} hiện tại!");
                return;
            }

            // Tìm ô nguyên liệu còn trống
            int emptyIndex = -1;
            for (int i = 0; i < 3; i++)
            {
                if (_inputSlots[i] == null)
                {
                    emptyIndex = i;
                    break;
                }
            }

            if (emptyIndex == -1)
            {
                Debug.LogWarning("[ItemUpgradeUI] Cả 3 ô ghép đều đã đầy! Hãy click vào ô ghép để gỡ vật phẩm nếu muốn đổi.");
                return;
            }

            // Trừ 1 món khỏi túi đồ ngay khi tạm đưa vào ô ghép
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.RemoveItem(item, 1);
            }

            _inputSlots[emptyIndex] = item;
            Game.Audio.GameSFX.PlayUpgradeItemPlace();
            UpdateSlotsDisplay();
        }

        /// <summary>Gỡ vật phẩm khỏi ô ghép và trả lại vào túi đồ khi click vào ô ghép.</summary>
        public void RemoveInputSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= 3) return;

            if (_inputSlots[slotIndex] != null)
            {
                ItemData itemToReturn = _inputSlots[slotIndex];
                _inputSlots[slotIndex] = null;

                // Hoàn lại vật phẩm vào túi đồ
                if (InventoryManager.Instance != null)
                {
                    InventoryManager.Instance.AddItem(itemToReturn, 1);
                }

                Game.Audio.GameSFX.PlayUpgradeItemRemove();
                UpdateSlotsDisplay();
            }
        }

        // ─── INTERNAL LOGIC ──────────────────────────────────────────────

        private void SetupSlotClick(Image img, int slotIndex)
        {
            if (img == null) return;
            var btn = img.GetComponent<Button>();
            if (btn == null)
            {
                btn = img.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
            }
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => RemoveInputSlot(slotIndex));
        }

        private void SetLevelFilter(int level)
        {
            if (_selectedLevelFilter != level)
            {
                ClearInputSlots(returnToInventory: true); // Trả lại đồ trước khi chuyển Tab
                _selectedLevelFilter = level;
                Game.Audio.GameSFX.PlayUpgradeTabSwitch();
                UpdateTabVisuals();
                RefreshUI();
            }
        }

        private void UpdateTabVisuals()
        {
            Color activeColor = new Color(0.25f, 0.55f, 0.35f, 1f);   // Xanh gỗ nổi bật
            Color inactiveColor = new Color(0.35f, 0.25f, 0.18f, 1f); // Nâu gỗ tối

            SetSingleTabVisual(tabLevel1, _selectedLevelFilter == 1, activeColor, inactiveColor);
            SetSingleTabVisual(tabLevel2, _selectedLevelFilter == 2, activeColor, inactiveColor);
            SetSingleTabVisual(tabLevel3, _selectedLevelFilter == 3, activeColor, inactiveColor);
        }

        private void SetSingleTabVisual(Button btn, bool isActive, Color activeColor, Color inactiveColor)
        {
            if (btn == null) return;
            var img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.color = isActive ? activeColor : inactiveColor;
            }
        }

        private void ClearInputSlots(bool returnToInventory = true)
        {
            for (int i = 0; i < 3; i++)
            {
                if (_inputSlots[i] != null)
                {
                    if (returnToInventory && InventoryManager.Instance != null)
                    {
                        InventoryManager.Instance.AddItem(_inputSlots[i], 1);
                    }
                    _inputSlots[i] = null;
                }
            }
            _resultItem = null;
            UpdateSlotsDisplay();
        }

        private void UpdateSlotsDisplay()
        {
            // Update 3 input slot icons
            UpdateSingleSlotIcon(slot1Icon, _inputSlots[0]);
            UpdateSingleSlotIcon(slot2Icon, _inputSlots[1]);
            UpdateSingleSlotIcon(slot3Icon, _inputSlots[2]);

            // Kiểm tra xem đã đủ 3 món cùng loại chưa
            if (_inputSlots[0] != null && _inputSlots[1] != null && _inputSlots[2] != null &&
                _inputSlots[0] == _inputSlots[1] && _inputSlots[1] == _inputSlots[2])
            {
                _resultItem = _inputSlots[0].nextLevelItem;
                UpdateSingleSlotIcon(resultIcon, _resultItem);

                if (combineButton != null)
                    combineButton.interactable = true;
            }
            else
            {
                _resultItem = null;
                UpdateSingleSlotIcon(resultIcon, null);

                if (combineButton != null)
                    combineButton.interactable = false;
            }
        }

        private void UpdateSingleSlotIcon(Image img, ItemData item)
        {
            if (img == null) return;
            if (item != null && item.icon != null)
            {
                img.sprite = item.icon;
                img.color = Color.white;
            }
            else
            {
                img.sprite = null;
                img.color = new Color(1, 1, 1, 0); // Ẩn khi trống
            }
        }

        private void OnCombineClicked()
        {
            if (_resultItem == null || _inputSlots[0] == null) return;

            ItemData combinedResult = _resultItem;

            // Xóa các món trong ô ghép (không hoàn lại túi đồ vì đã tiêu thụ)
            for (int i = 0; i < 3; i++)
            {
                _inputSlots[i] = null;
            }
            _resultItem = null;

            // Thêm 1 món cấp cao hơn vào túi đồ
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.AddItem(combinedResult, 1);
            }

            // PHÁT TIẾNG BÚA NỆN ĐE RÈN ĐỒ THÀNH CÔNG VANG DỘI
            Game.Audio.GameSFX.PlayAnvilHammer();

            Debug.Log($"[ItemUpgradeUI] GHÉP THÀNH CÔNG! Nhận được: {combinedResult.itemName} (Cấp {combinedResult.itemLevel})");

            UpdateSlotsDisplay();
        }

        private void CreateInventorySlots()
        {
            if (gridContainer == null)
            {
                Debug.LogError("[ItemUpgradeUI] CẢNH BÁO: Ô 'Grid Container' trên Inspector của ItemUpgradeUI đang bị TRỐNG (None)! Hãy kéo GridContainer (con của InventorySideBG) vào ô này.");
                return;
            }
            if (slotPrefab == null)
            {
                Debug.LogError("[ItemUpgradeUI] CẢNH BÁO: Ô 'Slot Prefab' trên Inspector của ItemUpgradeUI đang bị TRỐNG (None)! Hãy kéo Prefab InventorySlot vào ô này.");
                return;
            }

            // Tự động tắt Image trắng dư thừa của GridContainer và InventorySideBG (nếu chưa gán Sprite)
            var containerImg = gridContainer.GetComponent<Image>();
            if (containerImg != null && containerImg.sprite == null) containerImg.enabled = false;
            if (gridContainer.parent != null)
            {
                var parentImg = gridContainer.parent.GetComponent<Image>();
                if (parentImg != null && parentImg.sprite == null) parentImg.enabled = false;
            }

            // Dọn dẹp tức thì tất cả đối tượng con rác cũ trong GridContainer
            for (int i = gridContainer.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(gridContainer.GetChild(i).gameObject);
            }
            _inventorySlotUIs.Clear();

            int maxSlots = InventoryManager.Instance != null ? InventoryManager.Instance.maxSlots : 20;

            for (int i = 0; i < maxSlots; i++)
            {
                var slotGO = Instantiate(slotPrefab, gridContainer);
                slotGO.name = $"Slot_{i}";

                // Ẩn nền trắng vuông thừa của Slot Prefab để khớp đẹp mắt với hình nền gỗ
                var bgImg = slotGO.GetComponent<Image>();
                if (bgImg != null)
                {
                    bgImg.color = new Color(0, 0, 0, 0);
                }

                var slotUI = slotGO.GetComponent<InventorySlotUI>();
                if (slotUI != null)
                {
                    slotUI.Init(i, null);
                    _inventorySlotUIs.Add(slotUI);
                }
                else
                {
                    Debug.LogWarning("[ItemUpgradeUI] Slot Prefab thiếu component InventorySlotUI!");
                }
            }
            Debug.Log($"[ItemUpgradeUI] Đã nạp thành công {_inventorySlotUIs.Count} ô túi đồ!");
        }

        private void RefreshUI()
        {
            if (InventoryManager.Instance == null) return;

            if (_inventorySlotUIs == null || _inventorySlotUIs.Count == 0)
            {
                CreateInventorySlots();
            }

            var items = InventoryManager.Instance.Items;
            Debug.Log($"[ItemUpgradeUI] Cập nhật giao diện: Tổng item trong túi = {items.Count}, Số slot UI = {_inventorySlotUIs.Count}");

            for (int i = 0; i < _inventorySlotUIs.Count; i++)
            {
                if (i < items.Count)
                    _inventorySlotUIs[i].UpdateDisplay(items[i]);
                else
                    _inventorySlotUIs[i].UpdateDisplay(null);
            }
        }
    }
}
