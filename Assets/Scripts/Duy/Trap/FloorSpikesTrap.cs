using UnityEngine;
using System.Collections;

namespace Nhan
{
    /// <summary>
    /// ═══════════════════════════════════════════════════════════════════════
    /// BẪY CHÔNG GAI NHỌN SÀN ĐẤT (FLOOR SPIKES TRAP)
    /// ═══════════════════════════════════════════════════════════════════════
    /// 1. Bẫy nằm ẩn dưới mặt đất như bụi cây cỏ nhỏ vô hại.
    /// 2. Hỗ trợ 2 Chế độ hoạt động:
    ///    - SteppedTrigger: Kích hoạt khi Player bước chân vào vùng cảm ứng.
    ///    - PeriodicCycle: Chu kỳ hẹn giờ tự động phóng chông tuần hoàn (tạo làn sóng gai).
    /// 3. Hoạt ảnh 4 giai đoạn hoàn chỉnh:
    ///    - Dormant (Ẩn mình): Bụi cỏ nằm sát mặt đất.
    ///    - Telegraph (Cảnh báo): Rung lắc nhẹ 0.25s, nhú mũi chông để người chơi phản xạ né.
    ///    - Thrust / Active (Đâm chông): Chông phóng vọt lên cực nhanh, gây sát thương
    ///      và hất nhẹ người chơi lên cao.
    ///    - Retract (Thu hồi): Chông từ từ rút xuống đất và bước vào hồi chiêu.
    /// ═══════════════════════════════════════════════════════════════════════
    /// </summary>
    public class FloorSpikesTrap : MonoBehaviour
    {
        public enum SpikeTrapMode
        {
            SteppedTrigger, // Bước lên kích hoạt
            PeriodicCycle   // Chu kỳ tuần hoàn tự động
        }

        // ─── CHẾ ĐỘ BẪY ───────────────────────────────────────────────────
        [Header("=== CHẾ ĐỘ HOẠT ĐỘNG ===")]
        [Tooltip("Chế độ: Bước lên kích hoạt hoặc Chu kỳ tuần hoàn")]
        public SpikeTrapMode trapMode = SpikeTrapMode.SteppedTrigger;

        // ─── SÁT THƯƠNG & LỰC HẤT ──────────────────────────────────────────
        [Header("=== SÁT THƯƠNG & LỰC HẤT ===")]
        [Tooltip("Lượng sát thương khi chông đâm trúng người chơi")]
        public int damage = 30;

        [Tooltip("Lực hất văng người chơi lên cao khi bị chông đâm")]
        public float upwardKnockback = 4.5f;

        // ─── THỜI GIAN & CHU KỲ ───────────────────────────────────────────
        [Header("=== THỜI GIAN & CHU KỲ NHẤP NHÔ ===")]
        [Tooltip("Thời gian khựng nhú đầu gai cảnh báo trước khi đâm (giây)")]
        public float telegraphDelay = 0.3f;

        [Tooltip("Tốc độ chuyển từng nấc khi phóng gai (giây/nấc) - đâm nhanh, dứt khoát")]
        public float thrustFrameRate = 0.06f;

        [Tooltip("Thời gian gai khựng lại duy trì ở đỉnh cao nhất (giây)")]
        public float activeDuration = 0.45f;

        [Tooltip("Tốc độ chuyển từng nấc khi thu hồi gai (giây/nấc) - rút êm")]
        public float retractFrameRate = 0.08f;

        [Tooltip("Thời gian hồi chiêu trước khi có thể kích hoạt lại (chế độ SteppedTrigger)")]
        public float cooldown = 1.5f;

        [Tooltip("Khoảng thời gian nghỉ giữa các chu kỳ phóng gai (chế độ PeriodicCycle)")]
        public float cycleDormantTime = 1.5f;

        [Tooltip("Độ trễ nhịp khởi đầu (dùng để tạo sóng gai chạy nối tiếp giữa nhiều bẫy)")]
        public float cycleOffset = 0f;

        // ─── VÙNG KÍCH HOẠT (TRIGGER AREA) ────────────────────────────────
        [Header("=== VÙNG KÍCH HOẠT (TRIGGER AREA) ===")]
        [Tooltip("Kích thước vùng phát hiện người chơi bước lên (rộng x cao)")]
        public Vector2 triggerSize = new Vector2(1.2f, 1.2f);

        [Tooltip("Tọa độ lệch tâm của vùng phát hiện (chiều cao tính từ chân bẫy)")]
        public Vector2 triggerOffset = new Vector2(0f, 0.6f);

        [Tooltip("Layer của người chơi (mặc định tìm layer Player)")]
        public LayerMask playerLayer;

        // ─── SPRITE RESOURCES ─────────────────────────────────────────────
        [Header("=== HOẠT ẢNH SPRITE (12 FRAMES) ===")]
        [Tooltip("Các frame ẩn mình / bụi cỏ tĩnh (Spikes_0 .. Spikes_3)")]
        public Sprite[] dormantSprites;

        [Tooltip("Frame cảnh báo nhú gai (Spikes_4)")]
        public Sprite telegraphSprite;

        [Tooltip("Các frame phóng gai lên cao (Spikes_5 .. Spikes_9)")]
        public Sprite[] thrustSprites;

        [Tooltip("Các frame rút gai xuống đất (Spikes_10 .. Spikes_11)")]
        public Sprite[] retractSprites;

        // ─── TRẠNG THÁI NỘI BỘ ────────────────────────────────────────────
        private enum TrapState { Dormant, Telegraph, Thrusting, Active, Retracting, Cooldown }
        private TrapState currentState = TrapState.Dormant;

        private SpriteRenderer spriteRenderer;
        private bool hasDealtDamageInCurrentThrust = false;
        private Coroutine activeTrapRoutine = null;

        // ═══════════════════════════════════════════════════════════════════
        // KHỞI TẠO
        // ═══════════════════════════════════════════════════════════════════

        private void OnValidate()
        {
            // Tự động đảm bảo chiều cao vùng kích hoạt đủ lớn để chạm chân/thân nhân vật
            if (triggerSize.y < 1.0f) triggerSize.y = 1.2f;
            if (triggerOffset.y < 0.5f) triggerOffset.y = 0.6f;
            if (thrustFrameRate <= 0.01f) thrustFrameRate = 0.06f;
            if (retractFrameRate <= 0.01f) retractFrameRate = 0.08f;
            if (telegraphDelay <= 0.05f) telegraphDelay = 0.3f;
            if (activeDuration <= 0.05f) activeDuration = 0.45f;
            if (cooldown <= 0.1f) cooldown = 1.5f;
            if (cycleDormantTime <= 0.1f) cycleDormantTime = 1.5f;
        }

        void Awake()
        {
            if (triggerSize.y < 1.0f) triggerSize.y = 1.2f;
            if (triggerOffset.y < 0.5f) triggerOffset.y = 0.6f;
            if (thrustFrameRate <= 0.01f) thrustFrameRate = 0.06f;
            if (retractFrameRate <= 0.01f) retractFrameRate = 0.08f;
            if (telegraphDelay <= 0.05f) telegraphDelay = 0.3f;
            if (activeDuration <= 0.05f) activeDuration = 0.45f;
            if (cooldown <= 0.1f) cooldown = 1.5f;
            if (cycleDormantTime <= 0.1f) cycleDormantTime = 1.5f;

            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null)
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();

            BoxCollider2D boxCol = GetComponent<BoxCollider2D>();
            if (boxCol == null)
            {
                boxCol = gameObject.AddComponent<BoxCollider2D>();
            }
            boxCol.isTrigger = true;
            boxCol.offset = triggerOffset;
            boxCol.size = triggerSize;

            if (playerLayer.value == 0)
            {
                playerLayer = LayerMask.GetMask("Player");
                if (playerLayer.value == 0) playerLayer = 1 << 8;
            }
        }

        void Start()
        {
            SetSpriteDormant();
            currentState = TrapState.Dormant;

            if (trapMode == SpikeTrapMode.PeriodicCycle)
            {
                activeTrapRoutine = StartCoroutine(PeriodicCycleRoutine());
            }
        }

        private void SetSpriteDormant()
        {
            hasDealtDamageInCurrentThrust = false;

            if (dormantSprites != null && dormantSprites.Length > 0 && spriteRenderer != null)
            {
                spriteRenderer.sprite = dormantSprites[0];
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // VÒNG LẶP UPDATE (CHO CHẾ ĐỘ BƯỚC LÊN KÍCH HOẠT)
        // ═══════════════════════════════════════════════════════════════════

        void Update()
        {
            if (trapMode == SpikeTrapMode.SteppedTrigger)
            {
                if (currentState == TrapState.Dormant && activeTrapRoutine == null)
                {
                    CheckPlayerSteppedOn();
                }
            }

            // Trong lúc chông đang đâm lên cao nhất, kiểm tra gây sát thương cho người chơi trong vùng
            if (currentState == TrapState.Thrusting || currentState == TrapState.Active)
            {
                CheckDamagePlayerInSpikes();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryTriggerFromCollider(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryTriggerFromCollider(other);
        }

        private void TryTriggerFromCollider(Collider2D col)
        {
            if (trapMode != SpikeTrapMode.SteppedTrigger) return;
            if (currentState != TrapState.Dormant || activeTrapRoutine != null) return;

            if (IsPlayer(col))
            {
                PlayerHealth hp = GetPlayerHealth(col);
                if (hp == null || !hp.isDead)
                {
                    activeTrapRoutine = StartCoroutine(TriggerSequence());
                }
            }
        }

        private bool IsPlayer(Collider2D col)
        {
            if (col == null) return false;
            if (col.CompareTag("Player")) return true;
            if (((1 << col.gameObject.layer) & playerLayer.value) != 0) return true;
            if (col.GetComponent<PlayerHealth>() != null || col.GetComponentInParent<PlayerHealth>() != null) return true;
            if (col.GetComponent<PlayerController>() != null || col.GetComponentInParent<PlayerController>() != null) return true;
            return false;
        }

        private PlayerHealth GetPlayerHealth(Collider2D col)
        {
            if (col == null) return null;
            return col.GetComponent<PlayerHealth>() ?? col.GetComponentInParent<PlayerHealth>();
        }

        private void CheckPlayerSteppedOn()
        {
            if (currentState != TrapState.Dormant || activeTrapRoutine != null) return;

            Vector2 origin = (Vector2)transform.position + triggerOffset;
            Collider2D[] hits = Physics2D.OverlapBoxAll(origin, triggerSize, 0f);

            foreach (var hit in hits)
            {
                if (hit == null || hit.gameObject == gameObject) continue;
                if (IsPlayer(hit))
                {
                    PlayerHealth hp = GetPlayerHealth(hit);
                    if (hp == null || !hp.isDead)
                    {
                        activeTrapRoutine = StartCoroutine(TriggerSequence());
                        break;
                    }
                }
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // CHUỖI KÍCH HOẠT: CẢNH BÁO -> ĐÂM GAI -> DUY TRÌ -> THU HỒI -> COOLDOWN
        // ═══════════════════════════════════════════════════════════════════

        private IEnumerator TriggerSequence()
        {
            // 1. CẢNH BÁO (TELEGRAPH) - Nhú mũi gai báo hiệu, không rung vị trí
            currentState = TrapState.Telegraph;
            if (telegraphSprite != null) spriteRenderer.sprite = telegraphSprite;

            if (telegraphDelay > 0f)
            {
                yield return new WaitForSeconds(telegraphDelay);
            }

            // 2. PHÓNG GAI NHỌN (THRUST) - Đâm vút lên dứt khoát
            currentState = TrapState.Thrusting;
            hasDealtDamageInCurrentThrust = false;

            float thrustDelay = thrustFrameRate > 0f ? thrustFrameRate : 0.06f;
            if (thrustSprites != null && thrustSprites.Length > 0)
            {
                for (int i = 0; i < thrustSprites.Length; i++)
                {
                    spriteRenderer.sprite = thrustSprites[i];
                    CheckDamagePlayerInSpikes();
                    yield return new WaitForSeconds(thrustDelay);
                }
            }

            // 3. KHỰNG LẠI DUY TRÌ Ở ĐỈNH CAO NHẤT (PEAK HOLD / ACTIVE DURATION)
            currentState = TrapState.Active;
            CheckDamagePlayerInSpikes();
            if (activeDuration > 0f)
            {
                yield return new WaitForSeconds(activeDuration);
            }

            // 4. THU HỒI GAI TỪ TỪ (RETRACT)
            currentState = TrapState.Retracting;
            float retractDelay = retractFrameRate > 0f ? retractFrameRate : 0.08f;
            if (retractSprites != null && retractSprites.Length > 0)
            {
                for (int i = 0; i < retractSprites.Length; i++)
                {
                    spriteRenderer.sprite = retractSprites[i];
                    yield return new WaitForSeconds(retractDelay);
                }
            }

            // 5. HỒI CHIÊU (COOLDOWN) - Giữ nguyên Cooldown cho tới khi hết giờ, KHÔNG ĐƯỢC sang Dormant sớm!
            currentState = TrapState.Cooldown;
            SetSpriteDormant();

            float waitTime = (trapMode == SpikeTrapMode.PeriodicCycle) ? cycleDormantTime : cooldown;
            if (waitTime > 0f)
            {
                yield return new WaitForSeconds(waitTime);
            }

            // Bẫy sẵn sàng kích hoạt lại
            currentState = TrapState.Dormant;
            activeTrapRoutine = null;
        }

        // ═══════════════════════════════════════════════════════════════════
        // CHU KỲ TUẦN HOÀN TỰ ĐỘNG (PERIODIC CYCLE)
        // ═══════════════════════════════════════════════════════════════════

        private IEnumerator PeriodicCycleRoutine()
        {
            if (cycleOffset > 0f)
            {
                yield return new WaitForSeconds(cycleOffset);
            }

            while (true)
            {
                yield return StartCoroutine(TriggerSequence());
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // GÂY SÁT THƯƠNG & HẤT LÙI NGƯỜI CHƠI
        // ═══════════════════════════════════════════════════════════════════

        private void CheckDamagePlayerInSpikes()
        {
            if (hasDealtDamageInCurrentThrust) return;

            Vector2 origin = (Vector2)transform.position + triggerOffset + new Vector2(0f, 0.3f);
            Vector2 damageBoxSize = new Vector2(triggerSize.x, triggerSize.y + 0.6f);

            Collider2D[] hits = Physics2D.OverlapBoxAll(origin, damageBoxSize, 0f);
            foreach (var hit in hits)
            {
                if (hit == null || hit.gameObject == gameObject) continue;
                if (IsPlayer(hit))
                {
                    PlayerHealth hp = GetPlayerHealth(hit);
                    if (hp != null && !hp.isDead)
                    {
                        hasDealtDamageInCurrentThrust = true;
                        hp.TakeDamage(damage);
                        Debug.Log($"[FloorSpikesTrap] 🩸 Gai nhọn đâm trúng {hp.gameObject.name}! Gây {damage} sát thương.");

                        // Hất người chơi nảy lên trời
                        Rigidbody2D rb = hp.GetComponent<Rigidbody2D>();
                        if (rb != null)
                        {
                            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
                            rb.AddForce(Vector2.up * upwardKnockback, ForceMode2D.Impulse);
                        }
                        break;
                    }
                }
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // GIZMOS TRỰC QUAN HÓA TRONG SCENE VIEW
        // ═══════════════════════════════════════════════════════════════════

        private void OnDrawGizmosSelected()
        {
            // Vùng kích hoạt giẫm lên (Màu vàng/xanh)
            Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.5f);
            Vector2 trigCenter = (Vector2)transform.position + triggerOffset;
            Gizmos.DrawCube(trigCenter, triggerSize);
            Gizmos.DrawWireCube(trigCenter, triggerSize);

            // Vùng đâm gai gây sát thương (Màu đỏ)
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.4f);
            Vector2 dmgCenter = trigCenter + new Vector2(0f, 0.25f);
            Vector2 dmgSize = new Vector2(triggerSize.x, triggerSize.y + 0.5f);
            Gizmos.DrawWireCube(dmgCenter, dmgSize);
        }
    }
}

