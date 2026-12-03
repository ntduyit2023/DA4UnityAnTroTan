using UnityEngine;
using Game.InventorySystem;
using Duy;

namespace Nhan
{
    /// <summary>
    /// ====================================================================================
    /// SCRIPT QUẢN LÝ MÁU VÀ TRẠNG THÁI CHẾT CỦA QUÁI VẬT (ENEMY HEALTH & DEATH)
    /// ====================================================================================
    /// Quản lý lượng máu hiện tại, nhận sát thương từ người chơi, phát animation bị thương/chết,
    /// đồng thời gọi EnemyItemLoot để rớt vật phẩm Cấp 1 ra bản đồ khi quái bị tiêu diệt.
    /// ====================================================================================
    /// </summary>
    public class EnemyHealth : MonoBehaviour
    {
        [Header("=== THÔNG SỐ MÁU QUÁI VẬT ===")]
        [Tooltip("Lượng máu tối đa của quái vật")]
        public int maxHealth = 100;

        [SerializeField]
        [Tooltip("Lượng máu hiện tại của quái vật")]
        private int currentHealth;

        /// <summary>Getter trả về lượng máu hiện tại cho UI thanh máu (HealthBarUI).</summary>
        public int CurrentHealth => currentHealth;

        // ─── Component Tham Chiếu ──────────────────────────────────────────
        private Animator anim;
        private EnemyCombat combat;

        // ── BIẾN DEBUFF ──
        [HideInInspector] public float damageTakenMultiplier = 1f;

        // Cờ đánh dấu quái đã chết chưa
        private bool isDead = false;
        public bool IsDead => isDead;

        void Awake()
        {
            anim = GetComponent<Animator>();
            combat = GetComponent<EnemyCombat>();
            currentHealth = maxHealth;
        }

        /// <summary>
        /// Hàm nhận sát thương khi bị người chơi tấn công.
        /// </summary>
        /// <param name="damage">Lượng sát thương gây ra</param>
        public void TakeDamage(int damage)
        {
            TakeDamage(damage, false, false);
        }

        /// <summary>
        /// Hàm nhận sát thương có thông tin Crit / DoT để hiển thị số nảy.
        /// </summary>
        public void TakeDamage(int damage, bool isCrit, bool isDoT) => TakeDamage(damage, isCrit, isDoT, Game.Quests.QuestHit.None);

        internal void TakeDamage(int damage, bool isCrit, bool isDoT, Game.Quests.QuestHit questHit)
        {
            if (isDead) return;

            int finalDamage = Mathf.RoundToInt(damage * damageTakenMultiplier);
            currentHealth -= finalDamage;

            // ★ HIỂN THỊ SỐ SÁT THƯƠNG NẢY LÊN ★
            DamagePopup.Create(transform.position, finalDamage, isCrit, isDoT);

            // Kích hoạt animation bị thương ("hurt")
            if (anim != null)
                anim.SetTrigger("hurt");

            // Reset đếm thời gian tấn công của quái
            if (combat != null)
                combat.ResetAttackCooldown();

            // Nếu máu về 0 hoặc ít hơn -> Thực hiện chết
            if (currentHealth <= 0)
            {
                Die();
                Game.Quests.QuestLog.EnemyFell(this, questHit);
            }
        }

        /// <summary>
        /// Hàm xử lý khi quái vật bị tiêu diệt:
        /// 1. Phát animation chết.
        /// 2. Báo GameManager tăng điểm hạ gục (Kill count).
        /// 3. Rơi vật phẩm Cấp 1 ra mặt đất (EnemyItemLoot).
        /// 4. Vô hiệu hóa va chạm & hủy GameObject sau 2 giây.
        /// </summary>
        void Die()
        {
            if (isDead) return;
            isDead = true;

            // 1. Kích hoạt animation chết trong Animator
            if (anim != null)
                anim.SetBool("isDead", true);

            // 2. Báo cho GameManager tăng đếm số lượng quái đã diệt
            if (GameManager.Instance != null)
                GameManager.Instance.AddKill();

            // 3. KÍCH HOẠT RỚT VẬT PHẨM CẤP 1 (1-2 món) RA BẢN ĐỒ
            EnemyItemLoot itemLoot = GetComponent<EnemyItemLoot>();
            if (itemLoot != null)
            {
                itemLoot.DropLoot();
            }

            // 4. Đóng băng vật lý để xác quái không bị rơi xuyên lòng đất
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.simulated = false; // Tắt trọng lực và tắt va chạm vật lý
            }

            // Vô hiệu hóa Collider để người chơi không bị cản đường
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
                col.enabled = false;

            // Xóa ngay lập tức mọi hiệu ứng nguyên tố đang bám trên quái để không bị lơ lửng khi quái chết
            SkillEffectOnHit[] effects = GetComponentsInChildren<SkillEffectOnHit>();
            foreach (var fx in effects)
            {
                if (fx != null) Destroy(fx.gameObject);
            }

            this.enabled = false;

            // Hủy GameObject quái sau 2 giây khi animation chết hoàn tất
            Destroy(gameObject, 2f);
            GameDHN.Story.AnTroTanStory.EnemyFell(this);
        }
    }
}