using UnityEngine;
using Nhan;

namespace Duy
{
    /// <summary>
    /// Script gắn vào Prefab Tia Sét (Lightning) của Skill 2 (Phù Thủy / Kiếm Sĩ / Cung Thủ).
    /// Tự động gây sát thương diện rộng cho tất cả quái vật trong bán kính.
    /// </summary>
    public class LightningDamage : MonoBehaviour
    {
        [HideInInspector]
        public int damageAmount = 60; // Sát thương mặc định nếu chưa gán
        
        [Header("Damage Settings")]
        public float damageRadius = 2.0f; // Bán kính nổ sét
        public LayerMask enemyLayer; // Layer quái vật

        [Header("Effect Settings")]
        public float lifetime = 1.2f;

        private bool hasDealtDamage = false;

        void Start()
        {
            StartCoroutine(AutoDamage());
            Destroy(gameObject, lifetime);
        }

        System.Collections.IEnumerator AutoDamage()
        {
            yield return new UnityEngine.WaitForSeconds(0.1f);
            CauseDamage();
        }

        public void CauseDamage()
        {
            if (hasDealtDamage) return;
            hasDealtDamage = true;

            if (damageAmount <= 0) damageAmount = 60;
            if (damageRadius <= 0f) damageRadius = 2.0f;

            Collider2D[] hitEnemies;
            if (enemyLayer.value != 0)
            {
                hitEnemies = Physics2D.OverlapCircleAll(transform.position, damageRadius, enemyLayer);
            }
            else
            {
                hitEnemies = Physics2D.OverlapCircleAll(transform.position, damageRadius);
            }

            foreach (Collider2D enemy in hitEnemies)
            {
                if (enemy.CompareTag("Player") || enemy.gameObject.name.Contains("Player")) continue;

                EnemyHealth health = enemy.GetComponent<EnemyHealth>();
                if (health == null) health = enemy.GetComponentInParent<EnemyHealth>();
                if (health != null)
                {
                    health.TakeDamage(damageAmount);
                    Debug.Log($"[LightningDamage] Sét nện gây {damageAmount} sát thương cho Quái {enemy.name}");

                    if (SkillTreeManager.Instance != null)
                    {
                        Sprite[] elemSprites = SkillTreeManager.Instance.GetActiveElementalEffectSprites();
                        if (elemSprites != null)
                        {
                            SkillEffectOnHit.SpawnEffect(health.transform, elemSprites);
                        }
                    }
                }
                else
                {
                    Dat.EnemyHealth datHealth = enemy.GetComponent<Dat.EnemyHealth>() ?? enemy.GetComponentInParent<Dat.EnemyHealth>();
                    if (datHealth != null)
                    {
                        datHealth.TakeDamage(damageAmount);
                        Debug.Log($"[LightningDamage] Sét nện gây {damageAmount} sát thương cho Quái {enemy.name} (Dat.EnemyHealth)");
                    }
                }

                global::BossHealth bossHealth = enemy.GetComponent<global::BossHealth>();
                if (bossHealth == null) bossHealth = enemy.GetComponentInParent<global::BossHealth>();
                if (bossHealth != null)
                {
                    bossHealth.TakeDamage(damageAmount);
                    Debug.Log($"[LightningDamage] Sét nện gây {damageAmount} sát thương cho Boss {enemy.name}");

                    if (SkillTreeManager.Instance != null)
                    {
                        Sprite[] elemSprites = SkillTreeManager.Instance.GetActiveElementalEffectSprites();
                        if (elemSprites != null)
                        {
                            SkillEffectOnHit.SpawnEffect(bossHealth.transform, elemSprites);
                        }
                    }
                }
                else
                {
                    Dat.BossHealth datBossHealth = enemy.GetComponent<Dat.BossHealth>() ?? enemy.GetComponentInParent<Dat.BossHealth>();
                    if (datBossHealth != null)
                    {
                        datBossHealth.TakeDamage(damageAmount);
                        Debug.Log($"[LightningDamage] Sét nện gây {damageAmount} sát thương cho Boss {enemy.name} (Dat.BossHealth)");
                    }
                }
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, damageRadius);
        }
    }
}

namespace Nhan
{
    // Kế thừa tương thích ngược với Prefab cũ đã gán Assembly-CSharp::Nhan.LightningDamage
    public class LightningDamage : Duy.LightningDamage {}
}

