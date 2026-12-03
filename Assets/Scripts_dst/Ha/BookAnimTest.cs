using UnityEngine;

namespace Ha
{
    /// <summary>
    /// Script TEST animation quyển sách — GẮN VÀO GameObject "UpgradeBook".
    /// Dùng các phím E, Q, R, G để test animation trong Play Mode.
    /// → XÓA SCRIPT NÀY sau khi test xong, sẽ thay bằng BookUpgrade.cs chính thức.
    /// </summary>
    public class BookAnimTest : MonoBehaviour
    {
        private Animator anim;

        void Start()
        {
            anim = GetComponent<Animator>();

            if (anim == null)
            {
                Debug.LogError("[BookAnimTest] Không tìm thấy Animator trên GameObject này! " +
                               "Hãy đảm bảo đã gắn Animator Controller vào.");
            }
            else
            {
                Debug.Log("═══════════════════════════════════════════");
                Debug.Log("📖 HƯỚNG DẪN TEST ANIMATION SÁCH:");
                Debug.Log("  E  → Mở / Đóng sách");
                Debug.Log("  Q  → Lật trang sang trái (khi sách đang mở)");
                Debug.Log("  R  → Lật trang sang phải (khi sách đang mở)");
                Debug.Log("  G  → Bật / Tắt hiệu ứng glow");
                Debug.Log("═══════════════════════════════════════════");
            }
        }

        void Update()
        {
            if (anim == null) return;

            // ─── Nhấn E: Mở / Đóng sách ───
            if (Input.GetKeyDown(KeyCode.E))
            {
                bool isOpen = anim.GetBool("isOpen");
                anim.SetBool("isOpen", !isOpen);
                Debug.Log(isOpen ? "📕 Đóng sách" : "📖 Mở sách");
            }

            // ─── Nhấn Q: Lật trang trái (chỉ khi sách đang mở) ───
            if (Input.GetKeyDown(KeyCode.Q))
            {
                if (anim.GetBool("isOpen"))
                {
                    anim.SetTrigger("turnLeft");
                    Debug.Log("◀ Lật trang sang trái");
                }
                else
                {
                    Debug.LogWarning("⚠ Sách đang đóng — nhấn E mở trước rồi mới lật trang được!");
                }
            }

            // ─── Nhấn R: Lật trang phải (chỉ khi sách đang mở) ───
            if (Input.GetKeyDown(KeyCode.R))
            {
                if (anim.GetBool("isOpen"))
                {
                    anim.SetTrigger("turnRight");
                    Debug.Log("▶ Lật trang sang phải");
                }
                else
                {
                    Debug.LogWarning("⚠ Sách đang đóng — nhấn E mở trước rồi mới lật trang được!");
                }
            }

            // ─── Nhấn G: Bật / Tắt hiệu ứng glow ───
            if (Input.GetKeyDown(KeyCode.G))
            {
                bool canUpgrade = anim.GetBool("canUpgrade");
                anim.SetBool("canUpgrade", !canUpgrade);
                Debug.Log(canUpgrade ? "💡 Tắt glow" : "✨ Bật glow — sách nhấp nháy!");
            }
        }
    }
}
