using UnityEngine;

namespace Dat
{

public class EnemyHealth : MonoBehaviour
{
    public int maxHealth = 100;
    private int currentHealth;
    private Animator anim;
    private EnemyCombat combat;
    private bool isDead = false;
    public bool IsDead => isDead;

    // ── BIẾN DEBUFF ──
    [HideInInspector] public float damageTakenMultiplier = 1f;

    void Awake()
    {
        anim = GetComponent<Animator>();
        combat = GetComponent<EnemyCombat>();
        currentHealth = maxHealth;
    }

    public void TakeDamage(int damage)
    {
        TakeDamage(damage, false, false);
    }

    public void TakeDamage(int damage, bool isCrit, bool isDoT) => TakeDamage(damage, isCrit, isDoT, Game.Quests.QuestHit.None);

    internal void TakeDamage(int damage, bool isCrit, bool isDoT, Game.Quests.QuestHit questHit)
    {
        if (isDead) return;

        int finalDamage = Mathf.RoundToInt(damage * damageTakenMultiplier);
        currentHealth -= finalDamage;

        // ★ HIỂN THỊ SỐ SÁT THƯƠNG NẢY LÊN ★
        Duy.DamagePopup.Create(transform.position, finalDamage, isCrit, isDoT);

        anim.SetTrigger("hurt"); 
        
        if (combat != null)
        {
            combat.ResetAttackCooldown();
        }

        if (currentHealth <= 0)
        {
            Die();
            Game.Quests.QuestLog.EnemyFell(this, questHit);
        }
    }

    void Die()
    {
        isDead = true;
        anim.SetBool("isDead", true);

        // Đóng băng vật lý để quái vật không bị rơi xuyên lòng đất
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.simulated = false; // Tắt trọng lực và tắt luôn va chạm
        }

        GetComponent<Collider2D>().enabled = false;

        // Xóa ngay lập tức mọi hiệu ứng nguyên tố đang bám trên quái
        Duy.SkillEffectOnHit[] effects = GetComponentsInChildren<Duy.SkillEffectOnHit>();
        foreach (var fx in effects)
        {
            if (fx != null) Destroy(fx.gameObject);
        }

        this.enabled = false; 
        Destroy(gameObject, 2f);
    }
}

} // end namespace Dat