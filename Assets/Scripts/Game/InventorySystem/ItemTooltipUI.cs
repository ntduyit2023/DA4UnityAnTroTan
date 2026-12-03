using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.InventorySystem
{
    /// <summary>
    /// ItemTooltipUI — Khung chi tiết item hiển thị ở phía dưới bảng Inventory/Equipment.
    /// Được điều khiển bởi InventoryUI.ShowTooltip()/HideTooltip().
    /// </summary>
    public class ItemTooltipUI : MonoBehaviour
    {
        [Header("=== UI ELEMENTS ===")]
        [Tooltip("Icon item")]
        public Image itemIcon;

        [Tooltip("Tên item (có màu theo rarity)")]
        public TextMeshProUGUI itemNameText;

        [Tooltip("Mô tả + chỉ số")]
        public TextMeshProUGUI itemDescText;

        /// <summary>Hiển thị thông tin item.</summary>
        public void Show(ItemData item)
        {
            if (item == null) return;

            gameObject.SetActive(true);

            if (itemIcon != null)
            {
                itemIcon.sprite = item.icon;
                itemIcon.color = Color.white;
            }

            if (itemNameText != null)
            {
                itemNameText.text = item.itemName;
                itemNameText.color = item.GetRarityColor();
            }

            if (itemDescText != null)
            {
                string stats = BuildStatsString(item);
                itemDescText.text = string.IsNullOrEmpty(stats)
                    ? item.description
                    : $"{stats}\n{item.description}";
            }
        }

        /// <summary>Ẩn tooltip.</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private string BuildStatsString(ItemData item)
        {
            string stats = "";
            if (item.bonusAttack > 0)    stats += $"Tấn công: +{item.bonusAttack}  ";
            if (item.bonusArmor > 0)     stats += $"Giáp: +{item.bonusArmor}  ";
            if (item.bonusHealth > 0)    stats += $"Máu: +{item.bonusHealth}  ";
            if (item.bonusMoveSpeed > 0) stats += $"Tốc độ: +{item.bonusMoveSpeed:F1}  ";
            if (item.healAmount > 0)     stats += $"Hồi máu: +{item.healAmount}  ";
            return stats.TrimEnd();
        }
    }
}
