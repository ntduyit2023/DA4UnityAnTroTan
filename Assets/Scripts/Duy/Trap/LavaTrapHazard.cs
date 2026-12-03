using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections;
using System.Collections.Generic;

namespace Nhan
{
    /// <summary>
    /// ═══════════════════════════════════════════════════════════════════════
    /// BẪY DUNG NHAM (LAVA TRAP HAZARD) — CHUẨN CỨU HỘ VỀ BỜ & HIỆU ỨNG KHÓI
    /// ═══════════════════════════════════════════════════════════════════════
    /// Cơ chế hoạt động:
    /// 1. Tự động ghi nhớ vị trí an toàn cuối cùng trên bờ (Last Safe Ground Tracking):
    ///    - Khi nhân vật đứng trên nền đất cứng (Layer Ground, không có dung nham)
    ///      -> Tọa độ an toàn được liên tục cập nhật.
    /// 2. Khi nhân vật rơi xuống hồ dung nham:
    ///    - Gây sát thương bỏng (mặc định 15 HP; giảm 50% nếu đã tu luyện Hệ Lửa).
    ///    - Bốc lên các cụm khói nhiệt (Steam/Smoke Puffs) tại điểm tiếp xúc dung nham.
    ///    - Hoàn toàn KHÔNG dùng sprite lửa cháy.
    ///    - Nếu còn sống: Lập tức cứu hộ đưa nhân vật nảy bật về mép bờ an toàn gần nhất (Safe Ground Recovery)!
    /// 3. Khi về bờ an toàn:
    ///    - Nhấp nháy mờ bất tử (i-frame 1.2s) tiêu chuẩn để người chơi định thần lại.
    ///    - Khóa nhẹ input 0.25s để tránh người chơi bấm nhầm chạy ngược vào hố.
    /// ═══════════════════════════════════════════════════════════════════════
    /// </summary>
    public class LavaTrapHazard : MonoBehaviour
    {
        // ─── CÀI ĐẶT CỨU HỘ VỀ BỜ (SAFE GROUND RESCUE) ─────────────────────
        [Header("=== CƠ CHẾ CỨU HỘ VỀ BỜ (SAFE GROUND RESCUE) ===")]
        [Tooltip("Bật cơ chế đưa nhân vật về mép bờ an toàn gần nhất khi rớt xuống dung nham (chuẩn Hollow Knight / Celeste)")]
        public bool enableSafeGroundRescue = true;

        [Tooltip("Sát thương một lần khi rớt xuống dung nham")]
        public int lavaImpactDamage = 15;

        [Tooltip("Thời gian bất tử (i-frames nhấp nháy) sau khi được cứu về bờ (giây)")]
        public float rescueInvincibilityDuration = 1.2f;

        [Tooltip("Lực nảy nhẹ lên khi đáp xuống bờ an toàn")]
        public float rescueLandingBounce = 3.0f;

        [Tooltip("Layer mặt đất hợp lệ để tính là bờ an toàn")]
        public LayerMask groundLayer;

        // ─── CÀI ĐẶT SÁT THƯƠNG DỰ PHÒNG (NẾU TẮT CỨU HỘ) ──────────────────
        [Header("=== SÁT THƯƠNG DỰ PHÒNG (NẾU TẮT CỨU HỘ) ===")]
        public int damagePerTick = 10;
        public float tickInterval = 0.5f;

        // ─── QUẢN LÝ NỘI BỘ ──────────────────────────────────────────────
        private readonly Dictionary<PlayerHealth, Vector3> lastSafePositions = new Dictionary<PlayerHealth, Vector3>();
        private readonly HashSet<PlayerHealth> recoveringPlayers = new HashSet<PlayerHealth>();

        private Tilemap lavaTilemap;
        private float tileScanTimer = 0f;
        private static Sprite cachedSoftSmokeSprite;

        void Awake()
        {
            lavaTilemap = GetComponent<Tilemap>();

            if (groundLayer.value == 0)
            {
                groundLayer = LayerMask.GetMask("Ground", "Default");
                if (groundLayer.value == 0) groundLayer = (1 << 6) | 1;
            }
        }

        void Update()
        {
            // 1. Quét tìm và ghi nhớ bờ đất an toàn cuối cùng của người chơi
            UpdateSafeGroundTracking();

            // 2. Quét kiểm tra người chơi chạm vào ô dung nham trên Tilemap
            tileScanTimer += Time.deltaTime;
            if (tileScanTimer >= 0.05f)
            {
                tileScanTimer = 0f;
                ScanPlayersOnLavaTilemap();
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // THEO DÕI BỜ ĐẤT AN TOÀN CUỐI CÙNG (LAST SAFE GROUND TRACKING)
        // ═══════════════════════════════════════════════════════════════════

        private void UpdateSafeGroundTracking()
        {
            var allPlayers = FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None);
            for (int i = 0; i < allPlayers.Length; i++)
            {
                var hp = allPlayers[i];
                if (hp == null || hp.isDead || recoveringPlayers.Contains(hp)) continue;

                Vector3 pos = hp.transform.position;

                // Kiểm tra chân người chơi
                Vector2 footPos = new Vector2(pos.x, pos.y - 0.45f);
                RaycastHit2D hit = Physics2D.Raycast(footPos, Vector2.down, 0.5f, groundLayer);

                if (hit.collider != null && !hit.collider.isTrigger && hit.normal.y > 0.65f)
                {
                    // Đảm bảo không nằm trên ô dung nham
                    if (lavaTilemap != null)
                    {
                        Vector3Int cellFoot = lavaTilemap.WorldToCell(footPos);
                        Vector3Int cellHit = lavaTilemap.WorldToCell(hit.point);
                        Vector3Int cellBelow = lavaTilemap.WorldToCell(hit.point + Vector2.down * 0.3f);

                        if (lavaTilemap.HasTile(cellFoot) || lavaTilemap.HasTile(cellHit) || lavaTilemap.HasTile(cellBelow))
                        {
                            continue; // Đang ở trong/sát dung nham -> Không phải bờ an toàn!
                        }
                    }

                    // Lưu vị trí an toàn hợp lệ
                    lastSafePositions[hp] = new Vector3(hit.point.x, hit.point.y + 0.15f, pos.z);
                }
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // PHÁT HIỆN CHẠM DUNG NHAM (COLLIDER & TILEMAP SCAN)
        // ═══════════════════════════════════════════════════════════════════

        private void ScanPlayersOnLavaTilemap()
        {
            if (lavaTilemap == null) return;

            var allPlayers = FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None);
            for (int i = 0; i < allPlayers.Length; i++)
            {
                var hp = allPlayers[i];
                if (hp == null || hp.isDead || recoveringPlayers.Contains(hp)) continue;

                Vector3 pos = hp.transform.position;
                Vector3Int cellCenter = lavaTilemap.WorldToCell(pos);
                Vector3Int cellFeet = lavaTilemap.WorldToCell(pos + Vector3.down * 0.4f);
                Vector3Int cellBelow = lavaTilemap.WorldToCell(pos + Vector3.down * 0.8f);

                bool inLava = lavaTilemap.HasTile(cellCenter) || 
                              lavaTilemap.HasTile(cellFeet) || 
                              lavaTilemap.HasTile(cellBelow);

                if (inLava)
                {
                    TriggerLavaInteraction(hp, pos);
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            HandleTriggerContact(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            HandleTriggerContact(other);
        }

        private void HandleTriggerContact(Collider2D other)
        {
            if (other == null || other.isTrigger) return;

            PlayerHealth hp = other.GetComponent<PlayerHealth>() ?? other.GetComponentInParent<PlayerHealth>();
            if (hp == null || hp.isDead || recoveringPlayers.Contains(hp)) return;

            TriggerLavaInteraction(hp, other.transform.position);
        }

        // ═══════════════════════════════════════════════════════════════════
        // XỬ LÝ KHI RƠI VÀO DUNG NHAM
        // ═══════════════════════════════════════════════════════════════════

        private void TriggerLavaInteraction(PlayerHealth hp, Vector3 contactPos)
        {
            if (hp == null || hp.isDead || recoveringPlayers.Contains(hp)) return;

            if (enableSafeGroundRescue)
            {
                // 1. Tính toán sát thương (Giảm 50% nếu nhân vật tu luyện Hệ Lửa)
                int damage = lavaImpactDamage;
                if (SkillTreeManager.Instance != null && SkillTreeManager.Instance.HasUnlockedElement(ElementType.Fire))
                {
                    damage = Mathf.Max(1, damage / 2);
                    Debug.Log($"[LavaTrapHazard] 🛡️ {hp.gameObject.name} được Hỏa Thuật bảo hộ: Giảm 50% sát thương dung nham!");
                }

                // 2. Trừ máu
                hp.TakeHazardDamage(damage, triggerHitAnim: true,
                    partyHandoffPosition: GetRescuePosition(hp));
                Debug.Log($"[LavaTrapHazard] 🔥 {hp.gameObject.name} rơi vào dung nham! Trừ {damage} HP. HP còn lại: {hp.CurrentHealth}/{hp.maxHealth}");

                // 3. Hiệu ứng Khói bốc lên tại điểm nhảy vào dung nham (CHỈ DÙNG KHÓI, KHÔNG DÙNG LỬA)
                Vector3 smokePos = new Vector3(contactPos.x, contactPos.y - 0.1f, 0f);
                SpawnLavaSteam(smokePos);

                // 4. Nếu cạn máu -> Chết tự nhiên
                if (hp.isDead || hp.CurrentHealth <= 0)
                {
                    Debug.Log($"[LavaTrapHazard] 💀 {hp.gameObject.name} đã ngã gục trong hồ dung nham.");
                    return;
                }

                // 5. Nếu còn sống -> Bắt đầu chuỗi Cứu hộ đưa về bờ an toàn
                StartCoroutine(SafeGroundRescueSequence(hp));
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // CHUỖI CỨU HỘ VỀ BỜ AN TOÀN (SAFE GROUND RESCUE SEQUENCE)
        // ═══════════════════════════════════════════════════════════════════

        private Vector3 GetRescuePosition(PlayerHealth hp)
        {
            Vector3 safePosition = lastSafePositions.TryGetValue(hp, out Vector3 recordedPos)
                ? recordedPos
                : hp.transform.position + Vector3.up * 2f;
            return safePosition + Vector3.up * 0.25f;
        }

        private IEnumerator SafeGroundRescueSequence(PlayerHealth hp)
        {
            recoveringPlayers.Add(hp);

            Rigidbody2D rb = hp.GetComponent<Rigidbody2D>();
            PlayerController ctrl = hp.GetComponent<PlayerController>();
            SpriteRenderer sr = hp.GetComponentInChildren<SpriteRenderer>();

            Color originalColor = sr != null ? sr.color : Color.white;

            // Dừng ngay vận tốc rơi
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }

            // Tạm khóa input điều khiển 0.25s để tránh người chơi bấm nhầm chạy ngược vào hố
            if (ctrl != null)
            {
                ctrl.enabled = false;
            }

            yield return new WaitForSeconds(0.1f);

            // Đưa nhân vật về đứng trên bờ an toàn
            hp.transform.position = GetRescuePosition(hp);

            // Nảy nhẹ lên mặt đất an toàn
            if (rb != null)
            {
                rb.linearVelocity = new Vector2(0f, rescueLandingBounce);
            }

            // Mở lại phím di chuyển sau khi đã tiếp đất
            yield return new WaitForSeconds(0.2f);
            if (ctrl != null)
            {
                ctrl.enabled = true;
            }

            // Chuỗi Bất tử (i-frame 1.2s): Nhấp nháy mờ tiêu chuẩn để người chơi định thần lại (hoàn toàn không gắn lửa)
            float elapsed = 0f;
            float blinkTimer = 0f;
            bool isAlphaDim = false;

            while (elapsed < rescueInvincibilityDuration && hp != null && !hp.isDead)
            {
                elapsed += Time.deltaTime;
                blinkTimer += Time.deltaTime;

                if (blinkTimer >= 0.08f)
                {
                    blinkTimer = 0f;
                    isAlphaDim = !isAlphaDim;
                }

                if (sr != null)
                {
                    Color c = originalColor;
                    c.a = isAlphaDim ? 0.35f : 1f;
                    sr.color = c;
                }

                yield return null;
            }

            if (sr != null)
            {
                sr.color = originalColor;
            }

            recoveringPlayers.Remove(hp);
            Debug.Log($"[LavaTrapHazard] ✨ {hp.gameObject.name} đã hồi phục an toàn trên bờ!");
        }

        // ═══════════════════════════════════════════════════════════════════
        // HIỆU ỨNG HÌNH ẢNH: KHÓI BỐC LÊN KHI NHẢY VÀO DUNG NHAM
        // ═══════════════════════════════════════════════════════════════════

        private void SpawnLavaSteam(Vector3 origin)
        {
            // Bốc lên 5 cụm khói lan tỏa tự nhiên từ điểm tiếp xúc
            for (int i = 0; i < 5; i++)
            {
                Vector3 puffPos = origin + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0f, 0.25f), 0f);
                SpawnSteamPuff(puffPos);
            }
        }

        private void SpawnSteamPuff(Vector3 origin)
        {
            GameObject steam = new GameObject("LavaSteamPuff");
            steam.transform.position = origin;
            float startScale = Random.Range(0.4f, 0.65f);
            steam.transform.localScale = Vector3.one * startScale;

            SpriteRenderer sr = steam.AddComponent<SpriteRenderer>();
            sr.sprite = GetSoftCircleSprite();
            // Màu khói xám than / xám tro tự nhiên
            sr.color = new Color(0.4f, 0.4f, 0.42f, 0.7f);
            sr.sortingLayerName = "Default";
            sr.sortingOrder = 20;

            StartCoroutine(AnimateSteamPuff(steam, sr, startScale));
        }

        private IEnumerator AnimateSteamPuff(GameObject steam, SpriteRenderer sr, float startScale)
        {
            float timer = 0f;
            float duration = Random.Range(0.7f, 1.1f);
            // Khói bay lên cao và tản nhẹ sang hai bên
            Vector3 driftSpeed = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(1.5f, 2.5f), 0f);

            while (timer < duration && steam != null)
            {
                timer += Time.deltaTime;
                float progress = timer / duration;

                steam.transform.position += driftSpeed * Time.deltaTime;
                steam.transform.localScale = Vector3.one * Mathf.Lerp(startScale, startScale * 2.5f, progress);

                if (sr != null)
                {
                    Color c = sr.color;
                    c.a = Mathf.Lerp(0.7f, 0f, progress * progress);
                    sr.color = c;
                }
                yield return null;
            }
            if (steam != null) Destroy(steam);
        }

        // ═══════════════════════════════════════════════════════════════════
        // SPRITE TRÒN MỀM TỰ SINH TRONG RUNTIME (KHÔNG LO LỖI ASSET)
        // ═══════════════════════════════════════════════════════════════════

        private static Sprite GetSoftCircleSprite()
        {
            if (cachedSoftSmokeSprite != null) return cachedSoftSmokeSprite;

            int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float radius = size * 0.45f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = Mathf.Clamp01(1f - (dist / radius));
                    alpha = alpha * alpha; // Mờ mịn tự nhiên
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            cachedSoftSmokeSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32);
            return cachedSoftSmokeSprite;
        }

        private void OnDisable()
        {
            recoveringPlayers.Clear();
            lastSafePositions.Clear();
        }
    }
}
