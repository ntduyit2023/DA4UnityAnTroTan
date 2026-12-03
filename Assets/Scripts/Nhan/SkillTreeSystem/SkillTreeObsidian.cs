using Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nhan
{
    internal static class SkillTreeObsidian
    {
        internal static readonly Color Gold = new Color32(238, 190, 123, 255);
        private static readonly Color Paper = new Color32(243, 228, 210, 255);
        private static readonly Color Muted = new Color32(190, 178, 191, 255);
        private static readonly Color Mint = new Color32(148, 218, 173, 255);
        private static readonly Color Violet = new Color32(205, 164, 221, 255);
        private static readonly Color Rose = new Color32(239, 151, 162, 255);
        private static readonly Color Blue = new Color32(149, 215, 229, 255);
        private static readonly Color SubtlePlate = new Color32(204, 192, 205, 255);

        internal static void Apply(Transform skin)
        {
            if (!skin) return;
            foreach (var image in skin.GetComponentsInChildren<Image>(true))
            {
                string name = image.name;
                if (name == "Paper_and_Wood" || name == "Header_Green" || name == "Left_Container" ||
                    name == "Detail_Container" || name == "Detail_Header" || name == "Status_Footer")
                    Plate(image, Color.white, .72f);
                else if (name.StartsWith("Visual_") || name.StartsWith("Element_"))
                    Plate(image, SubtlePlate, 1.35f);
                else if (name == "Selected_Highlight")
                    Plate(image, new Color32(255, 209, 152, 255), 1.25f);
                else if (name == "Status_Badge")
                {
                    image.sprite = null;
                    image.overrideSprite = null;
                    image.type = Image.Type.Simple;
                    image.color = new Color32(18, 15, 24, 246);
                }
                else if (name.StartsWith("Divider_"))
                    image.color = new Color32(112, 77, 64, 255);
                else if (name == "Dot_0") image.color = Mint;
                else if (name == "Dot_1") image.color = Gold;
                else if (name == "Dot_2") image.color = Muted;
                else if (name == "Dot_3") image.color = Violet;
            }

            foreach (var text in skin.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                switch (text.name)
                {
                    case "Title":
                    case "BranchHeading":
                    case "DescriptionLabel":
                    case "Text_SkillName":
                    case "Text_Keys":
                        text.color = Gold;
                        break;
                    case "Character_Name":
                    case "ElementName":
                        text.color = Blue;
                        break;
                    case "Arrow":
                        text.color = new Color32(171, 127, 91, 255);
                        break;
                    case "Guide":
                    case "KeyboardHint":
                    case "PageHint":
                    case "Badge_Level":
                        text.color = Muted;
                        break;
                    default:
                        text.color = Paper;
                        break;
                }
            }

            foreach (var button in skin.GetComponentsInChildren<Button>(true))
            {
                var image = button.GetComponent<Image>();
                if (!image) continue;
                bool node = button.name.StartsWith("Visual_");
                Plate(image, node ? SubtlePlate : Color.white, node ? 1.35f : 1.15f);
                button.transition = Selectable.Transition.ColorTint;
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color32(255, 229, 200, 255);
                colors.selectedColor = colors.highlightedColor;
                colors.pressedColor = new Color32(189, 154, 137, 255);
                colors.disabledColor = new Color32(133, 123, 136, 255);
                colors.colorMultiplier = 1;
                colors.fadeDuration = .1f;
                button.colors = colors;
                if (node) continue;
                var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label) label.color = button.name == "Button_Close" ? Rose : Gold;
            }
        }

        internal static void StyleTab(Button button, bool active)
        {
            if (!button) return;
            var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label)
            {
                label.color = active ? Gold : Paper;
                label.fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
            }
            var image = button.GetComponent<Image>();
            if (image) image.color = active ? Color.white : SubtlePlate;
        }

        internal static void StyleNode(SkillNodeUI node, bool learned, SkillTreeManager.ElementBlockReason block,
            bool prerequisites, bool affordable)
        {
            bool sealedBranch = block != SkillTreeManager.ElementBlockReason.None;
            Color state = learned ? Mint : sealedBranch ? Violet : !prerequisites ? Muted : affordable ? Gold : Rose;
            if (node.borderImage)
                node.borderImage.color = learned ? new Color32(200, 246, 213, 255) :
                    sealedBranch ? new Color32(209, 181, 231, 255) : affordable ? Color.white : SubtlePlate;
            if (node.iconImage)
                node.iconImage.color = learned || prerequisites && !sealedBranch ? Color.white :
                    new Color32(163, 154, 175, 255);
            if (node.nameText)
            {
                node.nameText.color = Paper;
                var rect = node.transform as RectTransform;
                bool large = rect && rect.rect.height > 110f;
                node.nameText.fontSizeMin = large ? 12f : 10f;
                node.nameText.fontSizeMax = large ? 21f : 17f;
            }
            if (node.costText)
            {
                node.costText.color = state;
                node.costText.text = learned ? "Đã học" : sealedBranch ?
                    (block == SkillTreeManager.ElementBlockReason.IncompatibleWithClass ? "Không hợp" : "Khóa hệ") :
                    !prerequisites ? "Chưa mở" : affordable ?
                    SkillTreeManager.Instance.GetNodeDef(node.nodeId).keyCost + " chìa khóa" : "Thiếu chìa khóa";
            }
            if (node.levelText) node.levelText.color = state;
        }

        private static void Plate(Image image, Color tint, float scale)
        {
            ObsidianMenuSkin.UsePlate(image);
            image.color = tint;
            image.pixelsPerUnitMultiplier = scale;
        }
    }
}
