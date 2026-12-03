using UnityEngine;
using System.Collections;

namespace Dat
{
public class BossCombat : MonoBehaviour
{
    [Header("Combat Settings")]
    public float attackRange = 25f; 
    public float attackCooldown = 2.5f;
    private float nextAttackTime = 0f;
    
    [Header("Fireball Settings")]
    public GameObject fireballPrefab; 
    public Transform firePoint; 
    [Tooltip("Đẩy mục tiêu nhắm lên cao (Ví dụ 1.0 sẽ nhắm vào ngực/đầu thay vì nhắm vào chân Player)")]
    public float targetOffsetY = 1.0f; 
    
    private Animator anim;
    private BossAI bossAI;
    private bool hasFiredThisAttack = false;

    void Awake()
    {
        anim = GetComponent<Animator>();
        bossAI = GetComponent<BossAI>();

        if (fireballPrefab == null)
        {
            #if UNITY_EDITOR
            fireballPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Final/Fire-ball_0 1.prefab");
            #endif
            if (fireballPrefab == null)
            {
                fireballPrefab = Resources.Load<GameObject>("Final/Fire-ball_0 1");
            }
        }

        if (firePoint == null)
        {
            Transform fp = transform.Find("FirePoint");
            if (fp != null)
            {
                firePoint = fp;
            }
            else
            {
                GameObject newFp = new GameObject("FirePoint");
                newFp.transform.SetParent(transform);
                newFp.transform.localPosition = new Vector3(1.2f, 0.4f, 0f);
                firePoint = newFp.transform;
            }
        }
    }

    public bool CanAttack()
    {
        return Time.time >= nextAttackTime;
    }

    public void Attack()
    {
        nextAttackTime = Time.time + attackCooldown;
        hasFiredThisAttack = false;

        if (anim != null)
        {
            anim.SetTrigger("attack");
            anim.SetBool("isMoving", false);
        }

        StopCoroutine(nameof(FallbackShootRoutine));
        StartCoroutine(nameof(FallbackShootRoutine));
    }

    private IEnumerator FallbackShootRoutine()
    {
        yield return new WaitForSeconds(0.55f);
        if (!hasFiredThisAttack)
        {
            ShootFireball();
        }
    }

    public void ShootFireball()
    {
        if (hasFiredThisAttack) return;
        hasFiredThisAttack = true;

        if (bossAI == null) bossAI = GetComponent<BossAI>();

        Vector3 targetPos;
        if (bossAI != null && bossAI.player != null && bossAI.player.gameObject.activeInHierarchy)
        {
            targetPos = bossAI.player.position;
        }
        else if (Game.CharacterSystem.CharacterManager.Instance != null && 
                 Game.CharacterSystem.CharacterManager.Instance.ActiveCharacterTransform != null)
        {
            targetPos = Game.CharacterSystem.CharacterManager.Instance.ActiveCharacterTransform.position;
        }
        else
        {
            targetPos = transform.position + ((bossAI != null && bossAI.isFacingRight) ? Vector3.right * 10f : Vector3.left * 10f);
        }

        targetPos.y += targetOffsetY;
        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;

        if (fireballPrefab != null)
        {
            GameObject fireball = Instantiate(fireballPrefab, spawnPos, Quaternion.identity);
            Ha.AudioManager.Instance?.PlayBossFireball();
            
            Vector2 direction = (targetPos - spawnPos).normalized;
            if (direction == Vector2.zero)
            {
                direction = (bossAI != null && bossAI.isFacingRight) ? Vector2.right : Vector2.left;
            }
            
            bool foundScript = false;
            BossFireball[] fireballScripts = fireball.GetComponents<BossFireball>();
            if (fireballScripts != null && fireballScripts.Length > 0)
            {
                foreach (var s in fireballScripts) s.SetDirection(direction);
                foundScript = true;
            }

            Dat.BossFireball[] datFireballScripts = fireball.GetComponents<Dat.BossFireball>();
            if (datFireballScripts != null && datFireballScripts.Length > 0)
            {
                foreach (var s in datFireballScripts) s.SetDirection(direction);
                foundScript = true;
            }

            if (!foundScript)
            {
                Rigidbody2D rb = fireball.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = direction * 8f;
            }
        }
    }
    
    public bool IsAttacking()
    {
        if (anim == null) return false;
        AnimatorStateInfo stateInfo = anim.GetCurrentAnimatorStateInfo(0);
        return stateInfo.IsName("boss_cindera_attack") || stateInfo.IsName("boss_cindera_fireball");
    }
}
}
