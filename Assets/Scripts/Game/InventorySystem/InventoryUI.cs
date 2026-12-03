using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.InventorySystem
{
    /// <summary>
    /// InventoryUI — Script gắn vào panel Inventory chính.
    /// Quản lý hiển thị lưới 5x4, nút Sort/Discard, phím TAB mở/đóng.
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        [Header("=== PANELS ===")]
        [Tooltip("Panel tổng chứa cả Inventory + Equipment (ẩn/hiện bằng TAB)")]
        public GameObject inventoryPanel;

        [Header("=== INVENTORY GRID ===")]
        [Tooltip("Container chứa các ô lưới (GridLayoutGroup)")]
        public Transform gridContainer;

        [Tooltip("Prefab cho mỗi ô inventory slot")]
        public GameObject slotPrefab;

        [Header("=== BUTTONS ===")]
        public Button closeButton;
        public Button sortButton;
        public Button discardButton;
        public Button equipButton;

        [Header("=== TOOLTIP ===")]
        [Tooltip("Panel tooltip hiển thị chi tiết item")]
        public GameObject tooltipPanel;
        public Image tooltipIcon;
        public TextMeshProUGUI tooltipNameText;
        public TextMeshProUGUI tooltipDescText;

        [Header("=== SETTINGS ===")]
        [Tooltip("Phím mở/đóng Inventory")]
        public KeyCode toggleKey = KeyCode.Tab;

        // ─── Runtime ──────────────────────────────────────────────────────
        private List<InventorySlotUI> _slotUIs = new List<InventorySlotUI>();
        private int _selectedSlotIndex = -1;
        private bool _isOpen = false;
        private EquipmentUI equipmentView;

        // ─── LIFECYCLE ───────────────────────────────────────────────────

        public static InventoryUI Instance { get; private set; }

        void Awake()
        {
            Instance = this;
        }

        void OnEnable()
        {
            EnsurePanelReferences();
            if (_slotUIs.Count == 0) CreateSlots();
            RefreshDisplay();
        }

        void Start()
        {
            // Tự động tìm inventoryPanel nếu chưa gán
            EnsurePanelReferences();

            // Gán sự kiện nút
            equipmentView = InventoryObsidian.Apply(this);
            if (closeButton != null)
                closeButton.onClick.AddListener(CloseInventory);
            if (sortButton != null)
                sortButton.onClick.AddListener(OnSortClicked);
            if (discardButton != null)
                discardButton.onClick.AddListener(OnDiscardClicked);
            if (equipButton != null)
                equipButton.onClick.AddListener(OnEquipClicked);

            // Tạo các ô lưới
            if (_slotUIs.Count == 0) CreateSlots();
            else if (equipmentView)
                foreach (var slot in _slotUIs) InventoryObsidian.StyleSlot(slot);

            // Đăng ký event
            if (InventoryManager.Instance != null)
                InventoryManager.Instance.OnInventoryChanged += RefreshDisplay;
            if (EquipmentManager.Instance != null)
                EquipmentManager.Instance.OnEquipmentChanged += RefreshDisplay;

            // Ẩn tooltip và panel ban đầu
            HideTooltip();
            if (inventoryPanel != null)
                inventoryPanel.SetActive(false);
        }

        public bool IsOpen => _isOpen;

        private void EnsurePanelReferences()
        {
            if (inventoryPanel == null)
            {
                if (gameObject.name == "InventoryPanel")
                {
                    inventoryPanel = gameObject;
                }
                else
                {
                    var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                    foreach (var c in canvases)
                    {
                        var t = c.transform.Find("InventoryPanel");
                        if (t != null)
                        {
                            inventoryPanel = t.gameObject;
                            break;
                        }
                    }
                }
            }

            if (gridContainer == null && inventoryPanel != null)
            {
                var grid = inventoryPanel.transform.Find("InventoryBG/GridContainer");
                if (grid == null) grid = inventoryPanel.transform.Find("GridContainer");
                if (grid == null) grid = inventoryPanel.GetComponentInChildren<GridLayoutGroup>()?.transform;
                if (grid != null) gridContainer = grid;
            }

            if (closeButton == null && inventoryPanel != null)
            {
                var closeT = inventoryPanel.transform.Find("CloseButton");
                if (closeT == null) closeT = inventoryPanel.transform.Find("InventoryBG/CloseButton");
                if (closeT != null) closeButton = closeT.GetComponent<Button>();
                if (closeButton == null) closeButton = inventoryPanel.GetComponentInChildren<Button>();
            }
        }

        void OnDestroy()
        {
            if (InventoryManager.Instance != null)
                InventoryManager.Instance.OnInventoryChanged -= RefreshDisplay;
            if (EquipmentManager.Instance != null)
                EquipmentManager.Instance.OnEquipmentChanged -= RefreshDisplay;
        }

        private float _lastUiToggleTime = 0f;

        void Update()
        {
            if (Nhan.ReviveStonePickup.BlocksInput) return;
            bool tabPressed = Input.GetKeyDown(toggleKey) || Input.GetKeyUp(toggleKey);
            if (tabPressed)
            {
                if (Time.unscaledTime - _lastUiToggleTime < 0.25f) return;
                _lastUiToggleTime = Time.unscaledTime;
                ToggleInventory();
            }
        }

        // ─── PUBLIC API ──────────────────────────────────────────────────

        public void ToggleInventory()
        {
            EnsurePanelReferences();

            if (inventoryPanel != null)
            {
                bool willOpen = !inventoryPanel.activeSelf;
                inventoryPanel.SetActive(willOpen);

                if (willOpen)
                {
                    _isOpen = true;
                    Game.Audio.GameSFX.PlayInventoryOpen();

                    // 1. Đưa Panel lên lớp hiển thị trên cùng trong Canvas (Front UI)
                    inventoryPanel.transform.SetAsLastSibling();

                    // 2. Bật hiển thị tất cả các panel con bên trong (EquipmentBG, InventoryBG...)
                    foreach (Transform child in inventoryPanel.transform)
                    {
                        child.gameObject.SetActive(true);
                    }

                    // 3. Đảm bảo CanvasGroup không bị tàng hình
                    var cg = inventoryPanel.GetComponent<CanvasGroup>();
                    if (cg != null)
                    {
                        cg.alpha = 1f;
                        cg.interactable = true;
                        cg.blocksRaycasts = true;
                    }

                    // 4. Khởi tạo và cập nhật danh sách ô đồ
                    if (_slotUIs.Count == 0)
                    {
                        CreateSlots();
                    }
                    RefreshDisplay();
                    Debug.Log("[InventoryUI] ĐÃ MỞ TÚI ĐỒ (TAB) THÀNH CÔNG VÀ ĐƯA LÊN FRONT UI!");
                }
                else
                {
                    _isOpen = false;
                    _selectedSlotIndex = -1;
                    HideTooltip();
                    Game.Audio.GameSFX.PlayInventoryClose();
                    Debug.Log("[InventoryUI] ĐÃ ĐÓNG TÚI ĐỒ (TAB) THÀNH CÔNG!");
                }
            }
            else
            {
                Debug.LogWarning("[InventoryUI] Không tìm thấy InventoryPanel trong Canvas!");
            }
        }

        public void OpenInventory()
        {
            EnsurePanelReferences();
            if (inventoryPanel != null)
            {
                inventoryPanel.SetActive(true);
                inventoryPanel.transform.SetAsLastSibling();
                foreach (Transform child in inventoryPanel.transform)
                {
                    child.gameObject.SetActive(true);
                }

                if (_slotUIs.Count == 0) CreateSlots();
                _isOpen = true;
                RefreshDisplay();
                Game.Audio.GameSFX.PlayInventoryOpen();
                Debug.Log("[InventoryUI] ĐÃ MỞ TÚI ĐỒ (TAB) THÀNH CÔNG!");
            }
        }

        public void CloseInventory()
        {
            EnsurePanelReferences();
            _isOpen = false;
            _selectedSlotIndex = -1;
            if (inventoryPanel != null)
                inventoryPanel.SetActive(false);
            HideTooltip();
            Game.Audio.GameSFX.PlayInventoryClose();
            Debug.Log("[InventoryUI] ĐÃ ĐÓNG TÚI ĐỒ (TAB) THÀNH CÔNG!");
        }

        /// <summary>Được gọi bởi InventorySlotUI khi click vào ô.</summary>
        public void OnSlotClicked(int slotIndex)
        {
            // Bỏ chọn ô cũ
            if (_selectedSlotIndex >= 0 && _selectedSlotIndex < _slotUIs.Count)
                _slotUIs[_selectedSlotIndex].SetSelected(false);

            // Chọn ô mới
            _selectedSlotIndex = slotIndex;
            if (_selectedSlotIndex >= 0 && _selectedSlotIndex < _slotUIs.Count)
            {
                _slotUIs[_selectedSlotIndex].SetSelected(true);

                // Hiện tooltip
                var item = _slotUIs[_selectedSlotIndex].CurrentItem;
                if (item != null && !item.IsEmpty)
                    ShowTooltip(item.data);
                else
                    HideTooltip();
            }
        }

        /// <summary>Hiện tooltip với thông tin item.</summary>
        public void ShowTooltip(ItemData item)
        {
            if (item == null || tooltipPanel == null) return;

            tooltipPanel.SetActive(true);

            if (tooltipIcon != null)
            {
                tooltipIcon.sprite = item.icon;
                tooltipIcon.color = Color.white;
            }

            if (tooltipNameText != null)
            {
                tooltipNameText.text = item.itemName;
                tooltipNameText.color = item.GetRarityColor();
            }

            if (tooltipDescText != null)
            {
                string stats = "";
                if (item.bonusAttack > 0) stats += $"Tấn công: +{item.bonusAttack}  ";
                if (item.bonusArmor > 0)  stats += $"Giáp: +{item.bonusArmor}  ";
                if (item.bonusHealth > 0) stats += $"Máu: +{item.bonusHealth}  ";
                if (item.healAmount > 0)  stats += $"Hồi máu: +{item.healAmount}  ";

                tooltipDescText.text = string.IsNullOrEmpty(stats)
                    ? item.description
                    : $"{stats}\n{item.description}";
            }
        }

        /// <summary>Ẩn tooltip.</summary>
        public void HideTooltip()
        {
            if (tooltipPanel != null)
                tooltipPanel.SetActive(false);
        }

        // ─── INTERNAL ────────────────────────────────────────────────────

        private void CreateSlots()
        {
            if (gridContainer == null || slotPrefab == null) return;

            // Xóa slot cũ nếu có
            foreach (Transform child in gridContainer)
                Destroy(child.gameObject);
            _slotUIs.Clear();

            int maxSlots = InventoryManager.Instance != null
                ? InventoryManager.Instance.maxSlots
                : 20;

            for (int i = 0; i < maxSlots; i++)
            {
                var slotGO = Instantiate(slotPrefab, gridContainer);
                slotGO.name = $"Slot_{i}";
                var slotUI = slotGO.GetComponent<InventorySlotUI>();
                if (slotUI != null)
                {
                    slotUI.Init(i, this);
                    if (equipmentView) InventoryObsidian.StyleSlot(slotUI);
                    _slotUIs.Add(slotUI);
                }
            }
        }

        private void RefreshDisplay()
        {
            if (equipmentView) equipmentView.RefreshDisplay();
            if (InventoryManager.Instance == null) return;

            var items = InventoryManager.Instance.Items;
            for (int i = 0; i < _slotUIs.Count; i++)
            {
                if (i < items.Count)
                    _slotUIs[i].UpdateDisplay(items[i]);
                else
                    _slotUIs[i].UpdateDisplay(null);
            }
        }

        private void OnSortClicked()
        {
            InventoryManager.Instance?.SortInventory();
            Game.Audio.GameSFX.PlayInventorySort();
        }

        private void OnDiscardClicked()
        {
            if (_selectedSlotIndex < 0) return;

            InventoryManager.Instance?.RemoveItemAt(_selectedSlotIndex, 1);
            _selectedSlotIndex = -1;
            HideTooltip();
        }

        private void OnEquipClicked()
        {
            if (_selectedSlotIndex < 0) return;

            var item = InventoryManager.Instance?.GetItemAt(_selectedSlotIndex);
            if (item == null || item.IsEmpty) return;

            if (item.data.equipSlot == EquipSlot.None)
            {
                // Consumable: sử dụng trực tiếp
                if (item.data.itemType == ItemType.Consumable)
                    UseConsumable(item.data);
                return;
            }

            // Trang bị item
            EquipmentManager.Instance?.Equip(item.data);
            _selectedSlotIndex = -1;
            HideTooltip();
        }

        private void UseConsumable(ItemData item)
        {
            if (item == null) return;

            var health = GetActivePlayerHealth();
            if (health != null && item.healAmount > 0)
            {
                if (health.CurrentHealth >= health.maxHealth)
                {
                    Debug.LogWarning("[InventoryUI] Máu đã đầy, không thể dùng Bình Máu!");
                    return;
                }

                health.Heal(item.healAmount);
                InventoryManager.Instance?.RemoveItemAt(_selectedSlotIndex, 1);
                _selectedSlotIndex = -1;
                HideTooltip();
            }
        }

        private Nhan.PlayerHealth GetActivePlayerHealth()
        {
            if (Game.CharacterSystem.CharacterManager.Instance != null && Game.CharacterSystem.CharacterManager.Instance.ActiveSlot != null)
            {
                return Game.CharacterSystem.CharacterManager.Instance.ActiveSlot.health;
            }
            return Object.FindFirstObjectByType<Nhan.PlayerHealth>();
        }
    }
}
