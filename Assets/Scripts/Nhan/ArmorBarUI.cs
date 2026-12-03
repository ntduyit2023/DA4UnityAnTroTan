using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Nhan
{
    /// <summary>
    /// Thanh hiển thị chỉ số giáp (Armor) của Player.
    /// Gắn script này vào GameObject ArmorBar_BG trong Canvas.
    /// </summary>
    public class ArmorBarUI : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Kéo script PlayerHealth của nhân vật vào đây")]
        public PlayerHealth playerHealth;

        [Header("UI Elements")]
        [Tooltip("Kéo Image con (phần màu xanh điền đầy) của thanh giáp vào đây")]
        public Image armorFillImage;

        [Tooltip("(Tuỳ chọn) Text hiển thị chỉ số giáp")]
        public TextMeshProUGUI armorText;

        [Header("Armor Settings")]
        [Tooltip("Giáp tối đa để tính tỉ lệ thanh. Ví dụ nếu giáp tối đa là 50 thì thanh đầy khi armor = 50")]
        public int maxArmor = 50;

        private RectTransform fillRect;

        void Start()
        {
            if (playerHealth == null)
            {
                Debug.LogError("[ArmorBarUI] Chưa gán PlayerHealth vào Inspector!");
                return;
            }

            if (armorFillImage != null)
            {
                fillRect = armorFillImage.GetComponent<RectTransform>();
                // Đặt Pivot X = 0 (trái) để scale co từ bên trái vào
                if (fillRect != null)
                    fillRect.pivot = new Vector2(0f, 0.5f);
            }

            UpdateBar();
        }

        void Update()
        {
            if (playerHealth == null) return;
            UpdateBar();
        }

        void UpdateBar()
        {
            int currentArmor = playerHealth.armor;
            float ratio = Mathf.Clamp01((float)currentArmor / maxArmor);

            if (armorFillImage != null)
            {
                // Co thanh theo localScale.X — Pivot X=0 nên co từ phải sang trái
                armorFillImage.transform.localScale = new Vector3(ratio, 1f, 1f);
            }

            if (armorText != null)
                armorText.text = $"Giáp: {currentArmor}";
        }
    }
}
