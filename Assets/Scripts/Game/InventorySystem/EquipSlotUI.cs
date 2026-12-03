using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Game.InventorySystem
{
    /// <summary>
    /// EquipSlotUI — Gắn vào mỗi ô trang bị (Head/Body/Weapon/Boots/Accessory).
    /// Hiển thị item đang trang bị, click để tháo.
    /// </summary>
    public class EquipSlotUI : MonoBehaviour, IPointerClickHandler, IDropHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("=== CONFIG ===")]
        [Tooltip("Loại slot trang bị")]
        public EquipSlot slotType = EquipSlot.Weapon;

        [Header("=== UI ELEMENTS ===")]
        [Tooltip("Image hiển thị icon item đang trang bị")]
        public Image itemIcon;

        [Tooltip("Image nền mặc định khi ô trống (icon placeholder)")]
        public Sprite emptySlotSprite;

        // ─── Runtime ──────────────────────────────────────────────────────
        private EquipmentUI _parentUI;
        private static GameObject _dragIconGO;

        // ─── PUBLIC API ──────────────────────────────────────────────────

        /// <summary>Khởi tạo với tham chiếu EquipmentUI cha.</summary>
        public void Init(EquipmentUI parentUI)
        {
            _parentUI = parentUI;
        }

        /// <summary>Cập nhật hiển thị ô trang bị.</summary>
        public void UpdateDisplay(ItemData equippedItem)
        {
            if (itemIcon == null) return;

            if (equippedItem != null)
            {
                itemIcon.sprite = equippedItem.icon;
                itemIcon.color = Color.white;
            }
            else
            {
                // Hiện icon placeholder hoặc ẩn
                itemIcon.sprite = emptySlotSprite;
                itemIcon.color = emptySlotSprite != null
                    ? new Color(1, 1, 1, 0.3f)
                    : new Color(1, 1, 1, 0);
            }
        }

        // ─── POINTER & DROP EVENTS ──────────────────────────────────────

        public void OnPointerClick(PointerEventData eventData)
        {
            // Click vào ô trang bị → tháo trang bị trả về túi
            if (EquipmentManager.Instance != null)
            {
                var equipped = EquipmentManager.Instance.GetEquipped(slotType);
                if (equipped != null)
                {
                    EquipmentManager.Instance.Unequip(slotType);
                }
            }
        }

        public void OnDrop(PointerEventData eventData)
        {
            // Thả item từ túi đồ vào ô trang bị này
            var sourceSlot = eventData.pointerDrag?.GetComponent<InventorySlotUI>();
            if (sourceSlot != null && sourceSlot.CurrentItem != null && !sourceSlot.CurrentItem.IsEmpty)
            {
                ItemData itemToEquip = sourceSlot.CurrentItem.data;

                // Kiểm tra xem item này có khớp với loại slot này không (hoặc slotType khớp)
                if (itemToEquip.equipSlot == this.slotType)
                {
                    EquipmentManager.Instance?.Equip(itemToEquip);
                }
                else
                {
                    Debug.LogWarning($"[EquipSlotUI] Item {itemToEquip.itemName} ({itemToEquip.equipSlot}) không vừa với ô {this.slotType}!");
                }
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            var equipped = EquipmentManager.Instance?.GetEquipped(slotType);
            if (equipped == null) return;

            Canvas rootCanvas = GetComponentInParent<Canvas>();
            if (rootCanvas == null) return;

            _dragIconGO = new GameObject("DragIcon", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            _dragIconGO.transform.SetParent(rootCanvas.transform, false);
            _dragIconGO.transform.SetAsLastSibling();

            var rect = _dragIconGO.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(40, 40);

            var img = _dragIconGO.GetComponent<Image>();
            img.sprite = equipped.icon;
            img.raycastTarget = false;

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
    }
}
