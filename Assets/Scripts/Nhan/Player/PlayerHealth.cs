using UnityEngine;
using System.Collections;

namespace Nhan
{
    /// <summary>
    /// ====================================================================================
    /// SCRIPT QUẢN LÝ MÁU, MANA VÀ TRẠNG THÁI SỐNG/CHẾT CỦA NHÂN VẬT (PLAYER HEALTH)
    /// ====================================================================================
    /// Chức năng chính:
    /// 1. Quản lý lượng máu (HP) hiện tại, tối đa, nhận sát thương, hồi máu.
    /// 2. Quản lý lượng Mana hiện tại, tiêu thụ, hồi phục.
    /// 3. Tích hợp chỉ số Giáp (Armor) giảm sát thương nhận vào.
    /// 4. Hỗ trợ Skill Tree: Bonus HP tối đa và Hồi HP tự động mỗi giây.
    /// 5. Bắn sự kiện (Event) để UI cập nhật thanh máu/mana mà không cần polling.
    /// ====================================================================================
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        // ─── HP ────────────────────────────────────────────────────────────
        [Header("=== THÔNG SỐ MÁU (HP) ===")]
        [Tooltip("Lượng máu tối đa cơ bản (trước khi cộng bonus từ Skill Tree)")]
        public int maxHealth = 100;

        [SerializeField]
        [Tooltip("Lượng máu hiện tại")]
        private int currentHealth;

        /// <summary>Getter trả về lượng máu hiện tại cho UI thanh máu (HealthBarUI).</summary>
        public int CurrentHealth => currentHealth;

        /// <summary>Cờ đánh dấu nhân vật đã chết chưa.</summary>
        public bool isDead = false;

        // ─── MANA ──────────────────────────────────────────────────────────
        [Header("=== THÔNG SỐ NĂNG LƯỢNG (MANA) ===")]
        [Tooltip("Lượng Mana tối đa")]
        public int maxMana = 50;

        [SerializeField]
        [Tooltip("Lượng Mana hiện tại")]
        private int currentMana;

        /// <summary>Getter trả về lượng Mana hiện tại.</summary>
        public int CurrentMana => currentMana;

        // ─── EVENTS (để UI lắng nghe thay vì polling trong Update) ─────────
        /// <summary>Bắn khi HP thay đổi. Tham số: (currentHP, maxHP)</summary>
        public System.Action<int, int> OnHealthChanged;
        /// <summary>Bắn khi Mana thay đổi. Tham số: (currentMana, maxMana)</summary>
        public System.Action<int, int> OnManaChanged;

        // ─── GIÁP (ARMOR) ──────────────────────────────────────────────────
        [Header("=== CHỈ SỐ PHÒNG THỦ ===")]
        [Tooltip("Chỉ số giáp: giảm sát thương nhận vào")]
        public int armor = 0;
        internal float DamageReduction => _damageReductionPercent;
        internal float DodgeChance => _dodgeChancePercent;

        // ─── SKILL TREE BONUS ──────────────────────────────────────────────
        [Header("=== BONUS TỪ CÂY KỸ NĂNG (SKILL TREE) ===")]
        [Tooltip("Giá trị gốc của maxHealth trước khi cộng bonus (tự động lưu khi Start)")]
        [SerializeField] private int _baseMaxHealth;

        [Tooltip("Lượng HP bonus cộng thêm từ Skill Tree")]
        [SerializeField] private int _bonusMaxHealth = 0;

        // ─── EQUIPMENT BONUS ────────────────────────────────────────────────
        [Header("=== BONUS TỪ TRANG BỊ (EQUIPMENT) ===")]
        [Tooltip("Lượng HP bonus cộng thêm từ Trang Bị")]
        [SerializeField] private int _equipBonusMaxHealth = 0;

        [Tooltip("Tốc độ hồi HP tự động mỗi giây (từ Skill Tree, mặc định = 0)")]
        [SerializeField] private float _hpRegenPerSecond = 0f;

        [Tooltip("Giảm sát thương nhận vào theo % (từ Skill Tree)")]
        [SerializeField] private float _damageReductionPercent = 0f;

        [Tooltip("Tỷ lệ né đòn theo % (từ Skill Tree)")]
        [SerializeField] private float _dodgeChancePercent = 0f;

        // ─── KỸ NĂNG TỐI THƯỢNG (NODE 8 CHIẾN ĐẤU & SINH TỒN) ─────────────
        [Header("=== KỸ NĂNG TỐI THƯỢNG (NODE 8 ACTIVATIONS) ===")]
        [Tooltip("Ngưỡng % máu để kích hoạt kỹ năng tối thượng (mặc định 15% = 0.15f)")]
        public float ultimateThresholdPercent = 0.15f;

        [Tooltip("Hồi chiêu Cuồng Bạo (Node 8 Chiến Đấu - giây)")]
        public float berserkCooldown = 45f;
        private float nextBerserkTime = 0f;

        [Tooltip("Hồi chiêu Bất Tử (Node 8 Sinh Tồn - giây)")]
        public float undyingCooldown = 90f;
        private float nextUndyingTime = 0f;

        public bool isUndyingActive = false;
        private Coroutine _undyingCoroutine;

        // ─── COMPONENT THAM CHIẾU ─────────────────────────────────────────
        private Animator anim;
        private PlayerInvincibility invincibility;
        private Coroutine _regenCoroutine;

        [Tooltip("Tốc độ hồi Mana tự nhiên mỗi giây")]
        public float manaRegenPerSecond = 2f;
        private Coroutine _manaRegenCoroutine;
        private string tagBeforeDefeat;
        private int layerBeforeDefeat;

        void Awake()
        {
            if (maxHealth <= 0) maxHealth = 100;
            if (maxMana <= 0) maxMana = 50;

            if (_baseMaxHealth <= 0)
            {
                _baseMaxHealth = maxHealth;
            }

            isDead = false;
            currentHealth = maxHealth;
            currentMana = maxMana;
        }

        void Start()
        {
            if (_baseMaxHealth <= 0)
            {
                _baseMaxHealth = maxHealth > 0 ? maxHealth : 100;
            }

            // Đồng bộ maxHealth chuẩn xác = base + bonus + equip
            maxHealth = _baseMaxHealth + _bonusMaxHealth + _equipBonusMaxHealth;

            isDead = false;
            if (currentHealth <= 0)
            {
                currentHealth = maxHealth;
            }
            currentHealth = Mathf.Min(currentHealth, maxHealth);
            currentMana   = maxMana;
            anim = GetComponent<Animator>();
            invincibility = GetComponent<PlayerInvincibility>();

            if (GetComponent<PlayerController>() != null)
                GetComponent<PlayerController>().enabled = true;

            if (GetComponent<Rigidbody2D>() != null)
            {
                GetComponent<Rigidbody2D>().simulated = true;
            }

            if (invincibility == null)
                Debug.LogWarning("Bạn chưa gắn script PlayerInvincibility vào nhân vật!");

            // Phát sự kiện ban đầu để cập nhật UI ngay lập tức khi vào game
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            OnManaChanged?.Invoke(currentMana, maxMana);
        }

        // ═══════════════════════════════════════════════════════════════════
        // NHẬN SÁT THƯƠNG & CHẾT
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Hàm nhận sát thương khi bị quái vật/boss tấn công.
        /// Sát thương thực tế = damage - armor (tối thiểu 1).
        /// </summary>
        /// <param name="damage">Lượng sát thương gây ra.</param>
        public void TakeDamage(int damage)
        {
            if (PlayerCombat.DemoPowerEnabled) return;

            // Nếu nhân vật đã chết thì phớt lờ hoàn toàn các sát thương thừa
            if (isDead) return;

            // Nếu đang trong trạng thái Bất Tử (Node 8 Sinh Tồn) thì miễn nhiễm 100% sát thương
            if (isUndyingActive) return;

            // Nếu đang bất tử tạm thời (iframe sau khi bị đòn) thì không nhận sát thương
            if (invincibility != null && invincibility.isInvincible) return;

            // 1. Kiểm tra né đòn từ Skill Tree
            if (_dodgeChancePercent > 0f && UnityEngine.Random.value < _dodgeChancePercent)
            {
                Debug.Log($"[PlayerHealth] NÉ ĐÒN THÀNH CÔNG! (Tỷ lệ {_dodgeChancePercent * 100:F1}%) Tránh hoàn toàn {damage} sát thương.");
                return;
            }

            // 2. Tính sát thương thực tế sau khi trừ giáp
            int actualDamage = Mathf.Max(1, damage - armor);

            // 3. Áp dụng % giảm sát thương từ Skill Tree (nếu có)
            if (_damageReductionPercent > 0f)
            {
                actualDamage = Mathf.Max(1, Mathf.RoundToInt(actualDamage * (1f - Mathf.Clamp01(_damageReductionPercent))));
            }

            currentHealth -= actualDamage;

            // Kích hoạt animation bị thương (Trigger 'hit' trong Animator)
            if (anim != null) anim.SetTrigger("hit");
            if (currentHealth > 0) TriggerHurtAudio();

            // --- KIỂM TRA KÍCH HOẠT NODE 8: BẤT TỬ & CUỒNG BẠO KHI MÁU <= 15% HOẶC CHẾT ---
            bool isNodeSurvUltUnlocked = SkillTreeManager.Instance != null &&
                                         SkillTreeManager.Instance.IsNodeUnlocked(SkillNodeId.Surv_Ult);
            bool isNodeCombatUltUnlocked = SkillTreeManager.Instance != null &&
                                           SkillTreeManager.Instance.IsNodeUnlocked(SkillNodeId.Combat_Ult);

            float hpPercent = (float)currentHealth / maxHealth;

            // 1. Kích hoạt BẤT TỬ (Node 8 Sinh Tồn) nếu máu <= 15% hoặc dính đòn chí mạng (HP <= 0)
            if (isNodeSurvUltUnlocked && Time.time >= nextUndyingTime && (currentHealth <= 0 || hpPercent <= ultimateThresholdPercent))
            {
                TriggerUndying();
            }

            // 2. Kích hoạt CUỒNG BẠO (Node 8 Chiến Đấu) nếu máu <= 15% và còn sống
            if (isNodeCombatUltUnlocked && Time.time >= nextBerserkTime && currentHealth > 0 && hpPercent <= ultimateThresholdPercent)
            {
                TriggerBerserk();
            }

            currentHealth = Mathf.Max(currentHealth, 0);

            // Bắn event để UI cập nhật (nếu không đang trong Bất Tử vì TriggerUndying đã tự bắn rồi)
            if (!isUndyingActive)
            {
                OnHealthChanged?.Invoke(currentHealth, maxHealth);
            }

            Debug.Log($"Nhận {damage} sát thương, giáp {armor}, giảm {(_damageReductionPercent * 100):F0}%, thực nhận {actualDamage}. HP còn: {currentHealth}/{maxHealth}");

            if (currentHealth <= 0)
            {
                Die();
            }
            else
            {
                // Nếu chưa chết và KHÔNG trong trạng thái Bất Tử thì mới chạy iframe thường
                if (invincibility != null && !isUndyingActive) 
                    StartCoroutine(invincibility.BecomeInvincible());
            }
        }

        /// <summary>
        /// Nhận sát thương môi trường / độc / dung nham theo thời gian (Damage Over Time - DoT).
        /// Không kích hoạt iframe 1.5s để người chơi bị thiêu đốt liên tục nếu không thoát ra kịp.
        /// </summary>
        /// <param name="damage">Lượng sát thương đốt mỗi tick.</param>
        /// <param name="triggerHitAnim">Có giật animation hit không.</param>
        public void TakeHazardDamage(int damage, bool triggerHitAnim = false, Vector3? partyHandoffPosition = null)
        {
            if (PlayerCombat.DemoPowerEnabled) return;

            if (isDead) return;
            if (isUndyingActive) return;

            // Sát thương tối thiểu 1
            int actualDamage = Mathf.Max(1, damage);

            // Áp dụng giảm sát thương từ Skill Tree (nếu có)
            if (_damageReductionPercent > 0f)
            {
                actualDamage = Mathf.Max(1, Mathf.RoundToInt(actualDamage * (1f - Mathf.Clamp01(_damageReductionPercent))));
            }

            currentHealth -= actualDamage;
            currentHealth = Mathf.Max(currentHealth, 0);

            if (triggerHitAnim && anim != null)
            {
                anim.SetTrigger("hit");
            }
            if (currentHealth > 0) TriggerHurtAudio();

            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            if (currentHealth <= 0)
            {
                Die(partyHandoffPosition);
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // KÍCH HOẠT KỸ NĂNG TỐI THƯỢNG (NODE 8 CHIẾN ĐẤU & SINH TỒN)
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Kích hoạt Bất Tử (Node 8 Sinh Tồn): Miễn nhiễm sát thương 3.5s, hồi ngay 30% Max HP, +30% tốc chạy.
        /// Hồi chiêu: 90 giây.
        /// </summary>
        public void TriggerUndying(float duration = 3.5f)
        {
            nextUndyingTime = Time.time + undyingCooldown;
            isUndyingActive = true;

            // Nếu đang chạm đáy tử vong (HP <= 0), cứu sống ngay
            if (currentHealth <= 0)
            {
                currentHealth = 1;
            }

            // Hồi phục NGAY LẬP TỨC 30% lượng Máu tối đa (Đồng bộ, tránh bị Die() bắt trúng)
            int healAmount = Mathf.Max(1, Mathf.RoundToInt(maxHealth * 0.30f));
            currentHealth = Mathf.Min(currentHealth + healAmount, maxHealth);

            // Bắn event cập nhật HUD ngay lập tức
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            // PHÁT ÂM THANH CHUÔNG THÁNH BẤT TỬ NGÂN VANG
            Game.Audio.GameSFX.PlayUndyingBell();

            // Tăng 30% tốc độ di chuyển ngay lập tức
            PlayerController controller = GetComponent<PlayerController>();
            float originalSpeed = controller != null ? controller.moveSpeed : 8f;
            if (controller != null)
            {
                controller.moveSpeed *= 1.30f;
            }

            Debug.Log($"<color=yellow>[PlayerHealth] KÍCH HOẠT BẤT TỬ! Cứu sống/hồi {healAmount} HP (30%), Miễn nhiễm sát thương & Tốc chạy +30% trong {duration}s! (HP hiện tại: {currentHealth}/{maxHealth})</color>");

            // Bắt đầu Coroutine quản lý thời gian hiệu lực và hiệu ứng nhấp nháy ánh vàng
            if (_undyingCoroutine != null) StopCoroutine(_undyingCoroutine);
            _undyingCoroutine = StartCoroutine(UndyingDurationRoutine(duration, originalSpeed));
        }

        private IEnumerator UndyingDurationRoutine(float duration, float originalSpeed)
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            Color originalColor = sr != null ? sr.color : Color.white;

            float elapsed = 0f;
            while (elapsed < duration && !isDead)
            {
                elapsed += Time.deltaTime;
                if (sr != null)
                {
                    float pingPong = Mathf.PingPong(Time.time * 6f, 0.4f);
                    sr.color = new Color(1f, 0.9f - pingPong, 0.3f, 1f);
                }
                yield return null;
            }

            // Khôi phục tốc chạy và màu sắc
            PlayerController controller = GetComponent<PlayerController>();
            if (controller != null)
            {
                controller.moveSpeed = originalSpeed;
            }
            if (sr != null)
            {
                sr.color = originalColor;
            }

            isUndyingActive = false;
            _undyingCoroutine = null;
            Debug.Log("[PlayerHealth] Kết thúc trạng thái Bất Tử.");
        }

        /// <summary>
        /// Kích hoạt Cuồng Bạo (Node 8 Chiến Đấu) thông qua PlayerCombat.
        /// Hồi chiêu: 45 giây.
        /// </summary>
        public void TriggerBerserk(float duration = 8.0f)
        {
            nextBerserkTime = Time.time + berserkCooldown;
            var combat = GetComponent<PlayerCombat>();
            if (combat != null)
            {
                combat.TriggerBerserk(duration);
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // HỒI MÁU (HEAL)
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Hồi phục máu cho nhân vật, không vượt quá maxHealth.
        /// </summary>
        public void Heal(int amount)
        {
            if (isDead) return;
            currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            Debug.Log($"Hồi {amount} máu. HP hiện tại: {currentHealth}/{maxHealth}");
        }

        // ═══════════════════════════════════════════════════════════════════
        // SKILL TREE BONUS API — Được gọi từ SkillTreeManager.ApplyAllBonuses()
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Gán baseMaxHealth gốc (từ CharacterData) và đồng bộ lại maxHealth = base + bonus.
        /// Giúp loại bỏ hoàn toàn lỗi cộng dồn dồn dập khi chuyển map hoặc tải dữ liệu.
        /// </summary>
        public void SetBaseMaxHealth(int baseVal)
        {
            _baseMaxHealth = Mathf.Max(1, baseVal);
            maxHealth = _baseMaxHealth + _bonusMaxHealth + _equipBonusMaxHealth;
            currentHealth = Mathf.Clamp(currentHealth, 1, maxHealth);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            Debug.Log($"[PlayerHealth] SetBaseMaxHealth: {_baseMaxHealth}, SkillBonus: {_bonusMaxHealth}, EquipBonus: {_equipBonusMaxHealth}, New MaxHP: {maxHealth}");
        }

        /// <summary>
        /// Cập nhật bonus HP tối đa từ Skill Tree.
        /// maxHealth = baseMaxHealth + bonusHP + _equipBonusMaxHealth.
        /// Cũng cập nhật currentHealth nếu đang ít hơn maxHealth mới.
        /// </summary>
        /// <param name="bonusHP">Tổng HP bonus cộng thêm (ví dụ: 30 + 50 + 200 = 280).</param>
        public void SetBonusMaxHealth(int bonusHP)
        {
            if (_baseMaxHealth <= 0)
            {
                _baseMaxHealth = maxHealth > 0 ? maxHealth : 100;
            }

            _bonusMaxHealth = bonusHP;
            int oldMax = maxHealth;
            maxHealth = _baseMaxHealth + _bonusMaxHealth + _equipBonusMaxHealth;

            // Nếu maxHealth tăng → cộng thêm HP tương ứng cho nhân vật
            if (maxHealth > oldMax && !isDead && currentHealth > 0)
            {
                int hpGain = maxHealth - oldMax;
                currentHealth = Mathf.Min(currentHealth + hpGain, maxHealth);
            }
            else if (maxHealth < oldMax)
            {
                currentHealth = Mathf.Min(currentHealth, maxHealth);
            }
            
            // Đảm bảo currentHealth không bao giờ vượt quá maxHealth (đặc biệt khi Reset kỹ năng)
            currentHealth = Mathf.Min(currentHealth, maxHealth);

            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            Debug.Log($"[PlayerHealth] Bonus HP (SkillTree): +{_bonusMaxHealth}. MaxHP: {_baseMaxHealth} + {_bonusMaxHealth} + {_equipBonusMaxHealth} = {maxHealth}");
        }

        /// <summary>
        /// Cập nhật bonus HP tối đa từ Trang Bị (Equipment).
        /// maxHealth = baseMaxHealth + _bonusMaxHealth + _equipBonusMaxHealth.
        /// </summary>
        /// <param name="bonusHP">Tổng HP cộng từ trang bị.</param>
        public void SetEquipmentBonusHealth(int bonusHP)
        {
            if (_baseMaxHealth <= 0)
            {
                _baseMaxHealth = maxHealth > 0 ? maxHealth : 100;
            }

            int oldMax = maxHealth;
            _equipBonusMaxHealth = Mathf.Max(0, bonusHP);
            maxHealth = _baseMaxHealth + _bonusMaxHealth + _equipBonusMaxHealth;

            // Nếu maxHealth tăng → cộng thêm phần máu tăng thêm vào currentHealth
            if (maxHealth > oldMax && !isDead && currentHealth > 0)
            {
                int hpGain = maxHealth - oldMax;
                currentHealth = Mathf.Min(currentHealth + hpGain, maxHealth);
            }
            // Nếu maxHealth giảm (tháo trang bị) → kẹp máu không vượt quá maxHealth mới
            else if (maxHealth < oldMax)
            {
                currentHealth = Mathf.Min(currentHealth, maxHealth);
            }

            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            Debug.Log($"[PlayerHealth] Equipment Bonus HP: +{_equipBonusMaxHealth}. Total MaxHP: {_baseMaxHealth} + {_bonusMaxHealth} (SkillTree) + {_equipBonusMaxHealth} (Equip) = {maxHealth}");
        }

        /// <summary>
        /// Cập nhật tốc độ hồi HP tự động mỗi giây từ Skill Tree.
        /// Nếu regenPerSec > 0, bắt đầu Coroutine hồi máu liên tục.
        /// Nếu regenPerSec = 0, dừng Coroutine.
        /// </summary>
        /// <param name="regenPerSec">Tổng HP hồi mỗi giây (ví dụ: 2 + 6 + 10 = 18).</param>
        public void SetHpRegen(float regenPerSec)
        {
            _hpRegenPerSecond = regenPerSec;

            // Dừng Coroutine cũ (nếu đang chạy)
            if (_regenCoroutine != null)
            {
                StopCoroutine(_regenCoroutine);
                _regenCoroutine = null;
            }

            // Bắt đầu Coroutine mới nếu hồi > 0
            if (_hpRegenPerSecond > 0 && !isDead && isActiveAndEnabled)
            {
                _regenCoroutine = StartCoroutine(HpRegenCoroutine());
            }

            Debug.Log($"[PlayerHealth] Hồi HP tự động: {_hpRegenPerSecond} HP/giây");
        }

        /// <summary>
        /// Cập nhật các chỉ số phòng thủ sinh tồn từ Skill Tree (Giảm sát thương % và Tỉ lệ né đòn %).
        /// </summary>
        public void SetSurvivalBonuses(float damageReduction, float dodgeChance)
        {
            _damageReductionPercent = damageReduction;
            _dodgeChancePercent = dodgeChance;
            Debug.Log($"[PlayerHealth] Bonus sinh tồn: Giảm sát thương {_damageReductionPercent * 100:F1}%, Né đòn {_dodgeChancePercent * 100:F1}%");
        }

        /// <summary>
        /// Coroutine hồi máu tự động mỗi giây. Chạy liên tục khi _hpRegenPerSecond > 0.
        /// </summary>
        private IEnumerator HpRegenCoroutine()
        {
            while (!isDead && _hpRegenPerSecond > 0)
            {
                yield return new WaitForSeconds(1f);

                // Chỉ hồi khi máu chưa đầy và nhân vật còn sống
                if (!isDead && currentHealth < maxHealth)
                {
                    int regenAmount = Mathf.RoundToInt(_hpRegenPerSecond);
                    currentHealth = Mathf.Min(currentHealth + regenAmount, maxHealth);
                    OnHealthChanged?.Invoke(currentHealth, maxHealth);
                }
            }
        }

        /// <summary>
        /// Hồi phục Mana tự nhiên mỗi giây khi nhân vật còn sống và chưa đầy Mana.
        /// </summary>
        private void OnEnable()
        {
            if (isDead) return;
            if (_hpRegenPerSecond > 0f)
                _regenCoroutine = StartCoroutine(HpRegenCoroutine());
            if (manaRegenPerSecond > 0f)
                _manaRegenCoroutine = StartCoroutine(ManaRegenCoroutine());
        }

        private void OnDisable() => StopRegeneration();

        private IEnumerator ManaRegenCoroutine()
        {
            while (!isDead)
            {
                yield return new WaitForSeconds(1f);
                if (!isDead && currentMana < maxMana && manaRegenPerSecond > 0f)
                {
                    RestoreMana(Mathf.RoundToInt(manaRegenPerSecond));
                }
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // API CHO CHARACTER MANAGER — lưu/khôi phục trạng thái khi switch nhân vật
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Gán trực tiếp giá trị HP (dùng khi khôi phục trạng thái sau switch nhân vật).
        /// </summary>
        public void SetHealth(int value)
        {
            currentHealth = Mathf.Clamp(value, 0, maxHealth);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        /// <summary>Gán trực tiếp giá trị Mana.</summary>
        public void SetMana(int value)
        {
            currentMana = Mathf.Clamp(value, 0, maxMana);
            OnManaChanged?.Invoke(currentMana, maxMana);
        }

        /// <summary>Tiêu thụ Mana. Trả false nếu không đủ.</summary>
        public bool UseMana(int amount)
        {
            if (PlayerCombat.DemoPowerEnabled) return true;

            if (currentMana < amount) return false;
            currentMana -= amount;
            OnManaChanged?.Invoke(currentMana, maxMana);
            return true;
        }

        /// <summary>Hồi Mana.</summary>
        public void RestoreMana(int amount)
        {
            currentMana = Mathf.Min(currentMana + amount, maxMana);
            OnManaChanged?.Invoke(currentMana, maxMana);
        }

        /// <summary>
        /// Cộng thêm chỉ số giáp cho nhân vật.
        /// </summary>
        public void AddArmor(int amount)
        {
            armor += amount;
            Debug.Log($"Nhận thêm {amount} giáp. Tổng giáp: {armor}");
        }

        // ═══════════════════════════════════════════════════════════════════
        // XỬ LÝ CHẾT
        // ═══════════════════════════════════════════════════════════════════

        internal bool TryRevive(float healthFraction, float manaFraction)
        {
            if (!isDead) return false;

            isDead = false;
            gameObject.tag = tagBeforeDefeat;
            gameObject.layer = layerBeforeDefeat;
            if (TryGetComponent<Rigidbody2D>(out var body))
            {
                body.simulated = true;
                body.linearVelocity = Vector2.zero;
            }

            if (anim != null) anim.SetBool("isDead", false);
            SetHealth(Mathf.Max(1, Mathf.CeilToInt(maxHealth * Mathf.Clamp01(healthFraction))));
            SetMana(Mathf.CeilToInt(maxMana * Mathf.Clamp01(manaFraction)));
            return true;
        }

        private void StopRegeneration()
        {
            // Dừng hồi máu tự động
            if (_regenCoroutine != null)
            {
                StopCoroutine(_regenCoroutine);
                _regenCoroutine = null;
            }

            // Dừng hồi Mana tự nhiên
            if (_manaRegenCoroutine != null)
            {
                StopCoroutine(_manaRegenCoroutine);
                _manaRegenCoroutine = null;
            }
        }

        void Die(Vector3? partyHandoffPosition = null)
        {
            isDead = true;
            TriggerDeathAudio();
            StopRegeneration();
            tagBeforeDefeat = gameObject.tag;
            layerBeforeDefeat = gameObject.layer;

            if (anim != null) anim.SetBool("isDead", true);

            // Tắt điều khiển để người chơi không di chuyển được khi đã chết
            if (GetComponent<PlayerController>() != null)
                GetComponent<PlayerController>().enabled = false;

            if (GetComponent<Rigidbody2D>() != null)
            {
                GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
                GetComponent<Rigidbody2D>().simulated = false; // Tắt hoàn toàn vật lý: Trọng lực và cả lực va đụng
            }

            // --- XÓA TARGET VÀ CHẶN SÁT THƯƠNG ---
            // Gỡ bỏ chữ "Player" của nhân vật để hàm đuổi theo của quái mất phương hướng
            gameObject.tag = "Untagged";

            // Tự chuyển mình về lớp mặt đất bình thường để né lưới đánh của quái
            // (Quái thường vung kiếm qué sát thương ở lớp kẹp với Layer "Player")
            gameObject.layer = 0;

            Debug.Log("Player has died!");

            var characters = Game.CharacterSystem.CharacterManager.Instance;
            if (characters && characters.TryContinueAfterDefeat(this, partyHandoffPosition))
                return;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.TriggerGameOver();
            }
            else
            {
                var winLose = UnityEngine.Object.FindFirstObjectByType<WinLoseUI>(FindObjectsInactive.Include);
                if (winLose != null)
                    winLose.ShowGameOver();
                else
                    Debug.LogWarning("[PlayerHealth] Không tìm thấy WinLoseUI hay GameManager trong Scene để hiển thị GameOver!");
            }
        }

        void Update()
        {
            if (ReviveStonePickup.BlocksInput) return;
            // Kiểm tra kích hoạt ngưỡng <= 15% máu khi đang trong chiến đấu nếu hồi chiêu vừa hồi xong
            if (!isDead && currentHealth > 0)
            {
                float hpPercent = (float)currentHealth / maxHealth;
                if (hpPercent <= ultimateThresholdPercent)
                {
                    bool isNodeSurvUltUnlocked = SkillTreeManager.Instance != null &&
                                                 SkillTreeManager.Instance.IsNodeUnlocked(SkillNodeId.Surv_Ult);
                    bool isNodeCombatUltUnlocked = SkillTreeManager.Instance != null &&
                                                   SkillTreeManager.Instance.IsNodeUnlocked(SkillNodeId.Combat_Ult);

                    if (isNodeSurvUltUnlocked && Time.time >= nextUndyingTime && !isUndyingActive)
                    {
                        TriggerUndying();
                    }

                    if (isNodeCombatUltUnlocked && Time.time >= nextBerserkTime)
                    {
                        var combat = GetComponent<PlayerCombat>();
                        if (combat != null && !combat.isBerserkActive)
                        {
                            TriggerBerserk();
                        }
                    }
                }
            }


        }

        private void TriggerHurtAudio()
        {
            var audioCtrl = GetComponent<Ha.PlayerAudioController>();
            if (audioCtrl != null && Ha.AudioManager.Instance != null)
            {
                Ha.AudioManager.Instance.PlayHurt(audioCtrl.CurrentCharacterType);
            }
        }

        private void TriggerDeathAudio()
        {
            var audioCtrl = GetComponent<Ha.PlayerAudioController>();
            if (audioCtrl != null && Ha.AudioManager.Instance != null)
            {
                Ha.AudioManager.Instance.StopRunning();
                Ha.AudioManager.Instance.PlayDeath(audioCtrl.CurrentCharacterType);
            }
        }
    }
} // end namespace Nhan