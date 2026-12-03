using Game.CharacterSystem;
using Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.InventorySystem
{
    internal static class InventoryObsidian
    {
        private static readonly Color Gold = new Color32(238,190,123,255);
        private static readonly Color Paper = new Color32(244,227,207,255);
        private static readonly Color Muted = new Color32(185,171,184,255);

        internal static EquipmentUI Apply(InventoryUI inventory)
        {
            if (!inventory.inventoryPanel || !inventory.gridContainer) return null;
            var panel = inventory.inventoryPanel.transform;
            var equipment = panel.Find("EquipmentBG");
            var bag = panel.Find("InventoryBG");
            if (!equipment || !bag) return null;

            var frame = ObsidianMenuSkin.Prepare(panel.gameObject, new Vector2(1010, 612)).Frame;
            Label(frame, "Trang bị và túi đồ", 28, 17, 670, 49, 34, Gold);
            ObsidianMenuSkin.Divider(frame, 78, Gold);
            var close = inventory.closeButton ? inventory.closeButton : NewButton(frame, "Đóng túi đồ");
            inventory.closeButton = close;
            StyleButton(close, frame, "ĐÓNG", 858, 21, 124, 42);
            var oldClose = equipment.Find("CloseButton");
            if (oldClose && oldClose.gameObject != close.gameObject) oldClose.gameObject.SetActive(false);

            var left = Place((RectTransform)equipment, frame, 25, 96, 334, 486);
            var right = Place((RectTransform)bag, frame, 375, 96, 610, 486);
            Plate(left.GetComponent<Image>());
            Plate(right.GetComponent<Image>());
            Label(left, "TRANG BỊ", 20, 13, 290, 32, 21, Gold);
            Label(right, "TÚI ĐỒ", 20, 13, 290, 32, 21, Gold);

            var view = left.GetComponent<EquipmentUI>() ?? left.gameObject.AddComponent<EquipmentUI>();
            var name = left.Find("CharacterName")?.GetComponent<TextMeshProUGUI>();
            var stats = left.Find("StatsText")?.GetComponent<TextMeshProUGUI>();
            view.characterNameText = StyleText(name, left, "", 114, 62, 196, 32, 21, Gold);
            view.statsText = StyleText(stats, left, "", 114, 100, 195, 80, 17, Paper);
            var portrait = ImageAt(left, "Chân dung", 20, 61, 78, 78);
            portrait.preserveAspect = true;
            view.characterPreview = portrait;
            ObsidianMenuSkin.Divider(left, 184, Gold);
            view.headSlot = Slot(left, EquipSlot.Head, "Mũ", 20, 205);
            view.bodySlot = Slot(left, EquipSlot.Body, "Áo giáp", 122, 205);
            view.weaponSlot = Slot(left, EquipSlot.Weapon, "Vũ khí", 224, 205);
            view.bootsSlot = Slot(left, EquipSlot.Boots, "Giày", 20, 334);
            view.accessorySlot = Slot(left, EquipSlot.Accessory, "Phụ kiện", 122, 334);

            var grid = Place((RectTransform)inventory.gridContainer, right, 20, 56, 570, 310);
            var layout = grid.GetComponent<GridLayoutGroup>();
            if (layout)
            {
                layout.padding = new RectOffset();
                layout.childAlignment = TextAnchor.UpperLeft;
                layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                layout.constraintCount = 5;
                layout.cellSize = new Vector2(105, 68);
                layout.spacing = new Vector2(10, 8);
            }
            if (grid.TryGetComponent<Image>(out var gridBackground)) gridBackground.enabled = false;

            Label(right, "Kéo vật phẩm vào ô trang bị · Nhấp để tháo", 20, 445, 570, 28, 15, Muted);
            var tooltipObject = inventory.tooltipPanel
                ? inventory.tooltipPanel.transform
                : panel.Find("ItemTooltip");
            if (!tooltipObject)
                tooltipObject = ImageAt(right, "ItemTooltip", 20, 368, 570, 76).transform;
            var tooltip = Place((RectTransform)tooltipObject, right, 20, 368, 570, 76);
            inventory.tooltipPanel = tooltip.gameObject;
            Plate(tooltip.GetComponent<Image>());
            if (!inventory.tooltipIcon)
                inventory.tooltipIcon = tooltip.Find("TooltipIcon")?.GetComponent<Image>();
            if (!inventory.tooltipIcon)
                inventory.tooltipIcon = ImageAt(tooltip, "TooltipIcon", 10, 12, 50, 50);
            Place(inventory.tooltipIcon.rectTransform, tooltip, 10, 12, 50, 50);
            inventory.tooltipIcon.preserveAspect = true;
            inventory.tooltipIcon.raycastTarget = false;
            if (!inventory.tooltipNameText)
                inventory.tooltipNameText = tooltip.Find("TooltipName")?.GetComponent<TextMeshProUGUI>();
            if (!inventory.tooltipDescText)
                inventory.tooltipDescText = tooltip.Find("TooltipDesc ")?.GetComponent<TextMeshProUGUI>();
            inventory.tooltipNameText = StyleText(inventory.tooltipNameText, tooltip, "", 71, 7, 480, 27, 19, Gold);
            inventory.tooltipDescText = StyleText(inventory.tooltipDescText, tooltip, "", 71, 34, 480, 34, 15, Paper);
            return view;
        }

        internal static void StyleSlot(InventorySlotUI slot)
        {
            var rect = (RectTransform)slot.transform;
            var background = rect.GetComponent<Image>();
            Plate(background, true);
            if (slot.itemIcon)
            {
                var icon = slot.itemIcon.rectTransform;
                icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(.5f, .5f);
                icon.anchoredPosition = Vector2.zero;
                icon.sizeDelta = new Vector2(51, 51);
                slot.itemIcon.preserveAspect = true;
                slot.itemIcon.raycastTarget = false;
            }
            if (slot.stackCountText)
                ObsidianMenuSkin.SetText(slot.stackCountText, rect, new Vector2(65, 42), new Vector2(32, 21),
                    16, Paper, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            if (slot.selectedBorder && slot.selectedBorder.TryGetComponent<Image>(out var selection))
            {
                Plate(selection);
                selection.color = new Color32(255,210,151,255);
                selection.transform.SetAsFirstSibling();
            }
        }

        private static EquipSlotUI Slot(RectTransform parent, EquipSlot type, string caption, int x, int y)
        {
            EquipSlotUI slot = null;
            foreach (var current in parent.GetComponentsInChildren<EquipSlotUI>(true))
                if (current.slotType == type) { slot = current; break; }
            if (!slot)
            {
                var image = ImageAt(parent, caption, x, y, 88, 79);
                slot = image.gameObject.AddComponent<EquipSlotUI>();
                slot.slotType = type;
            }
            var rect = Place((RectTransform)slot.transform, parent, x, y, 88, 79);
            Plate(rect.GetComponent<Image>(), true);
            if (!slot.itemIcon || slot.itemIcon.gameObject == slot.gameObject)
                slot.itemIcon = ImageAt(rect, "Vật phẩm", 13, 8, 62, 62);
            Place(slot.itemIcon.rectTransform, rect, 13, 8, 62, 62);
            slot.itemIcon.preserveAspect = true;
            slot.itemIcon.raycastTarget = false;
            Label(parent, caption, x, y + 84, 88, 25, 16, Muted).alignment = TextAlignmentOptions.Center;
            return slot;
        }

        private static Button NewButton(RectTransform parent, string name)
        {
            var image = ImageAt(parent, name, 0, 0, 1, 1);
            return image.gameObject.AddComponent<Button>();
        }

        private static void StyleButton(Button button, RectTransform parent, string text, int x, int y, int w, int h) =>
            ObsidianMenuSkin.StyleButton(button, parent, text, new Vector2(x,y), new Vector2(w,h), Gold, false);

        private static TextMeshProUGUI Label(RectTransform parent, string text, int x, int y, int w, int h, int size, Color color) =>
            StyleText(null, parent, text, x, y, w, h, size, color);

        private static TextMeshProUGUI StyleText(TextMeshProUGUI label, RectTransform parent, string text, int x, int y, int w, int h, int size, Color color)
        {
            if (!label) label = ObsidianMenuSkin.NewLabel(parent, text, text);
            label.text = text;
            ObsidianMenuSkin.SetText(label, parent, new Vector2(x,y), new Vector2(w,h), size, color, TextAlignmentOptions.MidlineLeft);
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

        private static Image ImageAt(RectTransform parent, string name, int x, int y, int w, int h)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            Place(image.rectTransform, parent, x, y, w, h);
            image.raycastTarget = false;
            return image;
        }

        private static void Plate(Image image, bool interactive = false)
        {
            if (!image) return;
            ObsidianMenuSkin.UsePlate(image);
            image.pixelsPerUnitMultiplier = interactive ? 1.35f : .85f;
            image.color = Color.white;
            image.raycastTarget = interactive;
        }

        private static RectTransform Place(RectTransform rect, RectTransform parent, int x, int y, int w, int h)
        {
            if (rect.parent != parent) rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0,1);
            rect.anchoredPosition = new Vector2(x,-y);
            rect.sizeDelta = new Vector2(w,h);
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
            return rect;
        }
    }
}
