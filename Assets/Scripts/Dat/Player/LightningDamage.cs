using UnityEngine;

namespace Dat
{

public class LightningDamage : MonoBehaviour
{
    [HideInInspector]
    public int damageAmount; // Sát thương sẽ được PlayerCombat tự động truyền vào
    
    [Header("Damage Settings")]
    public float damageRadius = 1.2f; // Bán kính giật lây
    public LayerMask enemyLayer; // Chọn Layer của quái vật (vd: Enemy)

    [Header("Effect Settings")]
    public float lifetime = 1f; // Tự xóa Object sau thời gian này (tránh nặng game)

    void Start()
    {
        // Tự động gây damage sau 0.25s (khớp với đỉnh animation sét đánh xuống)
        // Không cần Animation Event nữa — đảm bảo luôn chạy
        StartCoroutine(AutoDamage());
        Destroy(gameObject, lifetime);
    }

    System.Collections.IEnumerator AutoDamage()
    {
        yield return new WaitForSeconds(0.25f);
        CauseDamage();
    }

    // Có thể vẫn gọi từ Animation Event nếu muốn timing chính xác hơn
    public void CauseDamage()
    {
        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(transform.position, damageRadius, enemyLayer);

        Debug.Log($"[LightningDamage-Dat] Sét tại {transform.position}, radius={damageRadius}, layer={enemyLayer.value} → Hit {hitEnemies.Length} collider(s)");

        foreach (Collider2D enemy in hitEnemies)
        {
            bool dealtDamage = false;

            // Dat.EnemyHealth (ưu tiên, cùng namespace)
            EnemyHealth health = enemy.GetComponent<EnemyHealth>();
            if (health == null) health = enemy.GetComponentInParent<EnemyHealth>();

            // Fallback: Nhan.EnemyHealth
            Nhan.EnemyHealth nhanHealth = null;
            if (health == null)
            {
                nhanHealth = enemy.GetComponent<Nhan.EnemyHealth>();
                if (nhanHealth == null) nhanHealth = enemy.GetComponentInParent<Nhan.EnemyHealth>();
            }

            if (health != null)
            {
                health.TakeDamage(damageAmount);
                Debug.Log($"[LightningDamage-Dat] Gây {damageAmount} sát thương cho {enemy.name} (Dat.EnemyHealth)!");
                dealtDamage = true;
            }
            else if (nhanHealth != null)
            {
                nhanHealth.TakeDamage(damageAmount);
                Debug.Log($"[LightningDamage-Dat] Gây {damageAmount} sát thương cho {enemy.name} (Nhan.EnemyHealth)!");
                dealtDamage = true;
            }

            BossHealth bossHealth = enemy.GetComponent<BossHealth>();
            if (bossHealth == null) bossHealth = enemy.GetComponentInParent<BossHealth>();
            if (bossHealth != null)
            {
                bossHealth.TakeDamage(damageAmount);
                Debug.Log($"[LightningDamage-Dat] Gây {damageAmount} sát thương cho Boss {enemy.name}!");
                dealtDamage = true;
            }

            if (!dealtDamage)
                Debug.LogWarning($"[LightningDamage-Dat] {enemy.name} không có EnemyHealth hay BossHealth!");
        }

        if (hitEnemies.Length == 0)
            Debug.Log($"[LightningDamage-Dat] Không trúng ai — kiểm tra enemyLayer có được set không?");
    }

    // Vẽ vòng vàng hỗ trợ bạn căn chỉnh bán kính nổ
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, damageRadius);
    }
}

} // end namespace Dat
