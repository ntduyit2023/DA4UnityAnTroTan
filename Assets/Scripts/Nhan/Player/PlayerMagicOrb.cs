using UnityEngine;
using Duy;

namespace Nhan
{
    /// <summary>
    /// PlayerMagicOrb / Arrow — Quản lý di chuyển và va chạm của Đạn Phép / Mũi Tên.
    /// Hỗ trợ xử lý cả va chạm Vật lý (OnCollisionEnter2D) lẫn Trigger (OnTriggerEnter2D).
    /// </summary>
    public class PlayerMagicOrb : MonoBehaviour
    {
        [Header("=== THÔNG SỐ ĐẠN / MŨI TÊN ===")]
        public float speed = 15f;
        public int damage = 20;
        public float lifetime = 4f;
        [Tooltip("Khoảng cách bay tối đa của đạn/mũi tên. Nếu > 0 sẽ tự tiêu hủy khi bay đủ quãng đường.")]
        public float maxTravelDistance = -1f;
        private Vector3 spawnPosition;

        [Header("=== HIỆU ỨNG VA CHẠM ===")]
        public GameObject hitEffectPrefab;
        public bool spawnHitEffect = true;
        public bool rotateToVelocity = false;
        public Color hitEffectColor = Color.white;

        [Header("=== HIỆU ỨNG SKILL DÍNH LÊN QUÁI ===")]
        public ElementType orbElement = ElementType.None;
        [Tooltip("Mảng Sprite hiệu ứng sẽ hiển thị trên quái khi bị đạn trúng (kéo các sprite vào đây)")]
        public Sprite[] skillEffectSprites;

        [Tooltip("Thời gian hiệu ứng tồn tại trên quái (giây)")]
        public float skillEffectDuration = 1.5f;

        [Tooltip("Kích thước hiệu ứng (scale)")]
        public float skillEffectScale = 0.8f;

        [Tooltip("Offset Y so với tâm quái — kéo lên trên ngực/đầu")]
        public float skillEffectOffsetY = 0.5f;

        [Tooltip("Chờ bao lâu (giây) trước khi bắt đầu mờ dần")]
        public float skillEffectFadeDelay = 0.3f;

        [Header("=== BONUS CHIẾN ĐẤU (TỪ SKILL TREE) ===")]
        public float critChance = 0f;
        public float armorPierce = 0f;
        public float lifesteal = 0f;
        public PlayerHealth ownerHealth;
        internal Game.Quests.QuestHit questHit;
        internal ElementType reactionElement;
        internal PlayerCombat reactionHero;

        private Rigidbody2D rb;
        private Vector2 moveDirection = Vector2.right;
        private bool hasHit = false;
        private readonly System.Collections.Generic.List<RaycastHit2D> sweepHits =
            new System.Collections.Generic.List<RaycastHit2D>();

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            if (rb == null)
            {
                rb = gameObject.AddComponent<Rigidbody2D>();
            }
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            spawnPosition = transform.position;
        }

        void Start()
        {
            spawnPosition = transform.position;
            Destroy(gameObject, lifetime);
        }

        public void SetDirection(Vector2 dir)
        {
            moveDirection = dir.normalized;
            if (rotateToVelocity && moveDirection != Vector2.zero)
            {
                float angle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
            }
            else if (moveDirection.x != 0)
            {
                Vector3 scale = transform.localScale;
                scale.x = Mathf.Abs(scale.x) * Mathf.Sign(moveDirection.x);
                transform.localScale = scale;
            }
        }

        private void FixedUpdate()
        {
            if (hasHit) return;
            float step = speed * Time.fixedDeltaTime;
            if (maxTravelDistance > 0f)
            {
                float remaining = maxTravelDistance - Vector2.Distance(spawnPosition, rb.position);
                if (remaining <= .001f)
                {
                    FinishImpact();
                    return;
                }
                step = Mathf.Min(step, remaining);
            }

            var filter = new ContactFilter2D { useTriggers = true };
            rb.Cast(moveDirection, filter, sweepHits, step);
            sweepHits.Sort((a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in sweepHits)
            {
                if (!CanHit(hit.collider)) continue;
                rb.position += moveDirection * hit.distance;
                HandleHit(hit.collider);
                return;
            }
            rb.linearVelocity = moveDirection * (step / Time.fixedDeltaTime);
        }

        // Xử lý va chạm Trigger (Collider có isTrigger = true)
        void OnTriggerEnter2D(Collider2D hitInfo)
        {
            HandleHit(hitInfo);
        }

        // Xử lý va chạm Vật lý (Collider có isTrigger = false)
        void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision != null)
            {
                HandleHit(collision.collider);
            }
        }

        private bool CanHit(Collider2D collider)
        {
            if (!collider || collider.attachedRigidbody == rb || collider.CompareTag("Player") ||
                collider.transform.root.CompareTag("Player")) return false;
            var target = StatusEffectReceiver.EnemyRoot(collider);
            if (target) return !SkillEffectOnHit.IsTargetDead(target);
            return collider.gameObject.layer == LayerMask.NameToLayer("Ground") || collider.CompareTag("Ground");
        }

        private void FinishImpact()
        {
            hasHit = true;
            rb.linearVelocity = Vector2.zero;
            if (spawnHitEffect) SpawnHitEffect();
            Destroy(gameObject);
        }

        private void HandleHit(Collider2D hitInfo)
        {
            if (hasHit || !CanHit(hitInfo)) return;

            if (damage <= 0) damage = 20;

            // Tính sát thương thực tế có tính Chí Mạng (Crit x1.5) và Xuyên Giáp
            int finalDamage = damage;
            bool isCrit = false;
            if (armorPierce > 0f)
            {
                finalDamage = Mathf.RoundToInt(finalDamage * (1f + armorPierce));
            }
            if (critChance > 0f && UnityEngine.Random.value < critChance)
            {
                finalDamage = Mathf.RoundToInt(finalDamage * 1.5f);
                isCrit = true;
                Debug.Log($"[PlayerMagicOrb] BẠO KÍCH (CRIT)! Gây {finalDamage} sát thương!");
            }

            var target = StatusEffectReceiver.EnemyRoot(hitInfo);
            if (target && !SkillEffectOnHit.IsTargetDead(target))
            {
                var element = reactionElement != ElementType.None ? reactionElement : orbElement;
                var receiver = element == ElementType.None ? null : StatusEffectReceiver.For(target);
                var reaction = receiver ? receiver.PrepareHit(element, reactionHero) : StatusEffectReceiver.Reaction.None;
                int hitDamage = StatusEffectReceiver.DirectDamage(finalDamage, reaction);
                if (target.TryGetComponent<EnemyHealth>(out var enemy))
                    enemy.TakeDamage(hitDamage, isCrit, false, questHit);
                else if (target.TryGetComponent<Dat.EnemyHealth>(out var datEnemy))
                    datEnemy.TakeDamage(hitDamage, isCrit, false, questHit);
                else if (target.TryGetComponent<global::BossHealth>(out var boss))
                    boss.TakeDamage(hitDamage, isCrit, false);
                else if (target.TryGetComponent<Dat.BossHealth>(out var datBoss))
                    datBoss.TakeDamage(hitDamage, isCrit, false);
                if (lifesteal > 0f && ownerHealth)
                    ownerHealth.Heal(Mathf.Max(1, Mathf.RoundToInt(hitDamage * lifesteal)));
                if (reaction != StatusEffectReceiver.Reaction.None)
                    receiver.FinishHit(reaction, finalDamage, questHit);
                else
                    SpawnEffectAndDebuff(target, finalDamage);
            }

            FinishImpact();
        }

        private void SpawnEffectAndDebuff(Transform target, int finalDamage)
        {
            if (target == null || SkillEffectOnHit.IsTargetDead(target)) return;

            if (orbElement == ElementType.None) return;

            var receiver = StatusEffectReceiver.For(target);
            receiver.ShowElementStatus(orbElement, StatusEffectReceiver.GetDebuffDuration(orbElement), skillEffectSprites);
            receiver.ApplyDebuff(orbElement, damage);
        }

        private void SpawnHitEffect()
        {
            if (hitEffectPrefab != null)
            {
                Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);
            }
        }
    }
}
