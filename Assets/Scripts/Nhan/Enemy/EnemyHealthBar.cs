using UnityEngine;
using UnityEngine.UI;

namespace Nhan
{
    /// <summary>
    /// Gắn vào root của Skeleton Enemy prefab / Quái vật.
    /// Đọc EnemyHealth và cập nhật thanh máu World-Space phía trên đầu quái.
    /// ĐƯỢC CHỈNH CHUẨN: Thanh máu trừ từ PHẢI về TRÁI (nguồn cố định bên trái, rút ngắn ở bên phải).
    /// </summary>
    public class EnemyHealthBar : MonoBehaviour
    {
        [Header("References — kéo vào trong Inspector")]
        [Tooltip("Kéo EnemyHealthBarCanvas vào đây")]
        public Canvas healthBarCanvas;

        [Tooltip("Kéo HPFill (Image) vào đây")]
        public Image fillImage;

        [Header("Vị trí thanh máu")]
        public Vector3 offset = new Vector3(0f, 1.2f, 0f);

        [Header("Màu sắc theo % máu")]
        public Color highColor = new Color(0.2f, 0.9f, 0.2f);  // Xanh lá (> 50%)
        public Color midColor  = new Color(1.0f, 0.8f, 0.0f);  // Vàng    (25–50%)
        public Color lowColor  = new Color(0.9f, 0.1f, 0.1f);  // Đỏ      (< 25%)

        private EnemyHealth enemyHealth;
        private Transform   barTransform;
        private Camera      mainCam;

        void Awake()
        {
            enemyHealth  = GetComponent<EnemyHealth>();
            barTransform = healthBarCanvas != null ? healthBarCanvas.transform : null;
            mainCam      = Camera.main;

            if (healthBarCanvas != null && healthBarCanvas.sortingOrder < 20)
                healthBarCanvas.sortingOrder = 20;

            SetupRightToLeftFill();
        }

        private void SetupRightToLeftFill()
        {
            if (fillImage != null)
            {
                if (fillImage.type == Image.Type.Filled)
                {
                    fillImage.fillMethod = Image.FillMethod.Horizontal;
                    fillImage.fillOrigin = (int)Image.OriginHorizontal.Left; // Mép gốc cố định ở TRÁI, trừ từ PHẢI sang TRÁI
                }
                else
                {
                    RectTransform rt = fillImage.GetComponent<RectTransform>();
                    if (rt != null)
                        rt.pivot = new Vector2(0f, 0.5f); // Pivot bên trái -> Scale co rút từ phải về trái
                }
            }
        }

        void LateUpdate()
        {
            if (enemyHealth == null || fillImage == null) return;

            // --- Vị trí: bám theo enemy + offset ---
            if (barTransform != null)
            {
                barTransform.position = transform.position + offset;

                // Trong game 2D, giữ thanh máu luôn song song mặt phẳng camera (tránh bị xoay nghiêng co nhỏ khi ở rìa màn hình)
                barTransform.rotation = mainCam != null ? mainCam.transform.rotation : Quaternion.identity;

                // Giữ thanh máu không bị lật ngược khi quái quay trái (localScale.x < 0)
                Vector3 ls = barTransform.localScale;
                float parentSign = transform.lossyScale.x < 0f ? -1f : 1f;
                ls.x = Mathf.Abs(ls.x) * parentSign;
                barTransform.localScale = ls;
            }

            // --- Cập nhật tỉ lệ máu ---
            int maxHp = enemyHealth.maxHealth > 0 ? enemyHealth.maxHealth : 100;
            float ratio = Mathf.Clamp01((float)enemyHealth.CurrentHealth / maxHp);

            // --- Cập nhật hướng co rút từ PHẢI về TRÁI ---
            if (fillImage.type == Image.Type.Filled)
            {
                fillImage.fillMethod = Image.FillMethod.Horizontal;
                fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
                fillImage.fillAmount = ratio;
            }
            else
            {
                RectTransform rt = fillImage.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.pivot = new Vector2(0f, 0.5f);
                    rt.localScale = new Vector3(ratio, 1f, 1f);
                }
            }

            // --- Đổi màu theo % máu ---
            if (ratio > 0.5f)
                fillImage.color = Color.Lerp(midColor, highColor, (ratio - 0.5f) * 2f);
            else
                fillImage.color = Color.Lerp(lowColor, midColor, ratio * 2f);

            // --- Ẩn khi enemy đã chết ---
            if (healthBarCanvas != null)
                healthBarCanvas.gameObject.SetActive(ratio > 0f);
        }
    }
}
