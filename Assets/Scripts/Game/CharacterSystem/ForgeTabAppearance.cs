using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.CharacterSystem
{
    internal sealed class ForgeTabAppearance : MonoBehaviour
    {
        private static readonly Color Gold = new Color32(255, 211, 134, 255);
        private static readonly Color Cream = new Color32(239, 225, 211, 255);
        private ItemUpgradeUI upgrade;
        private Button[] tabs;
        private TextMeshProUGUI[] labels;
        private Image[] indicators;
        private int selected;
        private bool dirty;

        private void Awake()
        {
            upgrade = GetComponent<ItemUpgradeUI>();
            if (!upgrade) return;

            tabs = new[] { upgrade.tabLevel1, upgrade.tabLevel2, upgrade.tabLevel3 };
            labels = new TextMeshProUGUI[tabs.Length];
            indicators = new Image[tabs.Length];
            for (int i = 0; i < tabs.Length; i++)
            {
                var tab = tabs[i];
                if (!tab) continue;
                int index = i;
                tab.onClick.AddListener(() => { selected = index; dirty = true; });
                labels[i] = tab.GetComponentInChildren<TextMeshProUGUI>(true);
                indicators[i] = CreateIndicator(tab.transform);

                var colors = tab.colors;
                // Leave room to brighten the frame on hover while keeping the idle color intact.
                colors.colorMultiplier = 1f;
                colors.normalColor = new Color(.74f, .70f, .74f, 1f);
                colors.highlightedColor = new Color(1f, .97f, .89f, 1f);
                colors.pressedColor = new Color(.52f, .47f, .40f, 1f);
                colors.selectedColor = colors.normalColor;
                colors.fadeDuration = .06f;
                tab.colors = colors;
            }
        }

        private void OnEnable() => dirty = true;

        private void LateUpdate()
        {
            if (!dirty || tabs == null) return;
            dirty = false;
            for (int i = 0; i < tabs.Length; i++)
            {
                if (!tabs[i]) continue;
                bool active = i == selected;
                var background = tabs[i].GetComponent<Image>();
                if (background) background.color = active ? Color.white : new Color32(188, 179, 190, 255);
                if (labels[i])
                {
                    labels[i].color = active ? Gold : Cream;
                    labels[i].fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
                }
                indicators[i].enabled = active;
            }
        }

        private static Image CreateIndicator(Transform parent)
        {
            var marker = new GameObject("Selected tier indicator", typeof(RectTransform), typeof(Image));
            marker.layer = parent.gameObject.layer;
            marker.transform.SetParent(parent, false);
            var image = marker.GetComponent<Image>();
            var rect = image.rectTransform;
            rect.anchorMin = new Vector2(.19f, 0f);
            rect.anchorMax = new Vector2(.81f, 0f);
            rect.pivot = new Vector2(.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 3f);
            rect.sizeDelta = new Vector2(0f, 3f);
            image.color = Gold;
            image.raycastTarget = false;
            image.enabled = false;
            return image;
        }
    }
}
