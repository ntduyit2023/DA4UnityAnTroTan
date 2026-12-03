using UnityEngine;

public class BossFireball : MonoBehaviour
{
    [Header("Projectile Setting")]
    public float speed = 12f;
    public int damage = 30;
    public float destroyTime = 4f; 
    public float proximityHitRadius = 1.0f;
    
    private Rigidbody2D rb;
    private Vector2 moveDirection = Vector2.zero;
    private bool hasHit = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody2D>();
        }
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
    }
    
    void Start()
    {
        Destroy(gameObject, destroyTime);
    }

    public void SetDirection(Vector2 dir)
    {
        moveDirection = dir.normalized;
        float angle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(new Vector3(0, 0, angle));

        if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
        {
            rb.linearVelocity = moveDirection * speed;
        }
    }

    void Update()
    {
        if (hasHit) return;

        if (moveDirection != Vector2.zero)
        {
            if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
            {
                rb.linearVelocity = moveDirection * speed;
            }
            else
            {
                transform.position += (Vector3)(moveDirection * speed * Time.deltaTime);
            }
        }

        // Quét chủ động quanh đầu đạn để đảm bảo 100% chạm trúng Player
        CheckProximityHit();
    }

    private void CheckProximityHit()
    {
        if (hasHit) return;

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, proximityHitRadius);
        foreach (Collider2D hit in hits)
        {
            if (hit == null || hit.gameObject == gameObject) continue;
            
            // Bỏ qua Boss
            if (hit.CompareTag("Enemy") || hit.CompareTag("Boss") || 
                hit.GetComponentInParent<BossHealth>() != null || 
                hit.GetComponentInParent<BossAI>() != null) continue;

            Nhan.PlayerHealth nhanHealth = hit.GetComponent<Nhan.PlayerHealth>() ?? hit.GetComponentInParent<Nhan.PlayerHealth>();
            Dat.PlayerHealth datHealth = hit.GetComponent<Dat.PlayerHealth>() ?? hit.GetComponentInParent<Dat.PlayerHealth>();

            if (nhanHealth != null || datHealth != null)
            {
                HandleHit(hit);
                return;
            }
        }
    }

    void OnTriggerEnter2D(Collider2D hitInfo)
    {
        HandleHit(hitInfo);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision != null)
        {
            HandleHit(collision.collider);
        }
    }

    private void HandleHit(Collider2D hitInfo)
    {
        if (hasHit || hitInfo == null || hitInfo.gameObject == gameObject) return;

        // Bỏ qua Boss và các Hitbox của Boss
        if (hitInfo.CompareTag("Enemy") || hitInfo.CompareTag("Boss") || 
            hitInfo.GetComponentInParent<BossHealth>() != null || 
            hitInfo.GetComponentInParent<BossAI>() != null) 
        {
            return;
        }

        // Quét tìm script máu của Player (cả Nhan và Dat)
        Nhan.PlayerHealth nhanHealth = hitInfo.GetComponent<Nhan.PlayerHealth>() ?? hitInfo.GetComponentInParent<Nhan.PlayerHealth>();
        Dat.PlayerHealth datHealth = hitInfo.GetComponent<Dat.PlayerHealth>() ?? hitInfo.GetComponentInParent<Dat.PlayerHealth>();
        
        bool dealtDamage = false;

        if (nhanHealth != null)
        {
            Debug.Log($"[BossFireball] >>> GÂY {damage} SÁT THƯƠNG cho Nhan Player!");
            nhanHealth.TakeDamage(damage);
            dealtDamage = true;
        }
        else if (datHealth != null)
        {
            Debug.Log($"[BossFireball] >>> GÂY {damage} SÁT THƯƠNG cho Dat Player!");
            datHealth.TakeDamage(damage);
            dealtDamage = true;
        }

        if (dealtDamage)
        {
            hasHit = true;
            SpawnHitEffect(transform.position);
            Destroy(gameObject);
            return;
        }

        // Nếu chạm phải 1 Trigger khác (như check trigger, camera, item) -> bỏ qua không nổ sớm
        if (hitInfo.isTrigger)
        {
            return;
        }

        // Đạn nổ khi đụng địa hình cứng (Ground, Wall)
        hasHit = true;
        SpawnHitEffect(transform.position);
        Destroy(gameObject);
    }

    // Hàm tạo Hạt Particle tỏa ra màu Vàng Đỏ
    private void SpawnHitEffect(Vector3 hitPosition)
    {
        // Khởi tạo một GameObject trống giữa không trung
        GameObject effectObj = new GameObject("HitParticleEffect");
        effectObj.transform.position = hitPosition;

        // Gắn môt máy tạo hạt vào
        ParticleSystem ps = effectObj.AddComponent<ParticleSystem>();
        
        // CẦN THIẾT: Dừng hệ thống trước khi thay đổi thông số động
        ps.Stop();
        
        // Cấu hình vòng đời hạt
        var main = ps.main;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.red, Color.yellow);
        main.loop = false;
        main.playOnAwake = true;

        // Thiết lập nổ tung tóe (Burst) thay vì phun liên tục
        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 15, 30) });

        // Hình bọt bung tròn
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.5f;

        // Hiệu ứng hạt mờ dần đi lúc tan
        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.red, 0.0f), new GradientColorKey(Color.yellow, 0.5f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1.0f, 0.0f), new GradientAlphaKey(0.0f, 1.0f) } // Trong suốt về cuối
        );
        colorOverLifetime.color = grad;

        // Code Renderer vật lý - Thiết lập hiển thị cho chế độ 2D
        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sortingLayerName = "Foreground"; // Mặc định vứt nó lên lớp ở trên để ko bị che
        renderer.sortingOrder = 99;

        // Bổ sung: Gắn Material mặc định để không bị lỗi màu Tím (Thiếu Shader)
        Shader spriteShader = Shader.Find("Sprites/Default");
        if (spriteShader != null)
        {
            renderer.material = new Material(spriteShader);
        }

        // Bắt đầu bắn hạt
        ps.Play();

        // Xóa rác hệ thống sau 1 giây (đủ để xem hạt bay)
        Destroy(effectObj, 1.5f);
    }
}
