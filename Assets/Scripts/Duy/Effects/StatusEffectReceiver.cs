using UnityEngine;
using System.Collections;
using Nhan;

namespace Duy
{
    /// <summary>
    /// ====================================================================================
    /// QUẢN LÝ DEBUFF / STATUS EFFECT CHO QUÁI VÀ BOSS
    /// ====================================================================================
    /// Băng (Freeze): Đóng băng hoàn toàn, không thể di chuyển/tấn công trong 1.5s.
    /// Lửa (Burn):    DoT, gây sát thương mỗi giây trong 4s.
    /// Sấm (Paralyze): Tê liệt bất động trong 1s (100% khi trúng).
    /// Độc (Poison):  Giảm giáp (nhận thêm 25% sát thương) + DoT nhỏ trong 5s.
    /// ====================================================================================
    /// </summary>
    public partial class StatusEffectReceiver : MonoBehaviour
    {
        // Hỗ trợ cả 2 phiên bản namespace Nhan và Dat
        private Nhan.EnemyAI nhanEnemyAI;
        private Dat.EnemyAI datEnemyAI;

        private global::BossAI globalBossAI; // BossAI bản cũ (global namespace)
        private Dat.BossAI datBossAI;        // BossAI bản Dat

        private Nhan.EnemyHealth nhanEnemyHealth;
        private Dat.EnemyHealth datEnemyHealth;

        private global::BossHealth globalBossHealth;
        private Dat.BossHealth datBossHealth;

        private Coroutine freezeCoroutine;
        private Coroutine burnCoroutine;
        private Coroutine paralyzeCoroutine;
        private Coroutine poisonCoroutine;

        void Awake()
        {
            nhanEnemyAI = GetComponent<Nhan.EnemyAI>();
            datEnemyAI = GetComponent<Dat.EnemyAI>();

            globalBossAI = GetComponent<global::BossAI>();
            datBossAI = GetComponent<Dat.BossAI>();

            nhanEnemyHealth = GetComponent<Nhan.EnemyHealth>();
            datEnemyHealth = GetComponent<Dat.EnemyHealth>();

            globalBossHealth = GetComponent<global::BossHealth>();
            datBossHealth = GetComponent<Dat.BossHealth>();
        }

        /// <summary>
        /// Trả về thời gian hiệu lực chuẩn (giây) của từng loại debuff:
        /// - Băng: 1.5s (Đóng băng)
        /// - Lửa:  4.0s (Thiêu đốt DoT 4 nhịp)
        /// - Sét:  1.0s (Tê liệt)
        /// - Độc:  5.0s (Giảm giáp + DoT 5 nhịp)
        /// </summary>
        public static float GetDebuffDuration(ElementType element)
        {
            switch (element)
            {
                case ElementType.Ice:       return 1.5f;
                case ElementType.Fire:      return 4.0f;
                case ElementType.Lightning: return 1.0f;
                case ElementType.Poison:    return 5.0f;
                default:                    return 1.5f;
            }
        }

        public void ApplyDebuff(ElementType element, int baseDamage)
        {
            if (element == ElementType.None) return;

            float duration = GetDebuffDuration(element);

            switch (element)
            {
                case ElementType.Ice:
                    ApplyFreeze(duration); // Đóng băng hoàn toàn 1.5 giây
                    break;
                case ElementType.Fire:
                    ApplyBurn(duration, baseDamage);
                    break;
                case ElementType.Lightning:
                    ApplyParalyze(duration); // Tê liệt bất động 1 giây (100% khi trúng)
                    break;
                case ElementType.Poison:
                    ApplyPoison(duration, baseDamage);
                    break;
            }
        }

        // ==========================================
        // 1. ICE: FREEZE (ĐÓNG BĂNG HOÀN TOÀN)
        // ==========================================
        private void ApplyFreeze(float duration)
        {
            if (freezeCoroutine != null) StopCoroutine(freezeCoroutine);
            freezeCoroutine = StartCoroutine(FreezeRoutine(duration));
            RefreshModifiers();
        }

        private IEnumerator FreezeRoutine(float duration)
        {
            yield return new WaitForSeconds(duration);

            freezeCoroutine = null;
            RefreshModifiers();
        }

        // ==========================================
        // 2. FIRE: BURN (DoT)
        // ==========================================
        private void ApplyBurn(float duration, int baseDamage)
        {
            if (burnCoroutine != null) StopCoroutine(burnCoroutine);
            burnCoroutine = StartCoroutine(BurnRoutine(duration, baseDamage));
        }

        private IEnumerator BurnRoutine(float duration, int baseDamage)
        {
            float elapsed = 0f;
            // Sát thương thiêu đốt mỗi giây = 15% damage gốc
            int burnTickDamage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * 0.15f));

            while (elapsed < duration)
            {
                yield return new WaitForSeconds(1f);
                elapsed += 1f;
                TakeDamageSilent(burnTickDamage);
            }
        }

        // ==========================================
        // 3. LIGHTNING: PARALYZE (TÊ LIỆT BẤT ĐỘNG)
        // ==========================================
        private void ApplyParalyze(float duration)
        {
            if (paralyzeCoroutine != null) StopCoroutine(paralyzeCoroutine);
            paralyzeCoroutine = StartCoroutine(ParalyzeRoutine(duration));
            RefreshModifiers();
        }

        private IEnumerator ParalyzeRoutine(float duration)
        {
            yield return new WaitForSeconds(duration);

            paralyzeCoroutine = null;
            RefreshModifiers();
        }

        // ==========================================
        // 4. POISON: ARMOR REDUCTION + MINOR DoT
        // ==========================================
        private void ApplyPoison(float duration, int baseDamage)
        {
            if (poisonCoroutine != null) StopCoroutine(poisonCoroutine);
            poisonCoroutine = StartCoroutine(PoisonRoutine(duration, baseDamage));
            RefreshModifiers();
        }

        private IEnumerator PoisonRoutine(float duration, int baseDamage)
        {
            float elapsed = 0f;
            // Sát thương độc mỗi giây = 5% damage gốc
            int poisonTickDamage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * 0.05f));

            while (elapsed < duration)
            {
                yield return new WaitForSeconds(1f);
                elapsed += 1f;
                TakeDamageSilent(poisonTickDamage);
            }

            poisonCoroutine = null;
            RefreshModifiers();
        }

        // ==========================================
        // HELPER FUNCTIONS (XỬ LÝ ĐA NAMESPACE)
        // ==========================================
        private void SetStunnedState(bool isStunned)
        {
            if (nhanEnemyAI != null) nhanEnemyAI.isStunned = isStunned;
            if (datEnemyAI != null) datEnemyAI.isStunned = isStunned;
            if (globalBossAI != null) globalBossAI.isStunned = isStunned;
            if (datBossAI != null) datBossAI.isStunned = isStunned;
        }

        private void SetSpeedMultiplier(float mult)
        {
            if (nhanEnemyAI != null) nhanEnemyAI.speedMultiplier = mult;
            if (datEnemyAI != null) datEnemyAI.speedMultiplier = mult;
        }

        private void RefreshModifiers()
        {
            SetStunnedState(freezeCoroutine != null || paralyzeCoroutine != null || reactionStunCoroutine != null);
            SetSpeedMultiplier(freezeCoroutine != null ? 0f : mistCoroutine != null ? .65f : 1f);
            SetDamageTakenMultiplier(Mathf.Max(poisonCoroutine != null ? 1.25f : 1f,
                fractureCoroutine != null ? 1.20f : 1f));
        }

        private void StopEffect(ref Coroutine routine)
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            freezeCoroutine = burnCoroutine = paralyzeCoroutine = poisonCoroutine = null;
            fractureCoroutine = reactionStunCoroutine = mistCoroutine = null;
            ClearMark();
            ClearPair();
            RefreshModifiers();
        }

        private void SetDamageTakenMultiplier(float mult)
        {
            if (nhanEnemyHealth != null) nhanEnemyHealth.damageTakenMultiplier = mult;
            if (datEnemyHealth != null) datEnemyHealth.damageTakenMultiplier = mult;
            if (globalBossHealth != null) globalBossHealth.damageTakenMultiplier = mult;
            if (datBossHealth != null) datBossHealth.damageTakenMultiplier = mult;
        }

        private void TakeDamageSilent(int damage, Game.Quests.QuestHit questHit = Game.Quests.QuestHit.None)
        {
            if (nhanEnemyHealth != null && !nhanEnemyHealth.IsDead) nhanEnemyHealth.TakeDamage(damage, false, true, questHit);
            if (datEnemyHealth != null && !datEnemyHealth.IsDead) datEnemyHealth.TakeDamage(damage, false, true, questHit);
            if (globalBossHealth != null && !globalBossHealth.isDead) globalBossHealth.TakeDamage(damage, false, true);
            if (datBossHealth != null && !datBossHealth.isDead) datBossHealth.TakeDamage(damage, false, true);
        }
    }
}
