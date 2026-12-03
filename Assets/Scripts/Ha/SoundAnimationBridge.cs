using UnityEngine;

namespace Ha
{
    /// <summary>
    /// Gắn script này vào GameObject từng Nhân Vật trong Scene.
    /// 
    /// LƯU Ý: Âm thanh Đánh Thường, Skill 1 (Z), Skill 2 (X) hiện tại được điều khiển
    /// CHÍNH XÁC 100% TỪ PlayerCombat.cs tại thời điểm chiêu thức/mũi tên/sét thực sự tung ra.
    /// Script này quản lý các event va chạm, bị thương và chết.
    /// </summary>
    public class SoundAnimationBridge : MonoBehaviour
    {
        [Header("=== Hitbox Kiểm Tra Đánh Trúng ===")]
        [Tooltip("Kéo thả Transform 'attackPoint' (con của Player) vào đây")]
        public Transform attackPoint;

        [Tooltip("Bán kính kiểm tra — khớp với attackRange trong PlayerCombat")]
        public float attackRange = 0.5f;

        [Tooltip("Chọn Layer của quái vật — khớp với enemyLayers trong PlayerCombat")]
        public LayerMask enemyLayer;

        private Nhan.PlayerCombat playerCombat;

        public Nhan.PlayerCombat.CharacterType CurrentCharacterType
        {
            get
            {
                if (playerCombat != null)
                    return playerCombat.GetEffectiveCharacterType();

                string nameLower = gameObject.name.ToLower();
                if (nameLower.Contains("enchant") || nameLower.Contains("phap") || nameLower.Contains("mage") || nameLower.Contains("wizard"))
                    return Nhan.PlayerCombat.CharacterType.Enchantress;
                if (nameLower.Contains("arch") || nameLower.Contains("cung") || nameLower.Contains("hunter"))
                    return Nhan.PlayerCombat.CharacterType.Archer;
                if (nameLower.Contains("sword") || nameLower.Contains("kiem") || nameLower.Contains("knight") || nameLower.Contains("warrior"))
                    return Nhan.PlayerCombat.CharacterType.Swordsman;

                return Nhan.PlayerCombat.CharacterType.Swordsman;
            }
        }

        void Awake()
        {
            playerCombat = GetComponent<Nhan.PlayerCombat>();
        }

        // ══════════════════════════════════════════════════════
        //  ANIMATION EVENTS (PlayerCombat đã tự xử lý phát tiếng Skill/Đánh khi chiêu bay ra)
        // ══════════════════════════════════════════════════════

        public void OnAttackSwing()
        {
            // Âm thanh đánh thường đã được PlayerCombat tự động phát khớp với damageDelay.
        }

        public void OnAttackHitCheck()
        {
            if (attackPoint == null || AudioManager.Instance == null) return;

            Collider2D[] hits = Physics2D.OverlapCircleAll(attackPoint.position, attackRange, enemyLayer);

            if (hits.Length > 0)
            {
                AudioManager.Instance.PlayHitEnemy(CurrentCharacterType);
            }
        }

        public void OnSkill1Fire()
        {
            // Âm thanh Skill 1 đã được PlayerCombat tự động phát khi skill1Projectile/Lửa tung ra.
        }

        public void OnSkill2Lightning()
        {
            // Âm thanh Skill 2 đã được PlayerCombat tự động phát khi Sét/Trảm tung ra.
        }

        public void OnHurt()
        {
            AudioManager.Instance?.PlayHurt(CurrentCharacterType);
        }

        public void OnDeath()
        {
            AudioManager.Instance?.StopRunning();
            AudioManager.Instance?.PlayDeath(CurrentCharacterType);
        }

        private void OnDrawGizmosSelected()
        {
            if (attackPoint == null) return;
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(attackPoint.position, attackRange);
        }
    }
}
