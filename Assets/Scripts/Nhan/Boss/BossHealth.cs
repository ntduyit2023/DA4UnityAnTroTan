using UnityEngine;
using System.Collections;
using Duy;

public class BossHealth : MonoBehaviour
{
    [Header("Health Settings")]
    public int maxHealth = 500;
    private int currentHealth;
    public int CurrentHealth => currentHealth;  // getter cho HealthBar — không đổi logic
    public bool isDead = false;
    public bool IsDead => isDead;

    private Animator anim;
    private BossCombat combat;
    private SpriteRenderer sr;

    // ── BIẾN DEBUFF ──
    [HideInInspector] public float damageTakenMultiplier = 1f;

    void Awake()
    {
        anim = GetComponent<Animator>();
        combat = GetComponent<BossCombat>();
        sr = GetComponent<SpriteRenderer>(); // Lấy Sprite để đổi màu nhấp nháy
        currentHealth = maxHealth;
    }

    public void TakeDamage(int damage)
    {
        TakeDamage(damage, false, false);
    }

    public void TakeDamage(int damage, bool isCrit, bool isDoT)
    {
        if (isDead) return;
        
        int finalDamage = Mathf.RoundToInt(damage * damageTakenMultiplier);
        currentHealth -= finalDamage;

        // ★ HIỂN THỊ SỐ SÁT THƯƠNG NẢY LÊN ★
        DamagePopup.Create(transform.position, finalDamage, isCrit, isDoT);
        
        anim.SetTrigger("hit");
        // Phát âm thanh Boss bị đánh trúng (Ha AudioManager)
        GetComponent<Ha.BossSoundController>()?.OnBossHurt();
        
        // Thêm tính năng phản hồi nhấp nháy đỏ máu
        if (sr != null)
        {
            StopCoroutine("FlashRoutine"); // Chặn luồng blink cũ đề phòng chém quá nhanh
            StartCoroutine("FlashRoutine");
        }
        
        if (currentHealth <= 0) Die();
    }

    IEnumerator FlashRoutine()
    {
        // Nhấp nháy 2 cái liên tục
        for (int i = 0; i < 2; i++)
        {
            // Pha màu đỏ tươi và làm mờ thân thể đi một chút để tạo cảm giác chớp giật
            sr.color = new Color(1f, 0.2f, 0.2f, 0.8f); 
            yield return new WaitForSeconds(0.08f);
            
            // Trả về màu gốc (Màu Trắng trong Unity là hoàn toàn không bị ám màu)
            sr.color = Color.white; 
            yield return new WaitForSeconds(0.08f);
        }
    }

    void Die()
    {
        isDead = true;
        // Phát âm thanh Boss chết (Ha AudioManager)
        Ha.AudioManager.Instance?.PlayBossDeath();

        // Chuyển lại nhạc nền 1 (tuỳ chọn — thường game sẽ đổi lại nhạc êm dịu khi qua màn)
        Ha.AudioManager.Instance?.PlayBGM(0);

        // Báo GameManager: người chơi đã thắng — dừng timer và hiện màn Victory
        if (Nhan.GameManager.Instance != null)
            Nhan.GameManager.Instance.TriggerVictory();

        anim.SetBool("isDead", true);

        // Đảm bảo lúc chết màu bị reset về bình thường
        if (sr != null) sr.color = Color.white;

        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.simulated = false; // Ngắt vật lý để xác chết không rơi xuyên tường
        
        Collider2D coll = GetComponent<Collider2D>();
        if (coll != null) coll.enabled = false;
        
        this.enabled = false; 
        
        // Hẹn 10 giây nếu lỡ bạn quên không set Event thì hệ thống vẫn biết đường dọn rác
        Destroy(gameObject, 10f); 
    }

    // ==========================================
    // CÁCH DÙNG: Mở bảng Animation của Boss, chọn Clip "Dead"
    // Di chuyển tới con frame ảnh cuối cùng (lúc xác tan thành cát hoặc gục đầu nghỉ ngơi)
    // Add Animation Event và trỏ vào Event_DestroyBoss()
    // ==========================================
    public void Event_DestroyBoss()
    {
        // Khi gọi tới thì xác chết Boss sẽ tự động bị dọn dẹp khỏi giao diện
        Destroy(gameObject);
    }
}
