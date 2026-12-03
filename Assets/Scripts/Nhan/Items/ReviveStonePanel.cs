using System;
using System.Collections.Generic;
using Game.CharacterSystem;
using Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nhan
{
    internal sealed class ReviveStonePanel : MonoBehaviour
    {
        private static readonly Color Gold = new Color32(238, 190, 123, 255);
        private static readonly Color Paper = new Color32(244, 227, 207, 255);
        private static readonly Color Blue = new Color32(126, 216, 229, 255);

        private readonly List<Button> rows = new List<Button>();
        private RectTransform frame;
        private TextMeshProUGUI details;
        private Button confirm;
        private Action<CharacterSlot> onConfirm;
        private CharacterSlot selected;

        internal static ReviveStonePanel Create(Transform owner, Action<CharacterSlot> confirmAction, Action cancel)
        {
            var overlay = new GameObject("Chọn nhân vật hồi sinh", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(ReviveStonePanel));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(overlay, owner.gameObject.scene);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 420;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var layer = new GameObject("Bảng hồi sinh", typeof(RectTransform));
            layer.transform.SetParent(overlay.transform, false);
            var panel = overlay.GetComponent<ReviveStonePanel>();
            panel.onConfirm = confirmAction;
            panel.frame = ObsidianMenuSkin.Prepare(layer, new Vector2(640, 382)).Frame;
            var shade = new GameObject("Nền tối", typeof(RectTransform), typeof(Image));
            shade.transform.SetParent(layer.transform, false);
            shade.transform.SetAsFirstSibling();
            var shadeRect = (RectTransform)shade.transform;
            shadeRect.anchorMin = Vector2.zero;
            shadeRect.anchorMax = Vector2.one;
            shadeRect.offsetMin = shadeRect.offsetMax = Vector2.zero;
            shade.GetComponent<Image>().color = new Color(0, 0, 0, .64f);
            panel.Label("ĐÁ HỒI SINH", 32, 23, 576, 43, 34, Gold, FontStyles.Bold);
            panel.Label("Chọn một đồng đội đã gục", 32, 70, 576, 28, 22, Paper);
            ObsidianMenuSkin.Divider(panel.frame, 109, Gold);
            panel.details = panel.Label("", 32, 265, 576, 34, 19, Blue);
            panel.ButtonAt("HỦY", 35, 313, 190, 46, Paper, false, cancel);
            panel.confirm = panel.ButtonAt("HỒI SINH", 247, 313, 357, 46, Gold, true,
                () => panel.onConfirm(panel.selected));
            return panel;
        }

        internal void Show(IReadOnlyList<CharacterSlot> slots, float healthFraction, float manaFraction)
        {
            foreach (var old in rows)
            {
                old.gameObject.SetActive(false);
                Destroy(old.gameObject);
            }
            rows.Clear();
            selected = null;
            confirm.interactable = false;
            details.text = "Mỗi viên đá hồi sinh một nhân vật.";
            foreach (var slot in slots)
            {
                if (!CharacterManager.CanRevivePartyMember(slot)) continue;
                int index = rows.Count;
                float y = 122 + index * 69;
                var button = ButtonAt(slot.Name, 35, y, 568, 62, Paper, false,
                    () => Select(slot, index, healthFraction, manaFraction));
                rows.Add(button);
                var row = (RectTransform)button.transform;
                var title = button.GetComponentInChildren<TextMeshProUGUI>();
                ObsidianMenuSkin.SetText(title, row, new Vector2(77, 5), new Vector2(460, 31), 25,
                    Paper, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                var status = ObsidianMenuSkin.NewLabel(row, "Trạng thái", "Đã gục");
                ObsidianMenuSkin.SetText(status, row, new Vector2(78, 34), new Vector2(445, 20), 16,
                    new Color32(239, 143, 157, 255), TextAlignmentOptions.MidlineLeft);
                var portrait = new GameObject("Chân dung", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                portrait.rectTransform.SetParent(row, false);
                portrait.rectTransform.anchorMin = portrait.rectTransform.anchorMax = new Vector2(0, 1);
                portrait.rectTransform.pivot = new Vector2(0, 1);
                portrait.rectTransform.anchoredPosition = new Vector2(15, -7);
                portrait.rectTransform.sizeDelta = new Vector2(48, 48);
                portrait.sprite = slot.data.hudPortrait ? slot.data.hudPortrait : slot.data.icon;
                portrait.preserveAspect = true;
                portrait.raycastTarget = false;
                portrait.enabled = portrait.sprite != null;
            }
            gameObject.SetActive(true);
        }

        private void Select(CharacterSlot slot, int index, float healthFraction, float manaFraction)
        {
            selected = slot;
            confirm.interactable = true;
            for (int i = 0; i < rows.Count; i++)
            {
                var colors = rows[i].colors;
                colors.normalColor = i == index ? Gold : new Color32(220, 209, 207, 255);
                rows[i].colors = colors;
            }
            details.text = $"Khi hồi sinh: {healthFraction:P0} máu · {manaFraction:P0} mana";
        }

        private Button ButtonAt(string text, float x, float y, float width, float height, Color color,
            bool primary, Action click)
        {
            var button = new GameObject(text, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Button>();
            ObsidianMenuSkin.StyleButton(button, frame, text, new Vector2(x, y), new Vector2(width, height), color, primary);
            button.onClick.AddListener(() => click());
            return button;
        }

        private TextMeshProUGUI Label(string text, float x, float y, float width, float height,
            float size, Color color, FontStyles style = FontStyles.Normal)
        {
            var label = ObsidianMenuSkin.NewLabel(frame, text, text);
            ObsidianMenuSkin.SetText(label, frame, new Vector2(x, y), new Vector2(width, height), size,
                color, TextAlignmentOptions.Center, style);
            return label;
        }
    }
}
