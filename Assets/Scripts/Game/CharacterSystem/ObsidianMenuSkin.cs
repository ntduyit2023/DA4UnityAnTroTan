using GameDHN.Story;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    internal sealed class ObsidianMenuSkin : MonoBehaviour
    {
        private const string FrameName = "Obsidian Frame";
        private static readonly Color Ink = new Color32(32, 28, 38, 255);
        private static readonly Color Paper = new Color32(244, 227, 207, 255);
        private static readonly Color Gold = new Color32(238, 190, 123, 255);
        private static readonly Color Muted = new Color32(201, 180, 167, 255);
        private static readonly Color Blue = new Color32(126, 216, 229, 255);
        private static readonly Color Rose = new Color32(239, 143, 157, 255);
        private static Sprite plate;
        private static TMP_FontAsset font;
        private RectTransform frame;
        private Vector2 designSize;

        internal static void StyleEntry(GameObject panel, TextMeshProUGUI title, Image avatar,
            TextMeshProUGUI name, TextMeshProUGUI dialogue, Button newGame, Button resume, Button close)
        {
            if (panel.transform.Find("Obsidian Layout"))
                return;

            var canvas = Prepare(panel, new Vector2(620, 494));
            var root = canvas.frame;
            Title(root, title, "Meo Bính", Gold);
            Divider(root, 86, Gold);

            var portrait = AddImage(root, "Portrait frame", new Vector2(32, 110), new Vector2(112, 112), Color.white, true);
            if (avatar)
            {
                avatar.rectTransform.SetParent(portrait.transform, false);
                Place(avatar.rectTransform, new Vector2(7, 7), new Vector2(98, 98));
                avatar.preserveAspect = true;
                avatar.raycastTarget = false;
            }
            SetText(name, root, new Vector2(164, 110), new Vector2(422, 34), 24, Gold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            SetText(dialogue, root, new Vector2(164, 150), new Vector2(422, 72), 23, Paper, TextAlignmentOptions.MidlineLeft);
            Divider(root, 240, Gold);

            StyleButton(newGame, root, "CHƠI MỚI", new Vector2(90, 264), new Vector2(440, 56), Gold, true);
            StyleButton(resume, root, "CHƠI TIẾP", new Vector2(90, 334), new Vector2(440, 56), Blue, true);
            StyleButton(close, root, "THOÁT", new Vector2(90, 404), new Vector2(440, 56), Paper, false);
        }

        internal static void StyleResult(GameObject panel, TextMeshProUGUI kills, TextMeshProUGUI time,
            bool victory, bool finalMap)
        {
            if (!panel || panel.transform.Find("Obsidian Layout"))
                return;

            var buttons = panel.GetComponentsInChildren<Button>(true);
            var root = Prepare(panel, new Vector2(660, 390)).frame;
            Color accent = victory ? Gold : Rose;
            Title(root, null, victory ? "CHIẾN THẮNG" : "THẤT BẠI", accent);
            Divider(root, 91, accent);
            Stat(root, kills, "Quái đã hạ", 119, Rose);
            Stat(root, time, "Thời gian", 191, Blue);
            Divider(root, 278, accent);
            foreach (var button in buttons)
            {
                // The scene buttons keep their serialized callbacks and object names.
                bool primary = button.name == "NextButton";
                string label = primary ? (victory ? (finalMap ? "HOÀN THÀNH" : "MÀN TIẾP THEO") : "CHƠI LẠI") : "VỀ SẢNH";
                StyleButton(button, root, label, new Vector2(primary ? 36 : 342, 302),
                    new Vector2(282, 60), primary ? accent : Paper, primary);
            }
        }

        internal RectTransform Frame => frame;

        internal static ObsidianMenuSkin Prepare(GameObject panel, Vector2 size)
        {
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            if (panel.TryGetComponent<Image>(out var legacy))
                legacy.enabled = false;

            var container = new GameObject("Obsidian Layout", typeof(RectTransform), typeof(ObsidianMenuSkin));
            var layout = container.GetComponent<ObsidianMenuSkin>();
            var layoutRect = (RectTransform)container.transform;
            layoutRect.SetParent(rect, false);
            layoutRect.anchorMin = Vector2.zero;
            layoutRect.anchorMax = Vector2.one;
            layoutRect.offsetMin = layoutRect.offsetMax = Vector2.zero;

            var background = AddImage(layoutRect, FrameName, Vector2.zero, size, Color.white, true);
            background.raycastTarget = true;
            layout.frame = background.rectTransform;
            layout.frame.anchorMin = layout.frame.anchorMax = new Vector2(.5f, .5f);
            layout.frame.pivot = new Vector2(.5f, .5f);
            layout.frame.anchoredPosition = Vector2.zero;
            layout.designSize = size;
            layout.Fit();
            return layout;
        }

        private void OnRectTransformDimensionsChange() => Fit();

        private void Fit()
        {
            if (!frame)
                return;

            Vector2 available = ((RectTransform)transform).rect.size - new Vector2(32, 32);
            float scale = Mathf.Clamp(Mathf.Min(available.x / designSize.x, available.y / designSize.y), .05f, 1f);
            frame.localScale = new Vector3(scale, scale, 1f);
        }

        private static void Title(RectTransform root, TextMeshProUGUI title, string fallback, Color accent)
        {
            if (!title)
                title = NewLabel(root, "Title", fallback);
            else if (string.IsNullOrWhiteSpace(title.text))
                title.text = fallback;
            SetText(title, root, new Vector2(35, 24), new Vector2(root.sizeDelta.x - 70, 54), 39, accent,
                TextAlignmentOptions.Center, FontStyles.Bold);
        }

        internal static void Divider(RectTransform root, float y, Color accent)
        {
            float middle = root.sizeDelta.x * .5f;
            var rule = AddImage(root, "Divider", new Vector2(32, y), new Vector2(root.sizeDelta.x - 64, 2),
                new Color32(105, 71, 57, 255));
            AddImage(rule.rectTransform, "Inlay", new Vector2(middle - 40, -1), new Vector2(16, 4), accent);
        }

        private static void Stat(RectTransform root, TextMeshProUGUI value, string caption, float y, Color accent)
        {
            if (!value)
                return;

            var oldRow = value.transform.parent;
            var row = AddImage(root, caption, new Vector2(36, y), new Vector2(588, 58), Color.white, true).rectTransform;
            AddImage(row, "Accent", new Vector2(20, 19), new Vector2(4, 20), accent);
            var label = NewLabel(row, "Label", caption);
            SetText(label, row, new Vector2(40, 7), new Vector2(330, 44), 24, Muted, TextAlignmentOptions.MidlineLeft);
            SetText(value, row, new Vector2(390, 7), new Vector2(175, 44), 30, accent,
                TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            if (oldRow.name == "KilledCount" || oldRow.name == "TimeCount")
                oldRow.gameObject.SetActive(false);
        }

        internal static void StyleButton(Button button, RectTransform root, string text, Vector2 position,
            Vector2 size, Color accent, bool primary)
        {
            if (!button)
                return;

            button.transform.SetParent(root, false);
            Place((RectTransform)button.transform, position, size);
            if (button.TryGetComponent<Image>(out var image))
            {
                image.enabled = true;
                image.raycastTarget = true;
                image.color = Color.white;
                UsePlate(image);
                button.targetGraphic = image;
            }
            var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (!label)
                label = NewLabel((RectTransform)button.transform, "Label", text);
            label.text = text;
            SetText(label, (RectTransform)button.transform, new Vector2(20, 4), new Vector2(size.x - 40, size.y - 8),
                24, accent, TextAlignmentOptions.Center, FontStyles.Bold);
            if (primary)
                AddImage((RectTransform)button.transform, "Inlay", new Vector2(16, 15), new Vector2(3, size.y - 30), accent);
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = primary ? Color.white : new Color32(220, 209, 207, 255);
            colors.highlightedColor = new Color32(255, 229, 194, 255);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color32(186, 153, 135, 255);
            colors.disabledColor = new Color32(117, 110, 118, 200);
            colors.colorMultiplier = 1;
            colors.fadeDuration = .10f;
            button.colors = colors;
        }

        internal static TextMeshProUGUI NewLabel(RectTransform parent, string name, string text)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(parent, false);
            label.text = text;
            return label;
        }

        internal static void SetText(TextMeshProUGUI text, RectTransform parent, Vector2 position, Vector2 size,
            float pointSize, Color color, TextAlignmentOptions alignment, FontStyles style = FontStyles.Normal)
        {
            if (!text)
                return;
            if (!font)
                font = Resources.Load<AnTroTanAssets>("AnTroTan")?.font;
            if (font)
                text.font = font;
            if (text.font)
                text.fontSharedMaterial = text.font.material;
            text.rectTransform.SetParent(parent, false);
            Place(text.rectTransform, position, size);
            text.raycastTarget = false;
            text.color = color;
            text.fontStyle = style;
            text.alignment = alignment;
            text.enableAutoSizing = true;
            text.fontSizeMin = pointSize * .72f;
            text.fontSizeMax = pointSize;
            text.margin = Vector4.zero;
        }

        private static Image AddImage(RectTransform parent, string name, Vector2 position, Vector2 size,
            Color color, bool framed = false)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            Place(image.rectTransform, position, size);
            image.color = color;
            image.raycastTarget = false;
            if (framed)
                UsePlate(image);
            return image;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(position.x, -position.y);
            rect.sizeDelta = size;
            rect.localScale = Vector3.one;
        }

        internal static void UsePlate(Image image)
        {
            if (!plate)
                plate = Resources.Load<Sprite>("Obsidian beveled plate") ?? CreatePlate();
            image.sprite = plate;
            image.overrideSprite = null;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = .65f;
        }

        private static Sprite CreatePlate()
        {
            const int size = 48;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Obsidian beveled plate",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            Color32[] palette = { new Color32(16, 13, 22, 255), new Color32(114, 80, 57, 255),
                new Color32(187, 139, 88, 255), new Color32(58, 38, 41, 255),
                new Color32(64, 48, 58, 255), Ink };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int dx = Mathf.Min(x, size - 1 - x);
                int dy = Mathf.Min(y, size - 1 - y);
                int edge = Mathf.Min(dx, dy, (dx + dy - 8) / 2);
                if (dx + dy < 8)
                    continue;
                pixels[y * size + x] = palette[Mathf.Clamp(edge, 0, palette.Length - 1)];
                if ((dx == 10 || dx == 11) && (dy == 6 || dy == 7))
                    pixels[y * size + x] = new Color32(224, 174, 110, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f),
                100f, 0, SpriteMeshType.FullRect, new Vector4(15, 13, 15, 13));
            sprite.name = texture.name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
