using UnityEngine;
using System.Collections;

public class BossAI : MonoBehaviour
{
    [Header("Target & AI Scope")]
    public Transform player;         
    public float detectionRange = 25f; // Bán kính nhận diện
    
    [Header("Teleport Settings")]
    public Transform[] teleportPoints; // Kéo thả 4 điểm teleport vào đây
    public float teleportInterval = 5f; // Thời gian chờ để dịch chuyển
    public float teleportAnimDuration = 1f; // Thời gian chờ Animation Teleport chạy xong mới giật đi
    private float nextTeleportTime = 0f;
    private bool isTeleporting = false;
    private float teleportTimer = 0f;

    [Header("BGM Range (Nhạc đánh Boss)")]
    public float bgmTriggerRange = 40f; // Bán kính bắt đầu đổi sang nhạc nền 2
    private bool hasEncountered = false; // Đánh dấu đã gặp boss để chuyển nhạc

    // Hàm báo cáo trạng thái ra Console (chỉ dùng nội bộ)
    private void LogEncounter()
    {
        Debug.Log($"[BossAI] Player đã vào tầm đổi nhạc ({bgmTriggerRange}m). Nhạc bắt đầu chuyển mờ dần sang Nhạc Nền 2!");
        Ha.AudioManager.Instance?.PlayBGM(1);
    }

    private Rigidbody2D rb;
    private Animator anim;
    private BossCombat combat;
    private BossHealth health;
    private SpriteRenderer sr;
    public bool isFacingRight = true;

    // ── BIẾN DEBUFF ──
    [HideInInspector] public bool isStunned = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        combat = GetComponent<BossCombat>();
        health = GetComponent<BossHealth>();
        sr = GetComponent<SpriteRenderer>();
        
        // Cài đặt thời gian teleport lần đầu tiên
        nextTeleportTime = Time.time + teleportInterval;

        if (detectionRange < 25f) detectionRange = 25f;
    }

    void Update()
    {
        if (health != null && health.isDead) return;
        
        // Luôn tự động cập nhật Player đang active từ CharacterManager trong thời gian thực
        UpdatePlayerTarget();

        if (player == null) return;

        // Boss đứng im tại chỗ (bỏ thuộc tính di chuyển)
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        }

        // Bị choáng (Stun)
        if (isStunned) return;

        // Xử lý an toàn tránh bị kẹt trạng thái Teleport
        if (isTeleporting)
        {
            teleportTimer += Time.deltaTime;
            if (teleportTimer > 2.5f)
            {
                // Timeout an toàn: mở khóa boss nếu animation event bị lỗi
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

        // Kiểm tra logic Teleport (chỉ dịch chuyển nếu có điểm teleport hợp lệ)
        if (HasValidTeleportPoints() && Time.time >= nextTeleportTime)
        {
            StartTeleportRoutine();
            return;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, player.position);
        bool isPlayerAlive = IsTargetPlayerAlive();

        // Nhận diện Player (Tầm rất xa = 40m) để chuyển nhạc trước
        if (isPlayerAlive && distanceToPlayer <= bgmTriggerRange)
        {
            if (!hasEncountered)
            {
                hasEncountered = true;
                LogEncounter();
            }
        }

        // Nhận diện lại gần để chuyển trạng thái chiến đấu (quay mặt, tấn công tung skill)
        if (isPlayerAlive && distanceToPlayer <= detectionRange)
        {
            HandleCombat(distanceToPlayer);
        }
    }

    /// <summary>
    /// Luôn tìm đúng nhân vật người chơi đang điều khiển, ngay cả khi vừa đổi class
    /// </summary>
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
            // Fallback 1: Tìm GameObject tagged "Player" còn đang Active
            GameObject[] allPlayers = GameObject.FindGameObjectsWithTag("Player");
            foreach (var p in allPlayers)
            {
                if (p != null && p.activeInHierarchy)
                {
                    player = p.transform;
                    return;
                }
            }

            // Fallback 2: Tìm theo component PlayerHealth đang Active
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

        // Phát âm thanh bắt đầu skill Spawn (Ha AudioManager)
        Ha.AudioManager.Instance?.PlayBossSpawnStart();

        // Gọi Animation Teleport
        if (anim != null)
        {
            anim.SetTrigger("Teleport");
        }
    }

    // ==========================================
    // CÁC HÀM NÀY DÙNG ĐỂ GẮN VÀO ANIMATION EVENT TẠI KHUNG HÌNH (FRAME) LUÔN
    // ==========================================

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

        // Boss luôn lật mặt theo người chơi
        float dirX = player.position.x - transform.position.x;
        if (dirX > 0.1f && !isFacingRight) Flip();
        else if (dirX < -0.1f && isFacingRight) Flip();

        // Kiểm tra nếu trong tầm bắn thì tấn công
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
