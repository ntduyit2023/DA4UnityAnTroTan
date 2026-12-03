using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Nhan
{
    public class HealthBarUI : MonoBehaviour
    {
        [Header("References")]
        public PlayerHealth playerHealth;

        [Header("UI Elements")]
        public Image healthFillImage;
        public TextMeshProUGUI healthText;

        [Header("Cách hiển thị")]
        public bool useImageFill = false;

        private RectTransform fillRect;

        void Start()
        {
            if (playerHealth == null)
            {
                playerHealth = GetComponentInParent<PlayerHealth>();
                if (playerHealth == null)
                {
                    var charManager = Game.CharacterSystem.CharacterManager.Instance;
                    if (charManager != null && charManager.ActiveSlot != null)
                        playerHealth = charManager.ActiveSlot.health;
                }
            }

            if (healthFillImage != null)
            {
                fillRect = healthFillImage.GetComponent<RectTransform>();
                if (fillRect != null)
                    fillRect.pivot = new Vector2(0f, 0.5f);
            }

            UpdateBar();
        }

        void Update()
        {
            // Nếu PlayerHUDController đã quản lý thanh HUD này thì nhường quyền điều khiển để tránh nhấp nháy
            if (GetComponentInParent<PlayerHUDController>() != null) return;

            if (playerHealth == null)
            {
                var charManager = Game.CharacterSystem.CharacterManager.Instance;
                if (charManager != null && charManager.ActiveSlot != null)
                    playerHealth = charManager.ActiveSlot.health;
                return;
            }
            UpdateBar();
        }

        void UpdateBar()
        {
            if (playerHealth == null) return;

            int maxHp = playerHealth.maxHealth > 0 ? playerHealth.maxHealth : 100;
            int current = playerHealth.CurrentHealth;

            float ratio = (float)current / maxHp;
            if (float.IsNaN(ratio) || float.IsInfinity(ratio)) ratio = 1f;
            ratio = Mathf.Clamp01(ratio);

            if (healthFillImage != null)
            {
                if (useImageFill)
                {
                    healthFillImage.fillAmount = ratio;
                }
                else if (fillRect != null)
                {
                    fillRect.localScale = new Vector3(ratio, 1f, 1f);
                }
            }

            if (healthText != null)
            {
                healthText.text = $"{current} / {maxHp}";
            }
        }
    }
}
