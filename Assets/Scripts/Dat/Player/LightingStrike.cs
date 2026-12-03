using UnityEngine;

namespace Dat
{

public class LightningStrike : MonoBehaviour
{
    public int damage = 60; // Sát thương của 1 tia sét
    public float lifetime = 0.5f; // Thời gian tồn tại của tia sét rồi tự mờ ảo biến đổi (vd 0.5 giây)

    void Start()
    {
        // Tia sét tự động tự hủy sau "lifetime" giây
        Destroy(gameObject, lifetime);
    }

    void OnTriggerEnter2D(Collider2D col)
    {
        // Khi tia sét chạm vào vật thể có gắn Tag là "Enemy" hoặc "Boss"
        if (col.CompareTag("Enemy") || col.CompareTag("Boss"))
        {
            EnemyHealth health = col.GetComponent<EnemyHealth>();
            if (health != null)
            {
                health.TakeDamage(damage); // Trừ máu quái
            }

            BossHealth bossHealth = col.GetComponent<BossHealth>();
            if (bossHealth != null)
            {
                bossHealth.TakeDamage(damage); // Trừ máu Boss
            }
        }
    }
}

} // end namespace Dat
