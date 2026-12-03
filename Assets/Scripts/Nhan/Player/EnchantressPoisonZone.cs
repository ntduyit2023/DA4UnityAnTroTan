using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Duy;

namespace Nhan
{
    /// <summary>
    /// ====================================================================================
    /// BÃI ĐỘC ĐẦM LẦY (ENCHANTRESS POISON ZONE) — SKILL 2 (X) CỦA PHÁP SƯ
    /// ====================================================================================
    /// Tạo ra một bãi độc tĩnh trên mặt đất tại vị trí kẻ địch hoặc phía trước nhân vật.
    /// Gây sát thương ban đầu và duy trì sát thương độc theo chu kỳ (tick), đồng thời
    /// gắn debuff Độc (Poison: giảm giáp + DoT) lên tất cả kẻ địch đứng trong vùng.
    /// ====================================================================================
    /// </summary>
    public class EnchantressPoisonZone : MonoBehaviour
    {
        [Header("=== THÔNG SỐ VÙNG ĐỘC ===")]
        public float duration = 3.5f;
        public float tickInterval = 0.5f;
        public Vector2 zoneSize = new Vector2(2.2f, 1.0f);
        public LayerMask enemyLayers = 512; // Layer 9 (Enemy)

        [Header("=== THÔNG SỐ SÁT THƯƠNG ===")]
        public int damagePerTick = 15;
        public float critChance = 0f;
        public float armorPierce = 0f;
        public float lifesteal = 0f;
        public bool isElemental = true;

        private PlayerCombat ownerCombat;
        private PlayerHealth ownerHealth;
        private SpriteRenderer visualRenderer;
        private Coroutine poisonCoroutine;
        private bool isInitialized = false;
        private readonly HashSet<Transform> markedTargets = new HashSet<Transform>();

        void Awake()
        {
            // Tìm SpriteRenderer trên child hoặc chính nó
            visualRenderer = GetComponentInChildren<SpriteRenderer>();
            if (visualRenderer != null)
            {
                visualRenderer.enabled = true;
                visualRenderer.sortingOrder = 1; // Hiển thị trên nền đất
            }

            // Vô hiệu hóa PlayerMagicOrb nếu còn sót để không bị bay ngang
            PlayerMagicOrb orb = GetComponent<PlayerMagicOrb>();
            if (orb != null)
            {
                Destroy(orb);
            }

            // Cố định Rigidbody để không trượt hay bị lực đẩy vật lý
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.constraints = RigidbodyConstraints2D.FreezeAll;
            }
        }

        public void Initialize(PlayerCombat owner, int totalDamage, float zoneDuration = 3.5f, float interval = 0.5f, float crit = 0f, float pierce = 0f, float ls = 0f, bool elemental = true)
        {
            ownerCombat = owner;
            if (ownerCombat != null)
            {
                ownerHealth = ownerCombat.GetComponent<PlayerHealth>();
                enemyLayers = ownerCombat.TargetLayers;
            }

            isElemental = elemental;
            duration = zoneDuration;
            tickInterval = Mathf.Max(0.2f, interval);

            if (isElemental)
            {
                // Khi có nguyên tố Độc: Chia đều sát thương thành các nhịp DoT rút máu
                int totalTicks = Mathf.Max(1, Mathf.RoundToInt(duration / tickInterval));
                damagePerTick = Mathf.Max(5, Mathf.RoundToInt((float)totalDamage / totalTicks));
            }
            else
            {
                // Khi CHƯA có nguyên tố Độc: Gây sát thương 1 lần duy nhất khi vừa đặt bãi độc
                damagePerTick = totalDamage;
            }

            critChance = crit;
            armorPierce = pierce;
            lifesteal = ls;

            isInitialized = true;
        }

        void Start()
        {
            if (!isInitialized)
            {
                // Fallback nếu spawn trực tiếp
                damagePerTick = 20;
            }

            poisonCoroutine = StartCoroutine(PoisonDamageRoutine());
        }

        private Vector3 GetZoneWorldCenter()
        {
            // Nếu có child PoisonZone_Visual thì lấy tâm theo visual đó, nhô nhẹ lên theo scale để bao trọn vùng chân quái đứng trên bãi độc
            Transform visualChild = transform.Find("PoisonZone_Visual");
            Vector3 basePos = visualChild != null ? visualChild.position : transform.position;
            float offsetY = 0.4f * transform.localScale.y;
            return basePos + new Vector3(0f, offsetY > 0.05f ? offsetY : 0.28f, 0f);
        }

        private IEnumerator PoisonDamageRoutine()
        {
            // 1. Nhịp đầu tiên khi bãi độc vừa bộc phát (sát thương ban đầu)
            DealDamageInZone(damagePerTick, isInitialBurst: true);

            // Nếu CHƯA học nguyên tố Độc: chỉ gây sát thương 1 lần duy nhất ở trên, sau đó mờ dần và biến mất
            if (!isElemental)
            {
                yield return new WaitForSeconds(0.6f);
                yield return StartCoroutine(FadeOutAndDestroy(0.35f));
                yield break;
            }

            // Nếu ĐÃ học nguyên tố Độc: duy trì sát thương rút máu theo từng nhịp (DoT) và gắn debuff Độc
            float elapsed = 0f;
            while (elapsed < duration)
            {
                yield return new WaitForSeconds(tickInterval);
                elapsed += tickInterval;

                if (elapsed < duration)
                {
                    DealDamageInZone(damagePerTick, isInitialBurst: false);
                }
            }

            // 2. Mờ dần rồi tự hủy khi hết thời gian tồn tại
            yield return StartCoroutine(FadeOutAndDestroy(0.35f));
        }

        private void DealDamageInZone(int baseDamage, bool isInitialBurst)
        {
            Vector3 center = GetZoneWorldCenter();
            Collider2D[] hitEnemies = Physics2D.OverlapBoxAll(center, zoneSize, 0f, enemyLayers.value != 0 ? enemyLayers : ~0);

            if (hitEnemies == null || hitEnemies.Length == 0) return;

            // Tính sát thương có kèm bạo kích và xuyên giáp
            int finalDamage = baseDamage;
            bool isCrit = false;

            if (armorPierce > 0f)
            {
                finalDamage = Mathf.RoundToInt(finalDamage * (1f + armorPierce));
            }

            if (critChance > 0f && UnityEngine.Random.value < critChance)
            {
                finalDamage = Mathf.RoundToInt(finalDamage * 1.5f);
                isCrit = true;
            }

            HashSet<GameObject> hitTargets = new HashSet<GameObject>();
            int totalDamageDealt = 0;

            foreach (Collider2D col in hitEnemies)
            {
                if (col == null) continue;
                if (col.CompareTag("Player") || (ownerCombat != null && col.gameObject == ownerCombat.gameObject)) continue;

                var target = StatusEffectReceiver.EnemyRoot(col);
                if (!target || !hitTargets.Add(target.gameObject) || SkillEffectOnHit.IsTargetDead(target)) continue;

                var receiver = StatusEffectReceiver.For(target);
                bool firstContact = markedTargets.Add(target);
                var reaction = firstContact
                    ? receiver.PrepareHit(ElementType.Poison, ownerCombat)
                    : StatusEffectReceiver.Reaction.None;
                if (target.TryGetComponent<EnemyHealth>(out var enemy))
                    enemy.TakeDamage(finalDamage, isCrit, false);
                else if (target.TryGetComponent<Dat.EnemyHealth>(out var datEnemy))
                    datEnemy.TakeDamage(finalDamage, isCrit, false);
                else if (target.TryGetComponent<global::BossHealth>(out var boss))
                    boss.TakeDamage(finalDamage, isCrit, false);
                else if (target.TryGetComponent<Dat.BossHealth>(out var datBoss))
                    datBoss.TakeDamage(finalDamage, isCrit, false);
                totalDamageDealt += finalDamage;
                if (reaction != StatusEffectReceiver.Reaction.None)
                    receiver.FinishHit(reaction, finalDamage);
                else if (firstContact && isElemental && !SkillEffectOnHit.IsTargetDead(target))
                    receiver.ApplyDebuff(ElementType.Poison, finalDamage);
            }

            // Hút máu (Lifesteal) từ tổng sát thương gây ra
            if (lifesteal > 0f && totalDamageDealt > 0 && ownerHealth != null)
            {
                int healAmount = Mathf.Max(1, Mathf.RoundToInt(totalDamageDealt * lifesteal));
                ownerHealth.Heal(healAmount);
            }
        }

        private IEnumerator FadeOutAndDestroy(float fadeTime)
        {
            if (visualRenderer != null)
            {
                Color startColor = visualRenderer.color;
                float elapsed = 0f;

                while (elapsed < fadeTime)
                {
                    elapsed += Time.deltaTime;
                    float alpha = Mathf.Lerp(startColor.a, 0f, elapsed / fadeTime);
                    visualRenderer.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
                    yield return null;
                }
            }

            Destroy(gameObject);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(GetZoneWorldCenter(), zoneSize);
        }
    }
}
