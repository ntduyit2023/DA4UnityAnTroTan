using UnityEngine;
using System.Collections;

namespace Nhan
{
    /// <summary>
    /// ═══════════════════════════════════════════════════════════════════════
    /// BẪY NHŨ ĐÁ RƠI (FALLING STALACTITE TRAP)
    /// ═══════════════════════════════════════════════════════════════════════
    /// Bẫy trần hang/hầm ngục:
    /// 1. Treo tĩnh trên trần hang, quét thẳng đứng xuống dưới.
    /// 2. Khi người chơi bước qua bên dưới: Rung lắc cảnh báo 0.35s (Telegraph).
    /// 3. Khối đá đứt lìa, rơi thẳng xuống đất bằng gia tốc trọng lực thực tế.
    /// 4. Đâm trúng người chơi -> Gây sát thương nặng (TakeDamage).
    /// 5. Chạm đất thật -> Vỡ vụn thành mảnh vụn và cát bụi (Shatter FX) tại đúng vị trí chạm.
    /// 6. Hỗ trợ tùy chọn Tái sinh (Respawn mọc lại đá mới sau vài giây) hoặc Rơi 1 lần.
    /// ═══════════════════════════════════════════════════════════════════════
    /// </summary>
    public class FallingStalactiteTrap : MonoBehaviour
    {
        // ─── THÔNG SỐ SÁT THƯƠNG ──────────────────────────────────────────
        [Header("=== SÁT THƯƠNG ===")]
        [Tooltip("Lượng sát thương khi nhũ đá đâm trúng người chơi")]
        public int damage = 35;

        [Tooltip("Lực đẩy lùi dính sàn khi bị đá đè trúng")]
        public float knockbackForce = 4f;

        // ─── THÔNG SỐ KÍCH HOẠT & RƠI ─────────────────────────────────────
        [Header("=== QUÉT DƯỚI & RƠI ===")]
        [Tooltip("Bề rộng vùng quét kích hoạt (mét)")]
        public float triggerWidth = 1.2f;

        [Tooltip("Khoảng cách tối đa quét xuống sàn (mét)")]
        public float maxDetectionDistance = 15f;

        [Tooltip("Gia tốc trọng lực rơi (càng lớn rơi càng nhanh)")]
        public float gravity = 25f;

        [Tooltip("Vận tốc rơi tối đa")]
        public float maxFallSpeed = 30f;

        [Tooltip("Khoảng cách rơi tối thiểu khỏi trần hang trước khi cho phép kích hoạt vỡ vụn khi chạm sàn (tránh nhận nhầm nóc hang)")]
        public float minFallDistance = 0.5f;

        // ─── THỜI GIAN ────────────────────────────────────────────────────
        [Header("=== THỜI GIAN ===")]
        [Tooltip("Thời gian rung lắc cảnh báo nứt đá trước khi buông rơi (giây)")]
        public float shakeDuration = 0.35f;

        [Tooltip("Độ mạnh khi rung lắc (mét)")]
        public float shakeIntensity = 0.06f;

        [Tooltip("Có mọc lại nhũ đá mới sau khi rơi không?")]
        public bool canRespawn = true;

        [Tooltip("Thời gian chờ để mọc lại nhũ đá mới (giây)")]
        public float respawnCooldown = 5.0f;

        // ─── LAYER MẶT ĐẤT & NGƯỜI CHƠI ───────────────────────────────────
        [Header("=== LAYER MỤC TIÊU ===")]
        [Tooltip("Layer mặt đất để đá va chạm vỡ vụn (mặc định sẽ tự tìm Ground/Default)")]
        public LayerMask groundLayer;

        [Tooltip("Layer của người chơi (mặc định sẽ tự tìm Player)")]
        public LayerMask playerLayer;

        // ─── SPRITE RESOURCES ─────────────────────────────────────────────
        [Header("=== SPRITE CHÍNH ===")]
        [Tooltip("Sprite nhũ đá nguyên vẹn treo trên trần")]
        public Sprite intactSprite;

        [Tooltip("Sprite mẩu đá gãy còn sót lại trên trần khi đá đã rơi")]
        public Sprite stubSprite;

        [Tooltip("Sprite khối đá đang rơi")]
        public Sprite fallingRockSprite;

        [Header("=== HOẠT ẢNH VỠ VỤN (SHATTER FX) ===")]
        [Tooltip("Các frame mảnh vỡ va đập tiếp đất")]
        public Sprite[] shatterSprites;

        [Header("=== HOẠT ẢNH MỌC LẠI (REGROW) ===")]
        [Tooltip("Các frame nhú mầm mọc dài ra")]
        public Sprite[] regrowSprites;

        // ─── TRẠNG THÁI NỘI BỘ ────────────────────────────────────────────
        private enum TrapState { Hanging, Shaking, Falling, Shattered, Regrowing }
        private TrapState currentState = TrapState.Hanging;

        private SpriteRenderer ceilingRenderer;
        private GameObject fallingRockObj;
        private SpriteRenderer fallingRockRenderer;
        private GameObject shatterFxObj;
        private SpriteRenderer shatterFxRenderer;

        private Vector3 initialLocalPos;
        private float currentFallSpeed = 0f;
        private Vector3 currentRockPos;

        // ═══════════════════════════════════════════════════════════════════
        // KHỞI TẠO
        // ═══════════════════════════════════════════════════════════════════

        void Awake()
        {
            ceilingRenderer = GetComponent<SpriteRenderer>();
            if (ceilingRenderer == null)
                ceilingRenderer = gameObject.AddComponent<SpriteRenderer>();

            initialLocalPos = transform.position;

            // Tự động kiểm tra và gán Player Layer nếu chưa có
            if (playerLayer.value == 0)
            {
                playerLayer = LayerMask.GetMask("Player");
                if (playerLayer.value == 0) playerLayer = 1 << 8;
            }

            // Giới hạn khoảng cách an toàn tránh nhận nhầm trần hang nhưng vẫn nhận đất sớm
            minFallDistance = Mathf.Clamp(minFallDistance, 0.2f, 0.6f);

            // Đảm bảo Ground Layer luôn bao gồm cả Layer 'Ground', 'Default' và 'Detail'
            int groundMask = LayerMask.GetMask("Ground", "Default", "Detail");
            if (groundMask == 0) groundMask = 1 | (1 << 6) | (1 << 7);
            groundLayer |= groundMask;

            // Tạo GameObject con đại diện cho Khối đá rơi
            CreateRockAndFxObjects();
        }

        void Start()
        {
            ResetTrap();
        }

        private void CreateRockAndFxObjects()
        {
            // 1. Khối đá rơi
            fallingRockObj = new GameObject("FallingRock");
            fallingRockObj.transform.SetParent(transform, false);
            fallingRockRenderer = fallingRockObj.AddComponent<SpriteRenderer>();
            fallingRockRenderer.sprite = fallingRockSprite;
            fallingRockRenderer.sortingOrder = ceilingRenderer.sortingOrder + 1;
            fallingRockObj.SetActive(false);

            // 2. Đối tượng hiệu ứng vỡ vụn (Shatter FX)
            shatterFxObj = new GameObject("ShatterFX");
            shatterFxObj.transform.SetParent(transform, false);
            shatterFxRenderer = shatterFxObj.AddComponent<SpriteRenderer>();
            shatterFxRenderer.sortingOrder = ceilingRenderer.sortingOrder + 2;
            shatterFxObj.SetActive(false);
        }

        private void ResetTrap()
        {
            currentState = TrapState.Hanging;
            currentFallSpeed = 0f;
            transform.position = initialLocalPos;

            if (ceilingRenderer != null && intactSprite != null)
            {
                ceilingRenderer.sprite = intactSprite;
                ceilingRenderer.enabled = true;
            }

            if (fallingRockObj != null) fallingRockObj.SetActive(false);
            if (shatterFxObj != null) shatterFxObj.SetActive(false);
        }

        // ═══════════════════════════════════════════════════════════════════
        // VÒNG LẶP CHÍNH
        // ═══════════════════════════════════════════════════════════════════

        void Update()
        {
            switch (currentState)
            {
                case TrapState.Hanging:
                    CheckPlayerUnderneath();
                    break;

                case TrapState.Falling:
                    HandleFalling();
                    break;

                default:
                    break;
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // DÒ TÌM NGƯỜI CHƠI BÊN DƯỚI
        // ═══════════════════════════════════════════════════════════════════

        private void CheckPlayerUnderneath()
        {
            Vector2 origin = transform.position;
            Vector2 boxSize = new Vector2(triggerWidth, 0.4f);

            RaycastHit2D hit = Physics2D.BoxCast(origin, boxSize, 0f, Vector2.down, maxDetectionDistance, playerLayer);

            if (hit.collider != null)
            {
                PlayerHealth hp = hit.collider.GetComponent<PlayerHealth>() ?? hit.collider.GetComponentInParent<PlayerHealth>();
                if (hp != null && !hp.isDead)
                {
                    StartCoroutine(TriggerFallSequence());
                }
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // CHUỖI KÍCH HOẠT: RUNG LẮC CẢNH BÁO -> RƠI
        // ═══════════════════════════════════════════════════════════════════

        private IEnumerator TriggerFallSequence()
        {
            currentState = TrapState.Shaking;
            float elapsed = 0f;

            Debug.Log("[FallingStalactite] ⚠️ Rung lắc cảnh báo đá sắp rơi!");

            // Rung lắc nhũ đá qua lại tạo cảm giác nứt gãy
            while (elapsed < shakeDuration)
            {
                float xOffset = Random.Range(-shakeIntensity, shakeIntensity);
                transform.position = new Vector3(initialLocalPos.x + xOffset, initialLocalPos.y, initialLocalPos.z);

                elapsed += Time.deltaTime;
                yield return null;
            }

            // Trả lại vị trí gốc và bắt đầu thả rơi
            transform.position = initialLocalPos;

            // Trần hang chuyển sang mẩu đá gãy
            if (ceilingRenderer != null && stubSprite != null)
            {
                ceilingRenderer.sprite = stubSprite;
            }

            // Bật khối đá rơi tự do từ ngay dưới chân mẩu đá gãy
            float stubHeight = (stubSprite != null) ? (stubSprite.rect.height / stubSprite.pixelsPerUnit) * Mathf.Abs(transform.lossyScale.y) : 0f;
            currentRockPos = transform.position + Vector3.down * (stubHeight * 0.8f);
            currentFallSpeed = 0f;

            if (fallingRockObj != null)
            {
                fallingRockObj.transform.position = currentRockPos;
                fallingRockObj.SetActive(true);
            }

            currentState = TrapState.Falling;
            Debug.Log("[FallingStalactite] 🪨 Khối đá đứt lìa khỏi trần, đang rơi!");
        }

        // ═══════════════════════════════════════════════════════════════════
        // XỬ LÝ KHỐI ĐÁ RƠI & VA CHẠM THỰC TẾ
        // ═══════════════════════════════════════════════════════════════════

        private void HandleFalling()
        {
            if (fallingRockObj == null) return;

            // Tăng tốc độ rơi theo gia tốc trọng lực
            currentFallSpeed = Mathf.Min(currentFallSpeed + gravity * Time.deltaTime, maxFallSpeed);
            float step = currentFallSpeed * Time.deltaTime;

            Vector3 nextPos = currentRockPos + Vector3.down * step;

            // Kích thước thực tế của khối đá rơi (đã tính scale của Transform)
            float scaleY = Mathf.Abs(transform.lossyScale.y);
            float scaleX = Mathf.Abs(transform.lossyScale.x);
            float actualRockHeight = 1.5f;
            float actualRockWidth = 0.8f;
            float pivotYNorm = 1f;

            if (fallingRockRenderer != null && fallingRockRenderer.sprite != null)
            {
                actualRockHeight = (fallingRockRenderer.sprite.rect.height / fallingRockRenderer.sprite.pixelsPerUnit) * scaleY;
                actualRockWidth = (fallingRockRenderer.sprite.rect.width / fallingRockRenderer.sprite.pixelsPerUnit) * scaleX;
                if (fallingRockRenderer.sprite.rect.height > 0)
                {
                    pivotYNorm = fallingRockRenderer.sprite.pivot.y / fallingRockRenderer.sprite.rect.height;
                }
            }

            // Tọa độ Y của mũi nhọn đá tại vị trí hiện tại và vị trí kế tiếp
            float currentTipY = currentRockPos.y - (pivotYNorm * actualRockHeight);
            float nextTipY = nextPos.y - (pivotYNorm * actualRockHeight);

            // 1. Kiểm tra va chạm với Player (dùng BoxCast quét dọc theo thân đá rơi)
            Vector2 playerBoxCenter = new Vector2(currentRockPos.x, currentTipY + actualRockHeight * 0.5f);
            Vector2 playerBoxSize = new Vector2(actualRockWidth * 0.85f, actualRockHeight);
            float playerSweepDist = step + 0.2f;

            RaycastHit2D playerHit = Physics2D.BoxCast(playerBoxCenter, playerBoxSize, 0f, Vector2.down, playerSweepDist, playerLayer);
            if (playerHit.collider != null)
            {
                PlayerHealth hp = playerHit.collider.GetComponent<PlayerHealth>() ?? playerHit.collider.GetComponentInParent<PlayerHealth>();
                if (hp != null && !hp.isDead)
                {
                    hp.TakeDamage(damage);
                    Debug.Log($"[FallingStalactite] 💥 Đá rơi đè trúng Player! Gây {damage} sát thương.");

                    // Hất nhẹ
                    Rigidbody2D playerRb = hp.GetComponent<Rigidbody2D>();
                    if (playerRb != null)
                    {
                        playerRb.AddForce(new Vector2(0f, -knockbackForce), ForceMode2D.Impulse);
                    }

                    Vector3 hitPt = playerHit.point != Vector2.zero ? (Vector3)playerHit.point : new Vector3(currentRockPos.x, currentTipY, 0f);
                    StartCoroutine(ShatterSequence(hitPt));
                    return;
                }
            }

            // 2. Kiểm tra va chạm với Mặt Đất (Ground / Chướng ngại vật / Dung nham)
            // Kích hoạt khi khối đá đã thực sự rơi cách xa trần hang (fallenDistance >= minFallDistance)
            float fallenDistance = initialLocalPos.y - currentRockPos.y;
            if (fallenDistance >= minFallDistance)
            {
                // Bề rộng quét va chạm: chỉ tập trung ở mũi nhọn nhũ đá (35% bề ngang), tránh cọ quẹt vách tường bên cạnh
                float tipWidth = Mathf.Max(0.2f, actualRockWidth * 0.35f);
                float castDistance = (currentTipY - nextTipY) + 0.25f;
                Vector2 boxCenter = new Vector2(currentRockPos.x, currentTipY + 0.05f);
                Vector2 boxSize = new Vector2(tipWidth, 0.15f);

                bool hasHitGround = false;
                Vector3 impactPoint = Vector3.zero;

                RaycastHit2D[] hits = Physics2D.BoxCastAll(boxCenter, boxSize, 0f, Vector2.down, castDistance, groundLayer);
                foreach (var hit in hits)
                {
                    if (hit.collider == null) continue;
                    // Bỏ qua chính trap hoặc object con
                    if (hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform)) continue;
                    // Bỏ qua Player (đã xử lý ở trên)
                    if (hit.collider.CompareTag("Player")) continue;

                    // Chỉ nhận diện các va chạm nằm ở vị trí mũi nhọn đá trở xuống (bỏ qua trần/vách phía trên)
                    if (hit.point.y <= currentTipY + 0.1f)
                    {
                        hasHitGround = true;
                        impactPoint = hit.point != Vector2.zero ? (Vector3)hit.point : new Vector3(currentRockPos.x, nextTipY, 0f);
                        break;
                    }
                }

                // Nếu chưa chạm, dùng thêm Linecast quét tia thẳng từ tâm mũi đá cũ đến mũi đá mới
                if (!hasHitGround)
                {
                    RaycastHit2D lineHit = Physics2D.Linecast(new Vector2(currentRockPos.x, currentTipY + 0.05f), new Vector2(nextPos.x, nextTipY - 0.2f), groundLayer);
                    if (lineHit.collider != null && lineHit.collider.transform != transform && !lineHit.collider.transform.IsChildOf(transform) && !lineHit.collider.CompareTag("Player"))
                    {
                        if (lineHit.point.y <= currentTipY + 0.1f)
                        {
                            hasHitGround = true;
                            impactPoint = lineHit.point;
                        }
                    }
                }

                // Kiểm tra dự phòng chống lọt sàn bằng OverlapCircle quanh mũi đá ở vị trí mới
                if (!hasHitGround)
                {
                    Collider2D[] overlaps = Physics2D.OverlapCircleAll(new Vector2(nextPos.x, nextTipY), tipWidth * 0.5f, groundLayer);
                    foreach (var col in overlaps)
                    {
                        if (col == null) continue;
                        if (col.transform == transform || col.transform.IsChildOf(transform)) continue;
                        if (col.CompareTag("Player")) continue;

                        hasHitGround = true;
                        impactPoint = new Vector3(nextPos.x, nextTipY, 0f);
                        break;
                    }
                }

                if (hasHitGround)
                {
                    StartCoroutine(ShatterSequence(impactPoint));
                    return;
                }
            }

            // Nếu chưa chạm gì -> Tiếp tục rơi xuống
            currentRockPos = nextPos;
            fallingRockObj.transform.position = currentRockPos;

            // Giới hạn rơi tối đa để không rơi vô tận vào hư vô
            if (Mathf.Abs(currentRockPos.y - initialLocalPos.y) > maxDetectionDistance + 5f)
            {
                StartCoroutine(ShatterSequence(currentRockPos));
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // HIỆU ỨNG VỠ VỤN TIẾP ĐẤT (SHATTER FX) & TÁI SINH
        // ═══════════════════════════════════════════════════════════════════

        private IEnumerator ShatterSequence(Vector3 impactPoint)
        {
            currentState = TrapState.Shattered;

            // Ẩn khối đá rơi
            if (fallingRockObj != null) fallingRockObj.SetActive(false);

            // Bật hiệu ứng vỡ vụn tại đúng tọa độ mặt đất
            if (shatterFxObj != null && shatterSprites != null && shatterSprites.Length > 0)
            {
                shatterFxObj.transform.position = impactPoint;
                shatterFxObj.SetActive(true);

                // Chạy lần lượt các frame vỡ mảnh -> vụn đá -> cát bụi
                for (int i = 0; i < shatterSprites.Length; i++)
                {
                    shatterFxRenderer.sprite = shatterSprites[i];
                    yield return new WaitForSeconds(0.08f);
                }

                shatterFxObj.SetActive(false);
            }

            Debug.Log("[FallingStalactite] 💥 Đá đã vỡ vụn tan tành trên mặt đất!");

            // Xử lý Tái sinh (Respawn)
            if (canRespawn)
            {
                yield return StartCoroutine(RegrowSequence());
            }
            else
            {
                // Không tái sinh: giữ nguyên mẩu đá gãy vĩnh viễn
                Debug.Log("[FallingStalactite] Bẫy dùng 1 lần (One-shot) - Kết thúc.");
            }
        }

        private IEnumerator RegrowSequence()
        {
            currentState = TrapState.Regrowing;

            // Đợi hồi chiêu
            yield return new WaitForSeconds(respawnCooldown);

            Debug.Log("[FallingStalactite] 🌱 Nhũ đá mới đang mọc dần từ trần...");

            // Chạy các frame mọc mầm đá dài dần xuống
            if (regrowSprites != null && regrowSprites.Length > 0)
            {
                for (int i = 0; i < regrowSprites.Length; i++)
                {
                    if (ceilingRenderer != null)
                        ceilingRenderer.sprite = regrowSprites[i];

                    yield return new WaitForSeconds(0.4f);
                }
            }

            // Trở lại trạng thái nguyên vẹn sẵn sàng
            ResetTrap();
            Debug.Log("[FallingStalactite] ✅ Nhũ đá đã tái sinh hoàn chỉnh!");
        }

        // ═══════════════════════════════════════════════════════════════════
        // GIZMOS TRỰC QUAN TRONG SCENE VIEW
        // ═══════════════════════════════════════════════════════════════════

        private void OnDrawGizmosSelected()
        {
            Vector3 top = transform.position;
            Vector3 bottom = top + Vector3.down * maxDetectionDistance;

            // Vẽ tia rơi và hộp quét kích hoạt bên dưới
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.7f);
            Gizmos.DrawLine(top + Vector3.left * (triggerWidth * 0.5f), bottom + Vector3.left * (triggerWidth * 0.5f));
            Gizmos.DrawLine(top + Vector3.right * (triggerWidth * 0.5f), bottom + Vector3.right * (triggerWidth * 0.5f));
            Gizmos.DrawLine(top + Vector3.left * (triggerWidth * 0.5f), top + Vector3.right * (triggerWidth * 0.5f));
            Gizmos.DrawLine(bottom + Vector3.left * (triggerWidth * 0.5f), bottom + Vector3.right * (triggerWidth * 0.5f));

            // Tia trung tâm màu vàng
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(top, bottom);
        }

        private void OnDrawGizmos()
        {
            // Điểm neo nhỏ trên trần
            Gizmos.color = new Color(0.8f, 0.4f, 0.1f, 0.8f);
            Gizmos.DrawSphere(transform.position, 0.1f);
        }
    }
}

