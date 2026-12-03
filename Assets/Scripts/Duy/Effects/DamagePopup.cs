using UnityEngine;
using TMPro;

namespace Duy
{
    /// <summary>
    /// ====================================================================================
    /// FLOATING DAMAGE POPUP — Số sát thương nảy lên từ quái/boss khi bị đánh
    /// ====================================================================================
    /// Script này gắn lên một GameObject chứa TextMeshPro (World Space).
    /// Khi được tạo ra, số sát thương sẽ:
    ///   1. Bay lên trên (moveSpeed)
    ///   2. Phình to rồi thu nhỏ nếu là Crit (hiệu ứng Pop)
    ///   3. Mờ dần (Fade out) và tự hủy
    ///
    /// CÁCH DÙNG: Gọi DamagePopup.Create(...) từ bất kỳ đâu.
    /// ====================================================================================
    /// </summary>
    public class DamagePopup : MonoBehaviour
    {
        // ── CÀI ĐẶT CHUNG ──
        private static GameObject prefabInstance; // Cache prefab (tạo 1 lần)

        private TextMeshPro textMesh;
        private float disappearTimer;
        private float disappearTimerMax;
        private Color textColor;
        private Vector3 moveVector;

        // Tốc độ bay lên
        private float moveSpeed = 2.0f;
        // Giảm tốc dần
        private float moveDeceleration = 4.0f;

        // Pop effect cho Crit
        private bool isCrit = false;
        private float popTimer = 0f;
        private float popDuration = 0.15f;
        private float popStartScale;
        private float popEndScale;

        /// <summary>
        /// HÀM STATIC CHÍNH — Tạo damage popup tại vị trí trong thế giới.
        /// </summary>
        /// <param name="position">Vị trí world space (thường là transform.position của quái)</param>
        /// <param name="damageAmount">Số sát thương</param>
        /// <param name="isCritical">Có phải bạo kích không?</param>
        /// <param name="isDot">Có phải sát thương theo thời gian (Lửa/Độc) không?</param>
        public static DamagePopup Create(Vector3 position, int damageAmount, bool isCritical = false, bool isDot = false)
        {
            // Tạo GameObject mới
            GameObject damagePopupObj = new GameObject("DamagePopup");

            // Thêm offset ngẫu nhiên nhỏ để các số không chồng lên nhau
            float randomOffsetX = Random.Range(-0.3f, 0.3f);
            float randomOffsetY = Random.Range(0f, 0.3f);
            damagePopupObj.transform.position = position + new Vector3(randomOffsetX, 0.8f + randomOffsetY, 0f);

            // Thêm TextMeshPro component
            TextMeshPro tmp = damagePopupObj.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.sortingOrder = 200; // Luôn hiện trên mọi thứ

            // Thêm DamagePopup script
            DamagePopup popup = damagePopupObj.AddComponent<DamagePopup>();
            popup.Setup(damageAmount, isCritical, isDot, tmp);

            return popup;
        }

        internal static void CreateReaction(Vector3 position, string name)
        {
            var obj = new GameObject("ReactionPopup");
            obj.transform.position = position + Vector3.up * 1.38f;
            var text = obj.AddComponent<TextMeshPro>();
            var font = Resources.Load<GameDHN.Story.AnTroTanAssets>("AnTroTan")?.font;
            if (font) text.font = font;
            text.text = name;
            text.fontSize = 4.7f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.sortingOrder = 201;
            text.outlineColor = new Color32(45, 28, 22, 255);
            text.outlineWidth = .24f;
            var popup = obj.AddComponent<DamagePopup>();
            popup.textMesh = text;
            popup.textColor = new Color32(255, 222, 159, 255);
            text.color = popup.textColor;
            popup.disappearTimer = popup.disappearTimerMax = .92f;
            popup.moveVector = Vector3.up * 1.25f;
        }

        private void Setup(int damageAmount, bool isCritical, bool isDot, TextMeshPro tmp)
        {
            textMesh = tmp;
            isCrit = isCritical;

            // ── PHÂN LOẠI SÁT THƯƠNG ──
            if (isCritical)
            {
                // ★ CRIT: Màu đỏ-cam, to, có hiệu ứng Pop
                textMesh.text = damageAmount.ToString() + "!";
                textMesh.fontSize = 8f;
                textColor = new Color(1f, 0.2f, 0.1f, 1f); // Đỏ rực
                disappearTimerMax = 1.0f;

                // Pop effect settings
                popStartScale = 1.8f;
                popEndScale = 1.0f;
                transform.localScale = Vector3.one * popStartScale;

                // Outline cho nổi bật
                textMesh.outlineWidth = 0.3f;
                textMesh.outlineColor = new Color32(80, 0, 0, 255);
            }
            else if (isDot)
            {
                // ★ DOT: Nhỏ gọn, màu xanh lá (Độc) hoặc cam tối (Lửa)
                textMesh.text = damageAmount.ToString();
                textMesh.fontSize = 4.5f;
                textColor = new Color(0.6f, 1f, 0.3f, 1f); // Xanh lá sáng
                disappearTimerMax = 0.7f;

                transform.localScale = Vector3.one * 0.8f;

                textMesh.outlineWidth = 0.2f;
                textMesh.outlineColor = new Color32(0, 60, 0, 200);
            }
            else
            {
                // ★ NORMAL: Màu trắng/vàng nhạt, kích thước chuẩn
                textMesh.text = damageAmount.ToString();
                textMesh.fontSize = 6f;
                textColor = new Color(1f, 1f, 0.8f, 1f); // Trắng hơi vàng
                disappearTimerMax = 0.8f;

                transform.localScale = Vector3.one;

                textMesh.outlineWidth = 0.25f;
                textMesh.outlineColor = new Color32(40, 30, 0, 220);
            }

            textMesh.color = textColor;
            disappearTimer = disappearTimerMax;

            // Hướng bay: lên trên, hơi lệch trái-phải ngẫu nhiên
            float randomXDir = Random.Range(-0.5f, 0.5f);
            moveVector = new Vector3(randomXDir, 1f, 0f) * moveSpeed;
        }

        void Update()
        {
            // ── DI CHUYỂN LÊN TRÊN ──
            transform.position += moveVector * Time.deltaTime;

            // Giảm tốc dần
            moveVector -= moveVector * moveDeceleration * Time.deltaTime;

            // ── HIỆU ỨNG POP (Chỉ cho Crit) ──
            if (isCrit && popTimer < popDuration)
            {
                popTimer += Time.deltaTime;
                float t = popTimer / popDuration;
                // Ease-out: Thu nhỏ nhanh từ to xuống bình thường
                float easeOut = 1f - Mathf.Pow(1f - t, 3f);
                float currentScale = Mathf.Lerp(popStartScale, popEndScale, easeOut);
                transform.localScale = Vector3.one * currentScale;
            }

            // ── ĐẾM NGƯỢC & MỜ DẦN ──
            disappearTimer -= Time.deltaTime;

            if (disappearTimer < disappearTimerMax * 0.5f)
            {
                // Nửa cuối thời gian: bắt đầu mờ dần
                float fadeRatio = disappearTimer / (disappearTimerMax * 0.5f);
                textColor.a = Mathf.Clamp01(fadeRatio);
                textMesh.color = textColor;

                // Thu nhỏ nhẹ khi gần biến mất
                float shrink = Mathf.Lerp(0.6f, 1f, fadeRatio);
                if (!isCrit || popTimer >= popDuration)
                {
                    transform.localScale = Vector3.one * shrink * (isCrit ? popEndScale : 1f);
                }
            }

            if (disappearTimer <= 0f)
            {
                Destroy(gameObject);
            }
        }
    }
}
