using UnityEngine;
using System.Collections;

namespace Dat
{

public class PlayerCombat : MonoBehaviour
{
    [Header("References")]
    public Animator anim;
    public Transform attackPoint;

    [Header("Attack Settings")]
    public float attackRange = 0.5f;
    public int attackDamage = 20;
    public LayerMask enemyLayers;

    [Header("Combo Settings")]
    private int comboStep = 0;
    private float lastAttackTime;
    public float comboResetTime = 1.5f;
    public float attackCooldown = 0.25f;
    public float attackFreezeTime = 0.35f;
    [Tooltip("Giây sau khi bấm thì kiểm tra trúng quái — khớp với đoạn animation vung kiếm mạnh nhất")]
    public float damageDelay = 0.15f;
    private float nextAttackTime = 0f;
    private float unlockMovementTime = 0f;

    [Header("Skill 1 Settings (Z)")]
    public float skill1Cooldown = 5f;
    public int skill1Damage = 40;
    [Tooltip("Bán kính hitbox Skill 1 (lửa) — lớn hơn tầm kiếm bình thường")]
    public float skill1Range = 2f;
    [Tooltip("Delay trước khi trừ máu (giây) — tăng lên để khớp với lúc animation lửa hiển thị rõ nhất")]
    public float skill1DamageDelay = 0.5f;
    private float nextSkill1Time = 0f;

    [Header("Skill 2 Settings (X)")]
    public float skill2Cooldown = 8f;
    public int skill2Damage = 60;
    public GameObject lightningPrefab;
    public int lightningCount = 5;
    public float distanceBetweenLightnings = 1.5f;
    public float timeBetweenLightnings = 0.2f;
    public float lightningOffsetY = -0.5f;
    public float skill2CastDuration = 1.5f;
    private float nextSkill2Time = 0f;

    [Header("Skill 3 Settings (C)")]
    public float skill3Cooldown = 12f;
    public int skill3Damage = 100;
    [Tooltip("Bán kính hitbox Skill 3 — lớn hơn tầm kiếm bình thường")]
    public float skill3Range = 1.5f;
    private float nextSkill3Time = 0f;

    void Awake()
    {
        if (anim == null)
            anim = GetComponent<Animator>();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.A) && Time.time >= nextAttackTime)
        {
            HandleAttackInput();
        }

        if (Input.GetKeyDown(KeyCode.Z) && Time.time >= nextSkill1Time)
        {
            HandleSkill1Input();
        }

        if (Input.GetKeyDown(KeyCode.X) && Time.time >= nextSkill2Time)
        {
            HandleSkill2Input();
        }

        if (Input.GetKeyDown(KeyCode.C) && Time.time >= nextSkill3Time)
        {
            HandleSkill3Input();
        }

        // reset combo nếu quá thời gian
        if (Time.time - lastAttackTime > comboResetTime)
        {
            ResetCombo();
        }
    }

    public bool IsAttackingMovement()
    {
        return Time.time < unlockMovementTime;
    }

    void HandleAttackInput()
    {
        lastAttackTime = Time.time;
        nextAttackTime = Time.time + attackCooldown; // Khóa input tạm thời theo thời gian thay vì chờ chuỗi Animation
        unlockMovementTime = Time.time + attackFreezeTime; // Khóa di chuyển

        // tăng combo
        comboStep++;

        if (comboStep > 3)
            comboStep = 1;

        anim.SetInteger("comboStep", comboStep);
        anim.SetTrigger("attack");

        Debug.Log("Attack step: " + comboStep);
    }

    void HandleSkill1Input()
    {
        nextSkill1Time = Time.time + skill1Cooldown;
        unlockMovementTime = Time.time + attackFreezeTime;

        anim.SetTrigger("skill1");

        // Dùng skill1DamageDelay để chờ animation lửa hiển thị rõ mới trừ máu
        StartCoroutine(DealDamageAfterDelay(skill1Damage, skill1DamageDelay, skill1Range));

        Debug.Log("Skill 1 (Z) used!");
    }

    void HandleSkill2Input()
    {
        nextSkill2Time = Time.time + skill2Cooldown;
        unlockMovementTime = Time.time + skill2CastDuration; // Khóa di chuyển theo thời gian casting

        // Gọi animation casting (cần setup "skill2" trong Animator là trigger cho pose casting)
        anim.SetTrigger("skill2");
        Debug.Log("Skill 2 (X) Casting Forward Lightnings!");

        StartCoroutine(CastForwardLightningsCoroutine());
    }

    IEnumerator CastForwardLightningsCoroutine()
    {
        yield return new WaitForSeconds(0.2f);

        float facingDirection = Mathf.Sign(transform.localScale.x);

        for (int i = 1; i <= lightningCount; i++)
        {
            if (lightningPrefab != null)
            {
                float spawnX = transform.position.x + (facingDirection * distanceBetweenLightnings * i);
                Vector3 spawnPos = new Vector3(spawnX, transform.position.y + lightningOffsetY, transform.position.z);
                GameObject lightning = Instantiate(lightningPrefab, spawnPos, Quaternion.identity);

                // Truyền sát thương và enemyLayers cho LightningDamage (thử Dat trước, fallback sang Duy / Nhan)
                LightningDamage lightningScript = lightning.GetComponent<LightningDamage>();
                if (lightningScript != null)
                {
                    lightningScript.damageAmount = skill2Damage;
                    lightningScript.enemyLayer = enemyLayers; // Truyền layer để khỏi cần set trong Inspector prefab
                }
                else
                {
                    // Fallback: thử Duy.LightningDamage hoặc Nhan.LightningDamage nếu prefab dùng script ngoài
                    Duy.LightningDamage duyLightning = lightning.GetComponent<Duy.LightningDamage>();
                    if (duyLightning != null)
                    {
                        duyLightning.damageAmount = skill2Damage;
                        duyLightning.enemyLayer = enemyLayers;
                    }
                    else
                    {
                        Nhan.LightningDamage nhanLightning = lightning.GetComponent<Nhan.LightningDamage>();
                        if (nhanLightning != null)
                        {
                            nhanLightning.damageAmount = skill2Damage;
                            nhanLightning.enemyLayer = enemyLayers;
                        }
                        else
                        {
                            Debug.LogWarning("[PlayerCombat] Lightning prefab không có LightningDamage script!");
                        }
                    }
                }
            }
            else
            {
                Debug.LogWarning("Chưa có Lightning Prefab trong ô Skill 2 của PlayerCombat!");
                break;
            }

            yield return new WaitForSeconds(timeBetweenLightnings);
        }
    }

    void HandleSkill3Input()
    {
        nextSkill3Time = Time.time + skill3Cooldown;
        unlockMovementTime = Time.time + attackFreezeTime;

        anim.SetTrigger("skill3");

        // Gây sát thương sau delay với range lớn hơn kiếm thường
        StartCoroutine(DealDamageAfterDelay(skill3Damage, damageDelay, skill3Range));

        Debug.Log("Skill 3 (C) used!");
    }

    // Coroutine: chờ delay rồi gây sát thương
    // customRange: dùng range riêng cho skill thay vì attackRange của kiếm
    IEnumerator DealDamageAfterDelay(int damageAmount, float delay, float customRange = -1f)
    {
        yield return new WaitForSeconds(delay);
        Ha.AudioManager.Instance?.PlayAttack();
        ApplyDamageToEnemies(damageAmount, customRange < 0f ? attackRange : customRange);
    }

    // Animation Event Đánh thường
    public void TriggerDamage()
    {
        // Phát âm thanh ngay frame kiếm chém xuống
        Ha.AudioManager.Instance?.PlayAttack();
        ApplyDamageToEnemies(attackDamage);
    }

    // Animation Event Skill 1 (Z)
    public void TriggerSkill1Damage()
    {
        ApplyDamageToEnemies(skill1Damage);
    }

    // Animation Event Skill 2 (X)
    public void TriggerSkill2Damage()
    {
        ApplyDamageToEnemies(skill2Damage);
    }

    // Animation Event Skill 3 (C)
    public void TriggerSkill3Damage()
    {
        ApplyDamageToEnemies(skill3Damage);
    }

    // Hàm dùng chung để quét quái vật và trừ máu
    // range: bán kính hitbox — mặc định dùng attackRange, skill truyền vào range lớn hơn
    private void ApplyDamageToEnemies(int damageAmount, float range = -1f)
    {
        float actualRange = range > 0f ? range : attackRange;

        if (attackPoint == null)
        {
            Debug.LogError("[PlayerCombat] attackPoint chưa được gán trong Inspector!");
            return;
        }

        Collider2D[] hitEnemies =
            Physics2D.OverlapCircleAll(
                attackPoint.position,
                actualRange,
                enemyLayers
            );

        Debug.Log($"[PlayerCombat-Dat] Quét hitbox tại {attackPoint.position}, range={actualRange} → Hit {hitEnemies.Length} collider(s)");

        foreach (Collider2D enemy in hitEnemies)
        {
            bool dealtDamage = false;

            // Dat.EnemyHealth (ưu tiên vì cùng namespace)
            EnemyHealth health = enemy.GetComponent<EnemyHealth>();
            if (health == null) health = enemy.GetComponentInParent<EnemyHealth>();

            // Fallback: Nhan.EnemyHealth nếu prefab enemy dùng namespace Nhan
            Nhan.EnemyHealth nhanHealth = null;
            if (health == null)
            {
                nhanHealth = enemy.GetComponent<Nhan.EnemyHealth>();
                if (nhanHealth == null) nhanHealth = enemy.GetComponentInParent<Nhan.EnemyHealth>();
            }

            if (health != null)
            {
                health.TakeDamage(damageAmount);
                Debug.Log($"[PlayerCombat-Dat] Gây {damageAmount} sát thương cho {enemy.name} (Dat.EnemyHealth)!");
                dealtDamage = true;
            }
            else if (nhanHealth != null)
            {
                nhanHealth.TakeDamage(damageAmount);
                Debug.Log($"[PlayerCombat-Dat] Gây {damageAmount} sát thương cho {enemy.name} (Nhan.EnemyHealth)!");
                dealtDamage = true;
            }

            BossHealth bossHealth = enemy.GetComponent<BossHealth>();
            if (bossHealth == null) bossHealth = enemy.GetComponentInParent<BossHealth>();
            if (bossHealth != null)
            {
                bossHealth.TakeDamage(damageAmount);
                Debug.Log($"[PlayerCombat-Dat] Gây {damageAmount} sát thương cho Boss {enemy.name}!");
                dealtDamage = true;
            }

            if (!dealtDamage)
                Debug.LogWarning($"[PlayerCombat-Dat] {enemy.name} không có EnemyHealth hay BossHealth!");
        }

        if (hitEnemies.Length == 0)
            Debug.LogWarning($"[PlayerCombat-Dat] Không trúng enemy nào! Kiểm tra Layer và attackPoint.");
    }


    // Animation Event cuối animation (Giữ nguyên hàm trống để Unity không báo lỗi nếu bạn chưa xóa Event cũ)
    public void EndAttack()
    {
        // Đã bỏ isAttacking = false;
    }

    void ResetCombo()
    {
        comboStep = 0;
        anim.SetInteger("comboStep", 0);
    }

    void OnDrawGizmosSelected()
    {
        if (attackPoint == null) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(attackPoint.position, attackRange);
    }
}
} // end namespace Dat