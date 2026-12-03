using UnityEngine;
using System.Collections; // THIẾU DÒNG NÀY SẼ GÂY LỖI IEnumerator

namespace Dat
{

public class PlayerInvincibility : MonoBehaviour
{
    [Header("Settings")]
    public float duration = 1.5f;        // Thời gian bất tử
    public float blinkInterval = 0.1f;  // Tốc độ nhấp nháy
    
    [Header("References")]
    public SpriteRenderer spriteRenderer;

    public bool isInvincible { get; private set; }

    void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
    }

    // Coroutine xử lý trạng thái bất tử và hiệu ứng nhấp nháy
    public IEnumerator BecomeInvincible()
    {
        isInvincible = true;

        // Bỏ qua va chạm giữa Layer 6 (Player) và Layer 7 (Enemy)
        // Hãy đảm bảo bạn đã đặt đúng Layer trong Unity Project Settings
        Physics2D.IgnoreLayerCollision(6, 7, true);

        float timer = 0;
        while (timer < duration)
        {
            // Hiệu ứng nhấp nháy bằng cách đổi độ trong suốt (Alpha)
            spriteRenderer.color = new Color(1, 1, 1, 0.2f); 
            yield return new WaitForSeconds(blinkInterval);
            
            spriteRenderer.color = Color.white;
            yield return new WaitForSeconds(blinkInterval);
            
            timer += blinkInterval * 2;
        }

        // Bật lại va chạm sau khi hết thời gian
        Physics2D.IgnoreLayerCollision(6, 7, false);
        isInvincible = false;
    }
}

} // end namespace Dat