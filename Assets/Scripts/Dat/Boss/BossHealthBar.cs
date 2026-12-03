using UnityEngine;
using UnityEngine.UI;

namespace Dat
{
/// <summary>
/// Gắn vào root của Boss prefab.
/// Đọc BossHealth và cập nhật thanh máu World-Space phía trên đầu.
/// Không thay đổi bất kỳ logic nào của BossHealth.
/// </summary>
public class BossHealthBar : MonoBehaviour
{
    [Header("References — kéo vào trong Inspector")]
    [Tooltip("Kéo BossHealthBarCanvas vào đây")]
    public Canvas healthBarCanvas;

    [Tooltip("Kéo HPFill (Image - Filled) vào đây")]
    public Image fillImage;

    [Header("Vị trí thanh máu")]
    public Vector3 offset = new Vector3(0f, 2.2f, 0f);

    [Header("Màu sắc theo % máu")]
    public Color highColor = new Color(0.2f, 0.9f, 0.2f);  // Xanh lá (> 50%)
    public Color midColor  = new Color(1.0f, 0.7f, 0.0f);  // Cam     (25–50%)
    public Color lowColor  = new Color(0.9f, 0.1f, 0.1f);  // Đỏ      (< 25%)

    private BossHealth bossHealth;
    private Transform  barTransform;
    private Camera     mainCam;

    void Awake()
    {
        bossHealth   = GetComponent<BossHealth>();
        barTransform = healthBarCanvas != null ? healthBarCanvas.transform : null;
        mainCam      = Camera.main;
    }

    void LateUpdate()
    {
        if (bossHealth == null || fillImage == null) return;

        // --- Vị trí: bám theo boss + offset ---
        if (barTransform != null)
        {
            barTransform.position = transform.position + offset;

            // Trong game 2D, không cần xoay Canvas (Billboard) vì camera là Orthographic
            // Nếu xoay có thể làm Canvas bị lật ngược (mất hình).
            if (barTransform.rotation != Quaternion.identity)
            {
                barTransform.rotation = Quaternion.identity;
            }
        }

        // --- Cập nhật thanh ---
        float ratio = Mathf.Clamp01((float)bossHealth.CurrentHealth / bossHealth.maxHealth);
        fillImage.fillAmount = ratio;

        // --- Đổi màu theo % ---
        if (ratio > 0.5f)
            fillImage.color = Color.Lerp(midColor, highColor, (ratio - 0.5f) * 2f);
        else
            fillImage.color = Color.Lerp(lowColor, midColor, ratio * 2f);

        // --- Ẩn khi boss chết ---
        if (healthBarCanvas != null)
            healthBarCanvas.gameObject.SetActive(!bossHealth.isDead);
    }
}

} // end namespace Dat
