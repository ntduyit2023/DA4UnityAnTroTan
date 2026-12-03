using UnityEngine; // THIẾU DÒNG NÀY SẼ GÂY LỖI MonoBehaviour, Animator...

namespace Dat
{

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;
    private int currentHealth;
    public bool isDead = false; // Cờ kiểm tra trạng thái tóm tắt
    
    private Animator anim;
    private PlayerInvincibility invincibility;

    void Start()
    {
        currentHealth = maxHealth;
        anim = GetComponent<Animator>();
        invincibility = GetComponent<PlayerInvincibility>();
        
        if (invincibility == null)
        {
            Debug.LogWarning("Bạn chưa gắn script PlayerInvincibility vào nhân vật!");
        }
    }

    public void TakeDamage(int damage)
    {
        // Nếu nhân vật đã chết thì phớt lờ hoàn toàn các sát thương thừa
        if (isDead) return;

        // Nếu đang bất tử thì không nhận sát thương
        if (invincibility != null && invincibility.isInvincible) return;

        currentHealth -= damage;
        
        // Kích hoạt animation bị thương (Trigger 'hit' trong Animator)
        if (anim != null) anim.SetTrigger("hit");

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            // Nếu chưa chết thì bắt đầu trạng thái bất tử tạm thời
            if (invincibility != null) StartCoroutine(invincibility.BecomeInvincible());
        }
    }

    void Die()
    {
        isDead = true; // Bật cờ chết
        
        if (anim != null) anim.SetBool("isDead", true);
        
        // Tắt điều khiển để người chơi không di chuyển được khi đã chết
        if (GetComponent<PlayerController>() != null)
            GetComponent<PlayerController>().enabled = false;
            
        if (GetComponent<Rigidbody2D>() != null)
        {
            GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            GetComponent<Rigidbody2D>().simulated = false; // Tắt hoàn toàn vật lý: Trọng lực và cả lực va đụng
        }
        
        // --- XÓA TARGET VÀ CHẶN SÁT THƯƠNG ---
        // Gỡ bỏ chữ "Player" của nhân vật để hàm đuổi theo của quái mất phương hướng
        gameObject.tag = "Untagged";
        
        // Tự chuyển mình về lớp mặt đất bình thường để né lưới đánh của quái 
        // (Quái thường vung kiếm qué sát thương ở lớp kẹp với Layer "Player")
        gameObject.layer = 0; 

        Debug.Log("Player has died!");
    }
}

} // end namespace Dat