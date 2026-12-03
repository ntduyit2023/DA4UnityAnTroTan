using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using Game.CharacterSystem;

namespace Game.InventorySystem
{
    /// <summary>
    /// InventorySlotUI — Gắn vào mỗi ô trong lưới Inventory.
    /// Hiển thị icon item + số lượng xếp chồng.
    /// </summary>
    public class InventorySlotUI : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        [Header("=== UI ELEMENTS ===")]
        [Tooltip("Image hiển thị icon item")]
        public Image itemIcon;

        [Tooltip("Text hiển thị số lượng (vd: x12)")]
        public TextMeshProUGUI stackCountText;

        [Tooltip("Viền sáng khi ô được chọn")]
        public GameObject selectedBorder;

        // ─── Runtime ──────────────────────────────────────────────────────
        private int _slotIndex = -1;
        private ItemStack _currentItem;
        private InventoryUI _parentUI;
        private static GameObject _dragIconGO;
        private static Image _dragIconImage;

        /// <summary>Slot index trong danh sách inventory.</summary>
        public int SlotIndex => _slotIndex;

        /// <summary>Item đang hiển thị.</summary>
        public ItemStack CurrentItem => _currentItem;

        // ─── PUBLIC API ──────────────────────────────────────────────────

        private void Awake()
        {
            AutoFindComponents();
        }

        private void AutoFindComponents()
        {
            if (itemIcon == null)
            {
                var images = GetComponentsInChildren<Image>(true);
                foreach (var img in images)
                {
                    if (img.gameObject != gameObject)
                    {
                        itemIcon = img;
                        break;
                    }
                }
            }

            if (stackCountText == null)
            {
                stackCountText = GetComponentInChildren<TextMeshProUGUI>(true);
            }

            // Xóa triệt để các chữ "New Text" mặc định của Unity UI
            var tmps = GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (var tmp in tmps)
            {
                if (tmp.text == "New Text" || tmp.text == "Text" || tmp.text == "New Text (TMP)")
                    tmp.text = "";
            }
            var legacyTexts = GetComponentsInChildren<Text>(true);
            foreach (var txt in legacyTexts)
            {
                if (txt.text == "New Text" || txt.text == "Text")
                    txt.text = "";
            }
        }

        /// <summary>Khởi tạo slot với index và tham chiếu UI cha.</summary>
        public void Init(int index, InventoryUI parentUI)
        {
            AutoFindComponents();
            _slotIndex = index;
            _parentUI = parentUI;
            SetSelected(false);
        }

        /// <summary>Cập nhật hiển thị ô với ItemStack.</summary>
        public void UpdateDisplay(ItemStack itemStack)
        {
            _currentItem = itemStack;

            if (itemStack == null || itemStack.IsEmpty)
            {
                // Ô trống
                if (itemIcon != null)
                {
                    itemIcon.sprite = null;
                    itemIcon.color = new Color(1, 1, 1, 0); // Ẩn icon
                }
                if (stackCountText != null)
                    stackCountText.text = "";
            }
            else
            {
                // Có item
                if (itemIcon != null)
                {
                    itemIcon.sprite = itemStack.data.icon;
                    itemIcon.color = Color.white; // Hiện icon
                }
                if (stackCountText != null)
                {
                    stackCountText.text = itemStack.quantity > 1
                        ? $"x{itemStack.quantity}"
                        : "";
                }
            }
        }

        /// <summary>Bật/tắt viền chọn.</summary>
        public void SetSelected(bool selected)
        {
            if (selectedBorder != null)
                selectedBorder.SetActive(selected);
        }

        // ─── POINTER EVENTS ──────────────────────────────────────────────

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_parentUI != null)
                _parentUI.OnSlotClicked(_slotIndex);

            // Nếu bảng Ghép trang bị (ItemUpgradeUI) đang mở -> Thêm item vào ô ghép
            if (ItemUpgradeUI.Instance != null && ItemUpgradeUI.Instance.gameObject.activeInHierarchy && _currentItem != null && !_currentItem.IsEmpty)
            {
                ItemUpgradeUI.Instance.AddItemToUpgrade(_currentItem.data);
                return;
            }

            // Double click -> Tự động trang bị hoặc sử dụng item
            if (eventData.clickCount >= 2 && _currentItem != null && !_currentItem.IsEmpty)
            {
                if (_currentItem.data.equipSlot != EquipSlot.None)
                {
                    EquipmentManager.Instance?.Equip(_currentItem.data);
                }
                else if (_currentItem.data.itemType == ItemType.Consumable)
                {
                    var health = GetActivePlayerHealth();
                    if (health != null && _currentItem.data.healAmount > 0)
                    {
                        if (health.CurrentHealth < health.maxHealth)
                        {
                            health.Heal(_currentItem.data.healAmount);
                            InventoryManager.Instance?.RemoveItemAt(_slotIndex, 1);
                            Game.Audio.GameSFX.PlayPotionDrink();
                        }
                        else
                        {
                            Debug.LogWarning("[InventorySlotUI] Máu đã đầy, không thể sử dụng Bình Máu!");
                        }
                    }
                }
            }
        }

        private Nhan.PlayerHealth GetActivePlayerHealth()
        {
            if (CharacterSystem.CharacterManager.Instance != null && CharacterSystem.CharacterManager.Instance.ActiveSlot != null)
            {
                return CharacterSystem.CharacterManager.Instance.ActiveSlot.health;
            }
            return Object.FindFirstObjectByType<Nhan.PlayerHealth>();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_currentItem != null && !_currentItem.IsEmpty && _parentUI != null)
                _parentUI.ShowTooltip(_currentItem.data);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_parentUI != null)
                _parentUI.HideTooltip();
        }

        // ─── DRAG AND DROP EVENTS ────────────────────────────────────────

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_currentItem == null || _currentItem.IsEmpty || itemIcon == null || itemIcon.sprite == null)
                return;

            // Tạo icon kéo thả tạm thời trên Canvas root
            Canvas rootCanvas = GetComponentInParent<Canvas>();
            if (rootCanvas == null) return;

            _dragIconGO = new GameObject("DragIcon", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            _dragIconGO.transform.SetParent(rootCanvas.transform, false);
            _dragIconGO.transform.SetAsLastSibling();

            var rect = _dragIconGO.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(40, 40);

            _dragIconImage = _dragIconGO.GetComponent<Image>();
            _dragIconImage.sprite = _currentItem.data.icon;
            _dragIconImage.raycastTarget = false; // Để event drop đi xuyên qua tới ô target

            var group = _dragIconGO.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            _dragIconGO.transform.position = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_dragIconGO != null)
            {
                _dragIconGO.transform.position = eventData.position;
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_dragIconGO != null)
            {
                Destroy(_dragIconGO);
                _dragIconGO = null;
            }
        }

        public void OnDrop(PointerEventData eventData)
        {
            // Cho phép thả trang bị từ ô EquipSlot về ô Inventory để tháo ra
            var sourceEquipSlot = eventData.pointerDrag?.GetComponent<EquipSlotUI>();
            if (sourceEquipSlot != null)
            {
                EquipmentManager.Instance?.Unequip(sourceEquipSlot.slotType);
            }
        }
    }
}
