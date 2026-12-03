using UnityEngine;

namespace Dat
{

public class EnemyCombat : MonoBehaviour
{
    public Transform attackPoint;
    public float attackRange = 0.6f;
    public LayerMask playerLayer;
    public int damage = 10;
    public float attackCooldown = 2f;
    public float attackFreezeTime = 0.5f; // Add this
    
    private float lastAttackTime;
    private float unlockMovementTime; // Add this
    private Animator anim;

    void Awake() => anim = GetComponent<Animator>();

    public bool CanAttack() => Time.time >= lastAttackTime + attackCooldown;
    
    // Tùy chọn giữ lại hàm cũ nếu có nơi khác sử dụng
    public bool CanAttack(float dist) => dist <= attackRange && Time.time >= lastAttackTime + attackCooldown;

    public bool IsAttacking() => Time.time < unlockMovementTime;

    public void Attack()
    {
        lastAttackTime = Time.time;
        unlockMovementTime = Time.time + attackFreezeTime;
        anim.SetTrigger("attack");
        
        // Phát âm thanh vung vũ khí của Enemy ngay khi bắt đầu tấn công
        GetComponent<Ha.EnemySoundController>()?.PlayEnemySwingSound();
    }

    public void ResetAttackCooldown()
    {
        lastAttackTime = Time.time;
    }

    // Gọi bằng Animation Event
    public void EnemyTriggerHitbox()
    {
        Debug.Log("Enemy đang kiểm tra hitbox quét trúng Player...");
        Collider2D[] hits = Physics2D.OverlapCircleAll(attackPoint.position, attackRange, playerLayer);
        
        foreach (Collider2D hit in hits)
        {
            PlayerHealth health = hit.GetComponent<PlayerHealth>();
            if (health == null) health = hit.GetComponentInParent<PlayerHealth>();

            if (health != null)
            {
                health.TakeDamage(damage);
                Debug.Log($"Đã gây {damage} sát thương cho Player!");
                break; // Chỉ đánh 1 mục tiêu (hoặc bỏ break nếu muốn đánh nhiều người)
            }
        }

        if (hits.Length == 0)
        {
            Debug.Log("Hitbox không chạm vào Layer của Player (Kiểm tra lại PlayerLayer trong Inspector hoặc tầm đánh Attack Range).");
        }
    }
}

} // end namespace Dat