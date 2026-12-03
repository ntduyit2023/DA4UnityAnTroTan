using UnityEngine;
using System.Collections;

namespace Dat
{
public class BossAI : MonoBehaviour
{
    [Header("Target & AI Scope")]
    public Transform player;         
    public float detectionRange = 25f;
    
    [Header("Teleport Settings")]
    public Transform[] teleportPoints; 
    public float teleportInterval = 5f; 
    public float teleportAnimDuration = 1f; 
    private float nextTeleportTime = 0f;
    private bool isTeleporting = false;
    private float teleportTimer = 0f;

    [Header("BGM Range (Nhạc đánh Boss)")]
    public float bgmTriggerRange = 40f; 
    private bool hasEncountered = false; 

    private void LogEncounter()
    {
        Debug.Log($"[BossAI] Player đã vào tầm đổi nhạc ({bgmTriggerRange}m). Nhạc bắt đầu chuyển sang Nhạc Nền 2!");
        Ha.AudioManager.Instance?.PlayBGM(1);
    }

    private Rigidbody2D rb;
    private Animator anim;
    private BossCombat combat;
    private BossHealth health;
    private SpriteRenderer sr;
    public bool isFacingRight = true;

    [HideInInspector] public bool isStunned = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        combat = GetComponent<BossCombat>();
        health = GetComponent<BossHealth>();
        sr = GetComponent<SpriteRenderer>();
        
        nextTeleportTime = Time.time + teleportInterval;
        if (detectionRange < 25f) detectionRange = 25f;
    }

    void Update()
    {
        if (health != null && health.isDead) return;
        
        UpdatePlayerTarget();

        if (player == null) return;

        if (rb != null)
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        }

        if (isStunned) return;

        if (isTeleporting)
        {
            teleportTimer += Time.deltaTime;
            if (teleportTimer > 2.5f)
            {
                isTeleporting = false;
                teleportTimer = 0f;
                if (sr != null) sr.enabled = true;
            }
            return;
        }

        if (combat != null && combat.IsAttacking())
        {
            return;
        }

        if (HasValidTeleportPoints() && Time.time >= nextTeleportTime)
        {
            StartTeleportRoutine();
            return;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, player.position);
        bool isPlayerAlive = IsTargetPlayerAlive();

        if (isPlayerAlive && distanceToPlayer <= bgmTriggerRange)
        {
            if (!hasEncountered)
            {
                hasEncountered = true;
                LogEncounter();
            }
        }

        if (isPlayerAlive && distanceToPlayer <= detectionRange)
        {
            HandleCombat(distanceToPlayer);
        }
    }

    void UpdatePlayerTarget()
    {
        if (Game.CharacterSystem.CharacterManager.Instance != null && 
            Game.CharacterSystem.CharacterManager.Instance.ActiveCharacterTransform != null)
        {
            player = Game.CharacterSystem.CharacterManager.Instance.ActiveCharacterTransform;
            return;
        }

        if (player == null || !player.gameObject.activeInHierarchy)
        {
            GameObject[] allPlayers = GameObject.FindGameObjectsWithTag("Player");
            foreach (var p in allPlayers)
            {
                if (p != null && p.activeInHierarchy)
                {
                    player = p.transform;
                    return;
                }
            }

            var ph = Object.FindFirstObjectByType<Nhan.PlayerHealth>();
            if (ph != null && ph.gameObject.activeInHierarchy)
            {
                player = ph.transform;
            }
        }
    }

    bool IsTargetPlayerAlive()
    {
        if (player == null || !player.gameObject.activeInHierarchy) return false;
        var ph = player.GetComponent<Nhan.PlayerHealth>();
        if (ph != null) return !ph.isDead;
        return true;
    }

    bool HasValidTeleportPoints()
    {
        if (teleportPoints == null || teleportPoints.Length == 0) return false;
        foreach (var tp in teleportPoints)
        {
            if (tp != null) return true;
        }
        return false;
    }

    void StartTeleportRoutine()
    {
        isTeleporting = true;
        teleportTimer = 0f;
        nextTeleportTime = Time.time + teleportInterval;

        Ha.AudioManager.Instance?.PlayBossSpawnStart();

        if (anim != null) anim.SetTrigger("Teleport");
    }

    public void Event_HideAndMove()
    {
        if (sr != null) sr.enabled = false;

        if (teleportPoints != null && teleportPoints.Length > 0)
        {
            var validPoints = new System.Collections.Generic.List<Transform>();
            foreach (var p in teleportPoints) if (p != null) validPoints.Add(p);

            if (validPoints.Count > 0)
            {
                int randomIndex = Random.Range(0, validPoints.Count);
                transform.position = validPoints[randomIndex].position;
            }
        }

        if (anim != null) anim.SetTrigger("Spawn");
    }

    public void Event_ShowBoss()
    {
        if (sr != null) sr.enabled = true;
        Ha.AudioManager.Instance?.PlayBossSpawn();
    }

    public void Event_FinishTeleport()
    {
        isTeleporting = false;
        teleportTimer = 0f;
        if (sr != null) sr.enabled = true;
    }

    void HandleCombat(float dist)
    {
        if (player == null || combat == null) return;

        float dirX = player.position.x - transform.position.x;
        if (dirX > 0.1f && !isFacingRight) Flip();
        else if (dirX < -0.1f && isFacingRight) Flip();

        if (dist <= combat.attackRange)
        {
            if (combat.CanAttack())
            {
                combat.Attack();
            }
        }
    }

    void Flip()
    {
        isFacingRight = !isFacingRight;
        transform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, transform.localScale.z);
    }
}
}
