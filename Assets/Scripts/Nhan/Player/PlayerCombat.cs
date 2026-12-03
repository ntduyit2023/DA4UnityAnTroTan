using UnityEngine;
using Game.Quests;
using System.Collections;
using System.Collections.Generic;
using Duy;

namespace Nhan
{
    /// <summary>
    /// ====================================================================================
    /// SCRIPT XỬ LÝ CHIẾN ĐẤU CỦA NHÂN VẬT (PLAYER COMBAT) - CHUẨN XÁC 100%
    /// ====================================================================================
    /// Quản lý đánh thường, Skill 1 (Z), Skill 2 (X) cho cả 3 nhân vật (Archer, Swordsman, Enchantress).
    /// Đã tối ưu tốc độ đánh hợp lý, tầm đánh rộng, tự động sửa lỗi thiếu Prefab và mất sát thương.
    /// ====================================================================================
    /// </summary>
    public class PlayerCombat : MonoBehaviour
    {
        [Header("References")]
        public Animator anim;
        public Transform attackPoint;

        public enum CharacterType { Enchantress, Archer, Swordsman }
        [Header("Character Type")]
        public CharacterType characterType = CharacterType.Archer;

        [Header("Archer Projectile Prefabs")]
        public GameObject normalArrowPrefab;
        public GameObject skill1ProjectilePrefab;
        public GameObject skill2ProjectilePrefab;

        [Header("=== PHẠM VI BẮN CỦA CUNG THỦ (ARCHER RANGES) ===")]
        [Tooltip("Tầm bay tối đa của mũi tên đánh thường (A)")]
        public float archerNormalArrowRange = 8.0f;
        [Tooltip("Tầm bay tối đa của mũi tên Skill 1 (Z)")]
        public float archerSkill1Range = 10.0f;
        [Tooltip("Tầm bay tối đa của mũi tên Skill 2 (X)")]
        public float archerSkill2Range = 12.0f;

        [Header("=== CÀI ĐẶT TẤN CÔNG (ĐÃ CHUẨN HÓA) ===")]
        [Tooltip("Bán kính tầm đánh cận chiến/quét đòn")]
        public float attackRange = 1.3f;
        [Tooltip("Sát thương đánh thường")]
        public int attackDamage = 20;
        public LayerMask enemyLayers;

        public System.Action<int> OnDamageChanged;

        [Header("=== COMBO & COOLDOWN (ĐÃ ĐIỀU CHỈNH TỐC ĐỘ) ===")]
        private int comboStep = 0;
        private float lastAttackTime;
        public float comboResetTime = 1.5f;
        [Tooltip("Cooldown đánh thường: 0.5s = 2 đòn/giây (vừa vặn, trơn tru)")]
        public float attackCooldown = 0.5f;
        [Tooltip("Thời gian bị khựng khi đánh (vừa đủ)")]
        public float attackFreezeTime = 0.2f;
        [Tooltip("Delay ngắn để đòn đánh trúng khớp với hoạt ảnh (0.1s)")]
        public float damageDelay = 0.1f;
        private float nextAttackTime = 0f;
        private float unlockMovementTime = 0f;
        private int pendingSkillReleases;
        internal bool IsSkillReleasePending => pendingSkillReleases > 0;

        // ─── SKILL TREE BONUS ──────────────────────────────────────────────
        [Header("=== BONUS TỪ CÂY KỸ NĂNG (SKILL TREE) ===")]
        [SerializeField] private int _baseAttackDamage;
        [SerializeField] private float _baseAttackCooldown;
        [SerializeField] private float _damagePercentBonus = 0f;
        [SerializeField] private float _skillDamagePercentBonus = 0f;
        [SerializeField] private float _attackSpeedPercentBonus = 0f;
        [SerializeField] private float _critChanceBonus = 0f;
        [SerializeField] private float _armorPierceBonus = 0f;
        [SerializeField] private float _lifestealBonus = 0f;

        [Header("=== PHẠM VI TẤN CÔNG (SKILL TREE BONUS) ===")]
        [SerializeField] private float _baseAttackRange = 0f;
        [SerializeField] private float _baseArcherNormalArrowRange = 0f;
        [SerializeField] private float _baseArcherSkill1Range = 0f;
        [SerializeField] private float _baseArcherSkill2Range = 0f;
        [SerializeField] private float _baseEnchantressSkill1TargetRange = 0f;
        [SerializeField] private float _baseEnchantressSkill2TargetRange = 0f;
        [SerializeField] private float _attackRangePercentBonus = 0f;

        [Header("=== TIÊU HAO MANA (MP COST) ===")]
        [Tooltip("Lượng Mana tiêu hao khi dùng Skill 1 (Z)")]
        public int skill1ManaCost = 10;
        [Tooltip("Lượng Mana tiêu hao khi dùng Skill 2 (X)")]
        public int skill2ManaCost = 20;

        [Header("Skill 1 Settings (Z)")]
        public float skill1Cooldown = 4f;
        public float skill1Multiplier = 2.5f;
        public float skill1Range = 2.5f;
        public float skill1DamageDelay = 0.2f;
        public float skill1FreezeTime = 0.4f;
        private float nextSkill1Time = 0f;

        [Header("Skill 2 Settings (X)")]
        public float skill2Cooldown = 6f;
        public float skill2Multiplier = 3.5f;
        public GameObject lightningPrefab;
        public int lightningCount = 5;
        public float distanceBetweenLightnings = 1.5f;
        public float timeBetweenLightnings = 0.15f;
        public float lightningOffsetY = -0.5f;
        public float skill2CastDuration = 0.6f;
        private float nextSkill2Time = 0f;

        [Header("=== PHÁP SƯ (ENCHANTRESS) SKILLS ===")]
        [Tooltip("Prefab ngọn lửa thiêu đốt Skill 1 (Firefall). Nếu để null sẽ tự lấy skill1ProjectilePrefab")]
        public GameObject enchantressSkill1Prefab;
        [Tooltip("Prefab bãi độc Skill 2 (Poison Zone). Nếu để null sẽ tự lấy enchantressPoisonZonePrefab hoặc lightningPrefab")]
        public GameObject enchantressPoisonZonePrefab;
        [Tooltip("Tầm tìm mục tiêu tối đa của Skill 1 (Lửa)")]
        public float enchantressSkill1TargetRange = 8.0f;
        [Tooltip("Tầm tìm mục tiêu tối đa của Skill 2 (Độc)")]
        public float enchantressSkill2TargetRange = 8.5f;
        [Tooltip("Bán kính nổ sát thương của cột lửa Skill 1")]
        public float enchantressSkill1Radius = 2.0f;
        [Tooltip("Thời gian tồn tại của bãi độc Skill 2")]
        public float enchantressPoisonZoneDuration = 3.5f;
        [Tooltip("Khoảng cách thời gian giữa mỗi nhịp gây sát thương độc")]
        public float enchantressPoisonTickInterval = 0.5f;
        [Tooltip("Độ dời trục Y để Cột Lửa Skill 1 nằm khít sát mặt đất (mặc định -0.15m)")]
        public float firefallGroundOffsetY = -0.15f;
        [Tooltip("Độ dời trục Y để Bãi Độc Skill 2 nằm khít sát mặt đất (mặc định -0.5m)")]
        public float poisonZoneGroundOffsetY = -0.5f;

        private const int DemoDamage = 100000;
        internal static bool DemoPowerEnabled { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDemoPower()
        {
            DemoPowerEnabled = false;
        }

        internal int EffectiveAttackDamage => DemoPowerEnabled ? Mathf.Max(attackDamage, DemoDamage) : attackDamage;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void ToggleDemoPower()
        {
            DemoPowerEnabled = !DemoPowerEnabled;
            if (DemoPowerEnabled)
            {
                nextAttackTime = nextSkill1Time = nextSkill2Time = Time.time;
                if (TryGetComponent<PlayerHealth>(out var health) && !health.isDead)
                {
                    health.SetHealth(health.maxHealth);
                    health.SetMana(health.maxMana);
                }
            }
            Debug.Log(DemoPowerEnabled ? "[Demo] Power boost ON (O)" : "[Demo] Power boost OFF (O)");
        }
#endif

        internal float CritChance => _critChanceBonus;
        internal float ArmorPierce => _armorPierceBonus;
        internal float Lifesteal => _lifestealBonus;

        public int skill1Damage => Mathf.RoundToInt(EffectiveAttackDamage * skill1Multiplier * (1f + _skillDamagePercentBonus));
        public int skill2Damage => Mathf.RoundToInt(EffectiveAttackDamage * skill2Multiplier * (1f + _skillDamagePercentBonus));

        public float GetNextSkill1Time() => nextSkill1Time;
        public float GetNextSkill2Time() => nextSkill2Time;
        public void RestoreSkillTimers(float skill1Time, float skill2Time)
        {
            nextSkill1Time = skill1Time;
            nextSkill2Time = skill2Time;
        }

        void Awake()
        {
            if (anim == null)
                anim = GetComponent<Animator>();
        }

        void Start()
        {
            _baseAttackDamage = attackDamage > 0 ? attackDamage : 20;
            _baseAttackCooldown = attackCooldown > 0 ? attackCooldown : 0.5f;

            if (_baseAttackRange <= 0f) _baseAttackRange = attackRange > 0.8f ? attackRange : 1.3f;
            if (_baseArcherNormalArrowRange <= 0f) _baseArcherNormalArrowRange = archerNormalArrowRange > 0f ? archerNormalArrowRange : 8.0f;
            if (_baseArcherSkill1Range <= 0f) _baseArcherSkill1Range = archerSkill1Range > 0f ? archerSkill1Range : 10.0f;
            if (_baseArcherSkill2Range <= 0f) _baseArcherSkill2Range = archerSkill2Range > 0f ? archerSkill2Range : 12.0f;
            if (_baseEnchantressSkill1TargetRange <= 0f) _baseEnchantressSkill1TargetRange = enchantressSkill1TargetRange > 0f ? enchantressSkill1TargetRange : 8.0f;
            if (_baseEnchantressSkill2TargetRange <= 0f) _baseEnchantressSkill2TargetRange = enchantressSkill2TargetRange > 0f ? enchantressSkill2TargetRange : 8.5f;

            if (attackRange <= 0.8f) attackRange = _baseAttackRange;
            if (attackCooldown <= 0.3f) attackCooldown = 0.5f;

            OnDamageChanged?.Invoke(attackDamage);
        }

        void Update()
        {
            if (Time.timeScale <= 0f) return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Time.timeScale > 0f && Input.GetKeyDown(KeyCode.O))
                ToggleDemoPower();
#endif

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

            if (Time.time - lastAttackTime > comboResetTime)
            {
                comboStep = 0;
            }
        }

        public bool IsAttackingMovement()
        {
            return Time.time < unlockMovementTime;
        }

        public CharacterType GetEffectiveCharacterType()
        {
            string nameLower = gameObject.name.ToLower();
            if (nameLower.Contains("enchant") || nameLower.Contains("phap") || nameLower.Contains("mage") || nameLower.Contains("wizard"))
                return CharacterType.Enchantress;
            if (nameLower.Contains("arch") || nameLower.Contains("cung") || nameLower.Contains("hunter"))
                return CharacterType.Archer;
            if (nameLower.Contains("sword") || nameLower.Contains("kiem") || nameLower.Contains("knight") || nameLower.Contains("warrior"))
                return CharacterType.Swordsman;

            return characterType;
        }

        #region ELEMENTAL SKILL LOGIC HELPERS
        /// <summary>
        /// Trả về hệ nguyên tố đặc trưng của Skill 1 (Z) theo từng nhân vật:
        /// - Pháp Sư (Enchantress): Lửa (Fire)
        /// - Cung Thủ (Archer): Độc (Poison)
        /// - Kiếm Sĩ (Swordsman): Lửa (Fire)
        /// </summary>
        public ElementType GetSkill1InherentElement()
        {
            var type = GetEffectiveCharacterType();
            switch (type)
            {
                case CharacterType.Enchantress: return ElementType.Fire;
                case CharacterType.Archer:      return ElementType.Poison;
                case CharacterType.Swordsman:   return ElementType.Fire;
                default:                        return ElementType.None;
            }
        }

        /// <summary>
        /// Trả về hệ nguyên tố đặc trưng của Skill 2 (X) theo từng nhân vật:
        /// - Pháp Sư (Enchantress): Độc (Poison)
        /// - Cung Thủ (Archer): Sấm Sét (Lightning)
        /// - Kiếm Sĩ (Swordsman): Băng (Ice)
        /// </summary>
        public ElementType GetSkill2InherentElement()
        {
            var type = GetEffectiveCharacterType();
            switch (type)
            {
                case CharacterType.Enchantress: return ElementType.Poison;
                case CharacterType.Archer:      return ElementType.Lightning;
                case CharacterType.Swordsman:   return ElementType.Ice;
                default:                        return ElementType.None;
            }
        }

        /// <summary>
        /// Kiểm tra xem Skill 1 (Z) có được kích hoạt hiệu ứng nguyên tố hay không:
        /// CHỈ KÍCH HOẠT KHI NGƯỜI CHƠI ĐÃ THỰC SỰ HỌC HỆ NGUYÊN TỐ CỦA SKILL 1 TRONG CÂY KỸ NĂNG.
        /// Chưa học -> Không có nguyên tố, không debuff, không tạo phản ứng.
        /// </summary>
        public bool IsSkill1ElementalActive(out ElementType activeElement)
        {
            activeElement = ElementType.None;
            if (SkillTreeManager.Instance == null) return false;

            string charId = GetEffectiveCharacterId();
            ElementType inherent = GetSkill1InherentElement();

            if (inherent != ElementType.None && SkillTreeManager.Instance.HasUnlockedElement(inherent, charId))
            {
                activeElement = inherent;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Kiểm tra xem Skill 2 (X) có được kích hoạt hiệu ứng nguyên tố hay không:
        /// CHỈ KÍCH HOẠT KHI NGƯỜI CHƠI ĐÃ THỰC SỰ HỌC HỆ NGUYÊN TỐ CỦA SKILL 2 TRONG CÂY KỸ NĂNG.
        /// Chưa học -> Không có nguyên tố, không debuff, không tạo phản ứng.
        /// </summary>
        public bool IsSkill2ElementalActive(out ElementType activeElement)
        {
            activeElement = ElementType.None;
            if (SkillTreeManager.Instance == null) return false;

            string charId = GetEffectiveCharacterId();
            ElementType inherent = GetSkill2InherentElement();

            if (inherent != ElementType.None && SkillTreeManager.Instance.HasUnlockedElement(inherent, charId))
            {
                activeElement = inherent;
                return true;
            }
            return false;
        }
        #endregion

        private IEnumerator PlayAudioDelayedCoroutine(float delay, System.Action audioAction)
        {
            if (delay > 0)
                yield return new WaitForSeconds(delay);
            audioAction?.Invoke();
        }

        void HandleAttackInput()
        {
            lastAttackTime = Time.time;
            nextAttackTime = Time.time + attackCooldown;
            unlockMovementTime = Time.time + attackFreezeTime;

            comboStep++;
            if (comboStep > 3) comboStep = 1;

            if (anim != null)
            {
                anim.SetInteger("comboStep", comboStep);
                anim.SetTrigger("attack");
            }

            CharacterType effType = GetEffectiveCharacterType();
            if (effType == CharacterType.Archer)
            {
                StartCoroutine(ShootArcherProjectileCoroutine(normalArrowPrefab, EffectiveAttackDamage, damageDelay, false, ElementType.None, archerNormalArrowRange, () => {
                    Ha.AudioManager.Instance?.PlayAttack(effType);
                }));
            }
            else
            {
                // Kiếm Sĩ & Phù Thủy luôn gây sát thương chém cận chiến diện rộng (Đánh thường vật lý thuần túy, không hiệu ứng nguyên tố)
                StartCoroutine(DealDamageAfterDelay(EffectiveAttackDamage, damageDelay, -1f, false));
                StartCoroutine(PlayAudioDelayedCoroutine(damageDelay, () => {
                    Ha.AudioManager.Instance?.PlayAttack(effType);
                }));
            }
        }

        void HandleSkill1Input()
        {
            PlayerHealth health = GetComponent<PlayerHealth>();
            if (health != null && !health.UseMana(skill1ManaCost))
            {
                Debug.Log($"<color=cyan>[PlayerCombat] Không đủ Mana để dùng Kỹ năng 1! Cần {skill1ManaCost} MP, hiện có {health.CurrentMana} MP.</color>");
                return;
            }

            nextSkill1Time = Time.time + (DemoPowerEnabled ? .35f : skill1Cooldown);
            unlockMovementTime = Time.time + skill1FreezeTime;

            if (anim != null) anim.SetTrigger("skill1");
            // SpawnCastVisual(); // Bỏ cái này để không hiện hit sprite lên giữa màn hình

            CharacterType effType = GetEffectiveCharacterType();
            bool isElemental = IsSkill1ElementalActive(out ElementType activeElement);
            if (!isElemental) activeElement = ElementType.None;

            System.Action playSkill1Audio = () => {
                Ha.AudioManager.Instance?.PlaySkill1(effType);
                if (isElemental && activeElement == ElementType.Poison)
                {
                    Game.Audio.GameSFX.PlayPoisonSpitCast();
                }
                else if (isElemental && activeElement == ElementType.Ice)
                {
                    Game.Audio.GameSFX.PlayIceSpikeCast();
                }
            };

            if (effType == CharacterType.Archer)
            {
                // Đồng bộ âm thanh xuất chiêu chính xác 100% tại thời điểm mũi tên rời cung
                StartCoroutine(TrackSkillRelease(ShootArcherProjectileCoroutine(skill1ProjectilePrefab, skill1Damage, skill1DamageDelay, isElemental, activeElement, archerSkill1Range, playSkill1Audio)));
            }
            else if (effType == CharacterType.Enchantress)
            {
                // Pháp Sư tung Skill Z -> Cột lửa dính trực tiếp lên kẻ địch nếu trong tầm, hoặc bùng lên ở mặt đất phía trước
                StartCoroutine(TrackSkillRelease(CastEnchantressSkill1FireCoroutine(isElemental, activeElement)));
                StartCoroutine(PlayAudioDelayedCoroutine(skill1DamageDelay, playSkill1Audio));
            }
            else
            {
                // Kiếm Sĩ tung Skill 1:
                // Nếu có projectile prefab (kiếm khí bay): chỉ bắn kiếm khí để gây sát thương 1 lần duy nhất từ 0m đến hết tầm bay
                // Nếu không có prefab thì mới fallback sang quét cận chiến DealDamageAfterDelay.
                if (skill1ProjectilePrefab != null)
                {
                    StartCoroutine(TrackSkillRelease(ShootArcherProjectileCoroutine(skill1ProjectilePrefab, skill1Damage, skill1DamageDelay, isElemental, activeElement, archerSkill1Range, playSkill1Audio)));
                }
                else
                {
                    StartCoroutine(TrackSkillRelease(DealDamageAfterDelay(skill1Damage, skill1DamageDelay, skill1Range, isElemental, activeElement)));
                    StartCoroutine(PlayAudioDelayedCoroutine(skill1DamageDelay, playSkill1Audio));
                }
            }
        }

        void HandleSkill2Input()
        {
            PlayerHealth health = GetComponent<PlayerHealth>();
            if (health != null && !health.UseMana(skill2ManaCost))
            {
                Debug.Log($"<color=cyan>[PlayerCombat] Không đủ Mana để dùng Kỹ năng 2! Cần {skill2ManaCost} MP, hiện có {health.CurrentMana} MP.</color>");
                return;
            }

            nextSkill2Time = Time.time + (DemoPowerEnabled ? .35f : skill2Cooldown);
            // Không khóa di chuyển khi dùng chiêu X để cả 3 nhân vật không bị khựng lại một nhịp
            unlockMovementTime = 0f;

            if (anim != null) anim.SetTrigger("skill2");
            // SpawnCastVisual(); // Bỏ cái này để không hiện hit sprite lên giữa màn hình

            CharacterType effType = GetEffectiveCharacterType();
            bool isElemental = IsSkill2ElementalActive(out ElementType activeElement);
            if (!isElemental) activeElement = ElementType.None;

            System.Action playSkill2Audio = () => {
                Ha.AudioManager.Instance?.PlaySkill2(effType);
                if (isElemental && activeElement == ElementType.Ice)
                {
                    Game.Audio.GameSFX.PlayIceSpikeCast();
                }
                else if (isElemental && activeElement == ElementType.Poison)
                {
                    Game.Audio.GameSFX.PlayPoisonSpitCast();
                }
            };

            if (effType == CharacterType.Archer)
            {
                // Đồng bộ âm thanh xuất chiêu chính xác 100% tại thời điểm mũi tên rời cung
                StartCoroutine(TrackSkillRelease(ShootArcherProjectileCoroutine(skill2ProjectilePrefab, skill2Damage, 0.2f, isElemental, activeElement, archerSkill2Range, playSkill2Audio)));
            }
            else if (effType == CharacterType.Swordsman)
            {
                // Kiếm Sĩ tung Skill X -> Quét sát thương trảm cực đại phía trước (4.0m) tại 0.25s
                StartCoroutine(TrackSkillRelease(DealDamageAfterDelay(skill2Damage, 0.25f, 4.0f, isElemental, activeElement)));
                StartCoroutine(PlayAudioDelayedCoroutine(0.25f, playSkill2Audio));
            }
            else if (effType == CharacterType.Enchantress)
            {
                // Pháp Sư tung Skill X -> Tạo bãi độc đầm lầy (Poison Zone) dưới chân kẻ địch hoặc mặt đất phía trước
                StartCoroutine(TrackSkillRelease(CastEnchantressSkill2PoisonCoroutine(isElemental, activeElement)));
                StartCoroutine(PlayAudioDelayedCoroutine(0.2f, playSkill2Audio));
            }
            else
            {
                // Phù Thủy khác / Default tung Skill X -> Giáng sấm sét diện rộng
                StartCoroutine(TrackSkillRelease(CastForwardLightningsCoroutine(isElemental, activeElement)));
                StartCoroutine(PlayAudioDelayedCoroutine(0.2f, playSkill2Audio));
            }
        }

        private IEnumerator TrackSkillRelease(IEnumerator skill)
        {
            pendingSkillReleases++;
            try { yield return skill; }
            finally { pendingSkillReleases = Mathf.Max(0, pendingSkillReleases - 1); }
        }

        private void OnDisable()
        {
            pendingSkillReleases = 0;
            unlockMovementTime = 0f;
        }

        private QuestHit ProjectileQuestHit => GetEffectiveCharacterType() == CharacterType.Archer ? QuestHit.Arrow : SwordQuestHit;
        private QuestHit SwordQuestHit => GetEffectiveCharacterType() == CharacterType.Swordsman ? QuestHit.Sword : QuestHit.None;

        IEnumerator ShootArcherProjectileCoroutine(
            GameObject projectilePrefab,
            int projectileDamage,
            float delay,
            bool isElemental = false,
            ElementType activeElement = ElementType.None,
            float maxRange = -1f,
            System.Action onSpawn = null)
        {
            yield return new WaitForSeconds(delay);

            onSpawn?.Invoke();

            if (projectilePrefab != null)
            {
                float facingDirection = Mathf.Sign(transform.localScale.x);
                Vector3 spawnPos = GetEffectiveAttackPoint();

                GameObject projectile = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);
                
                PlayerMagicOrb magicOrb = projectile.GetComponent<PlayerMagicOrb>();
                if (magicOrb == null)
                {
                    magicOrb = projectile.GetComponentInChildren<PlayerMagicOrb>();
                    if (!magicOrb) magicOrb = projectile.AddComponent<PlayerMagicOrb>();
                }
                magicOrb.damage = projectileDamage;
                magicOrb.questHit = ProjectileQuestHit;
                magicOrb.reactionElement = isElemental ? activeElement : ElementType.None;
                magicOrb.reactionHero = isElemental ? this : null;
                magicOrb.SetDirection(new Vector2(facingDirection, 0));
                magicOrb.critChance = _critChanceBonus;
                magicOrb.armorPierce = _armorPierceBonus;
                magicOrb.lifesteal = _lifestealBonus;
                magicOrb.ownerHealth = GetComponent<PlayerHealth>();

                // Giới hạn tầm bay tối đa của mũi tên theo từng chiêu (A, Z, X)
                if (maxRange > 0f)
                {
                    magicOrb.maxTravelDistance = maxRange;
                }

                // CHỈ GÁN NGUYÊN TỐ CHO SKILL KHI ĐÃ HỌC ĐÚNG NGUYÊN TỐ TƯƠNG ỨNG TRONG SKILL TREE
                if (isElemental && activeElement != ElementType.None && SkillTreeManager.Instance != null)
                {
                    magicOrb.orbElement = activeElement;

                    Sprite[] elemSprites = SkillTreeManager.Instance.GetElementalEffectSprites(activeElement);
                    magicOrb.skillEffectSprites = elemSprites;
                }
                else
                {
                    magicOrb.orbElement = ElementType.None;
                    magicOrb.reactionElement = ElementType.None;
                    magicOrb.reactionHero = null;
                    magicOrb.skillEffectSprites = null;
                }
            }
            else
            {
                // Dự phòng: Nếu chưa gán Prefab mũi tên trong Inspector -> Quét gây sát thương tầm xa phía trước
                float fallbackRange = maxRange > 0f ? maxRange : 4.0f;
                ApplyDamageToEnemies(projectileDamage, fallbackRange, isElemental, activeElement, ProjectileQuestHit);
            }
        }

        IEnumerator CastForwardLightningsCoroutine(bool isElemental = false, ElementType activeElement = ElementType.None)
        {
            yield return new WaitForSeconds(0.15f);

            float facingDirection = Mathf.Sign(transform.localScale.x);
            int actualSkill2Damage = skill2Damage > 0 ? skill2Damage : 60;

            if (lightningPrefab != null)
            {
                for (int i = 1; i <= lightningCount; i++)
                {
                    Vector3 spawnPos;
                    PlayerMagicOrb magicOrbTest = lightningPrefab.GetComponent<PlayerMagicOrb>();
                    if (magicOrbTest != null)
                    {
                        spawnPos = GetEffectiveAttackPoint();
                    }
                    else
                    {
                        float spawnX = transform.position.x + (facingDirection * distanceBetweenLightnings * i);
                        spawnPos = new Vector3(spawnX, transform.position.y + lightningOffsetY, transform.position.z);
                    }
                    
                    GameObject projectile = Instantiate(lightningPrefab, spawnPos, Quaternion.identity);
                    
                    LightningDamage lightningScript = projectile.GetComponent<LightningDamage>();
                    if (lightningScript == null) lightningScript = projectile.GetComponentInChildren<LightningDamage>();

                    PlayerMagicOrb magicOrb = projectile.GetComponent<PlayerMagicOrb>();
                    if (magicOrb == null) magicOrb = projectile.GetComponentInChildren<PlayerMagicOrb>();

                    if (lightningScript == null && magicOrb == null)
                    {
                        lightningScript = projectile.AddComponent<LightningDamage>();
                    }

                    if (lightningScript != null)
                    {
                        lightningScript.damageAmount = actualSkill2Damage;
                        lightningScript.damageRadius = 2.0f;
                        lightningScript.CauseDamage();
                    }

                    if (magicOrb != null)
                    {
                        magicOrb.damage = actualSkill2Damage;
                        magicOrb.SetDirection(new Vector2(facingDirection, 0));
                        magicOrb.critChance = _critChanceBonus;
                        magicOrb.armorPierce = _armorPierceBonus;
                        magicOrb.lifesteal = _lifestealBonus;
                        magicOrb.ownerHealth = GetComponent<PlayerHealth>();
                        if (isElemental && activeElement != ElementType.None && SkillTreeManager.Instance != null)
                        {
                            magicOrb.orbElement = activeElement;
                            magicOrb.reactionElement = activeElement;
                            magicOrb.reactionHero = this;
                            magicOrb.skillEffectSprites = SkillTreeManager.Instance.GetElementalEffectSprites(activeElement);
                        }
                        else
                        {
                            magicOrb.orbElement = ElementType.None;
                            magicOrb.reactionElement = ElementType.None;
                            magicOrb.reactionHero = null;
                            magicOrb.skillEffectSprites = null;
                        }
                    }

                    yield return new WaitForSeconds(timeBetweenLightnings);
                }
            }
            
            // Luôn luôn quét dự phòng gây sát thương diện rộng phía trước cho Pháp Sư
            ApplyDamageToEnemies(actualSkill2Damage, 6.0f, isElemental, activeElement);
        }

        #region ENCHANTRESS (PHÁP SƯ) SKILL LOGIC
        /// <summary>
        /// SKILL 1 (Z) PHÁP SƯ: CỘT LỬA THIÊU ĐỐT (FIREFALL)
        /// Tìm kẻ địch gần nhất phía trước trong phạm vi (mặc định 8m).
        /// Nếu có địch: Gọi ngọn lửa bùng phát dính chặt lên kẻ địch (theo chân nếu di chuyển), gây sát thương nổ lửa và thiêu đốt (Burn DoT).
        /// Nếu không có địch: Triệu hồi cột lửa đứng yên trên mặt đất phía trước mặt nhân vật.
        /// </summary>
        private IEnumerator CastEnchantressSkill1FireCoroutine(bool isElemental = false, ElementType activeElement = ElementType.None)
        {
            yield return new WaitForSeconds(skill1DamageDelay);

            float facingDir = Mathf.Sign(transform.localScale.x);
            float targetRange = enchantressSkill1TargetRange > 0f ? enchantressSkill1TargetRange : 8.0f;
            Transform targetEnemy = FindBestEnemyTarget(targetRange);

            GameObject firePrefab = enchantressSkill1Prefab != null ? enchantressSkill1Prefab : skill1ProjectilePrefab;
            if (firePrefab == null)
            {
                firePrefab = Resources.Load<GameObject>("Prefabs/Final/Enchantress_Skill1_Firefall_FX");
                #if UNITY_EDITOR
                if (firePrefab == null)
                {
                    firePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Final/Enchantress_Skill1_Firefall_FX.prefab");
                }
                #endif
            }

            float spawnX = targetEnemy ? targetEnemy.position.x : transform.position.x + facingDir * 3.5f;
            float groundY = FindGroundY(spawnX, targetEnemy);
            if (targetEnemy)
            {
                var body = SkillEffectOnHit.FindBody(targetEnemy);
                float feetY = body ? body.bounds.min.y : targetEnemy.position.y - .75f;
                if (float.IsNegativeInfinity(groundY) || feetY - groundY > .9f) groundY = feetY;
            }
            Vector3 spawnPos = new Vector3(spawnX, groundY + firefallGroundOffsetY, 0f);

            // Spawn hiệu ứng ngọn lửa đứng yên tại chỗ
            if (firePrefab != null)
            {
                GameObject fireObj = Instantiate(firePrefab, spawnPos, Quaternion.identity);

                // Loại bỏ PlayerMagicOrb nếu có để đảm bảo tuyệt đối không bay ngang
                PlayerMagicOrb orb = fireObj.GetComponent<PlayerMagicOrb>();
                if (orb)
                {
                    orb.enabled = false;
                    Destroy(orb);
                }

                // Đảm bảo ngọn lửa hiển thị trên lớp nhân vật
                var targetBody = targetEnemy ? SkillEffectOnHit.FindBody(targetEnemy) : null;
                foreach (var renderer in fireObj.GetComponentsInChildren<SpriteRenderer>())
                {
                    if (targetBody) renderer.sortingLayerID = targetBody.sortingLayerID;
                    renderer.sortingOrder = targetBody ? targetBody.sortingOrder + 4 : 5;
                }

                Destroy(fireObj, 0.7f);
            }

            // Gây sát thương nổ lửa diện rộng (bán kính 2m)
            // Nếu isElemental = true: truyền activeElement (ElementType.Fire) để gây hiệu ứng thiêu đốt + debuff
            // Nếu isElemental = false: truyền ElementType.None để chỉ gây sát thương 1 lần thuần túy
            int damage = skill1Damage > 0 ? skill1Damage : 35;
            ApplyAreaDamageToEnemies(targetEnemy ? targetEnemy.position : spawnPos, enchantressSkill1Radius > 0f ? enchantressSkill1Radius : 2.0f, damage, activeElement, QuestHit.Fire, isElemental);
        }

        /// <summary>
        /// SKILL 2 (X) PHÁP SƯ: BÃI ĐỘC ĐẦM LẦY (POISON ZONE)
        /// Tìm kẻ địch gần nhất phía trước trong phạm vi (mặc định 8.5m).
        /// Nếu có địch: Triệu hồi bãi độc ngay dưới chân kẻ địch trên mặt đất.
        /// Nếu không có địch: Triệu hồi bãi độc trên mặt đất phía trước mặt nhân vật.
        /// Bãi độc đứng yên, duy trì sủi bọt, gây sát thương liên tục và gắn debuff Độc.
        /// </summary>
        private IEnumerator CastEnchantressSkill2PoisonCoroutine(bool isElemental = false, ElementType activeElement = ElementType.None)
        {
            yield return new WaitForSeconds(0.2f);

            float facingDir = Mathf.Sign(transform.localScale.x);
            float targetRange = enchantressSkill2TargetRange > 0f ? enchantressSkill2TargetRange : 8.5f;
            Transform targetEnemy = FindBestEnemyTarget(targetRange, groundOnly: true);

            GameObject poisonPrefab = enchantressPoisonZonePrefab != null ? enchantressPoisonZonePrefab : (skill2ProjectilePrefab != null ? skill2ProjectilePrefab : lightningPrefab);
            if (poisonPrefab == null)
            {
                poisonPrefab = Resources.Load<GameObject>("Prefabs/Final/MagicOrb");
                #if UNITY_EDITOR
                if (poisonPrefab == null)
                {
                    poisonPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Final/MagicOrb.prefab");
                }
                #endif
            }

            LayerMask groundMask = LayerMask.GetMask("Ground");
            if (groundMask.value == 0) groundMask = 1 << 6;

            float targetX;
            float groundY;

            if (targetEnemy != null)
            {
                // Có kẻ địch: Luôn luôn đặt bãi độc xuống mặt đất bên dưới kẻ địch, khít sát mặt đất
                targetX = targetEnemy.position.x;
                groundY = FindGroundY(targetX, targetEnemy) + poisonZoneGroundOffsetY;
            }
            else
            {
                // Không có kẻ địch: Triệu hồi bãi độc ở mặt đất phía trước mặt, khít sát mặt đất
                targetX = transform.position.x + (facingDir * 4.0f);
                groundY = FindGroundY(targetX, null) + poisonZoneGroundOffsetY;
            }

            // Đặt bãi độc sát ngay mặt đất (PoisonZone_Visual đã căn pivot sát đất chuẩn xác)
            Vector3 spawnPos = new Vector3(targetX, groundY, 0f);

            if (poisonPrefab != null)
            {
                GameObject zoneObj = Instantiate(poisonPrefab, spawnPos, Quaternion.identity);

                // Loại bỏ PlayerMagicOrb để đảm bảo bãi độc tuyệt đối đứng yên
                PlayerMagicOrb orb = zoneObj.GetComponent<PlayerMagicOrb>();
                if (orb)
                {
                    orb.enabled = false;
                    Destroy(orb);
                }

                // Cố định hoàn toàn Rigidbody2D
                Rigidbody2D rb = zoneObj.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    rb.linearVelocity = Vector2.zero;
                    rb.bodyType = RigidbodyType2D.Kinematic;
                    rb.constraints = RigidbodyConstraints2D.FreezeAll;
                }

                // Gắn và thiết lập EnchantressPoisonZone
                EnchantressPoisonZone zone = zoneObj.GetComponent<EnchantressPoisonZone>();
                if (zone == null) zone = zoneObj.AddComponent<EnchantressPoisonZone>();

                int damage = skill2Damage > 0 ? skill2Damage : 55;
                zone.Initialize(
                    owner: this,
                    totalDamage: damage,
                    zoneDuration: enchantressPoisonZoneDuration > 0f ? enchantressPoisonZoneDuration : 3.5f,
                    interval: enchantressPoisonTickInterval > 0f ? enchantressPoisonTickInterval : 0.5f,
                    crit: _critChanceBonus,
                    pierce: _armorPierceBonus,
                    ls: _lifestealBonus,
                    elemental: isElemental
                );

            }
            else
            {
                // Fallback nếu không có prefab
                int damage = skill2Damage > 0 ? skill2Damage : 55;
                ApplyAreaDamageToEnemies(spawnPos, 2.5f, damage, activeElement, QuestHit.None, isElemental);
            }
        }

        /// <summary>
        /// Tìm tọa độ Y của mặt đất tại hoành độ X bằng Raycast.
        /// Đảm bảo bãi độc / cột lửa luôn bám sát mặt sàn người chơi đang đứng,
        /// tuyệt đối không bị dính lên tầng trên / trần nhà hoặc lơ lửng trên không.
        /// </summary>
        private float FindGroundY(float targetX, Transform targetEnemy = null)
        {
            LayerMask groundMask = LayerMask.GetMask("Ground");
            if (groundMask.value == 0) groundMask = 1 << 6;

            Transform gc = transform.Find("GroundCheck");
            float playerFeetY = gc != null ? gc.position.y : (transform.position.y - 1.05f);

            // Dò độ cao mặt sàn thực tế của người chơi
            RaycastHit2D playerGroundHit = Physics2D.Raycast(new Vector2(transform.position.x, transform.position.y + 0.3f), Vector2.down, 15f, groundMask);
            float currentFloorY = playerGroundHit.collider != null ? playerGroundHit.point.y : playerFeetY;

            float startY = (targetEnemy ? targetEnemy.position.y : transform.position.y) + .3f;
            foreach (var hit in Physics2D.RaycastAll(new Vector2(targetX, startY), Vector2.down, 30f, groundMask))
            {
                if (!hit.collider || hit.collider.isTrigger || hit.fraction <= 0f) continue;
                if (targetEnemy || hit.point.y <= currentFloorY + .35f) return hit.point.y;
            }
            return targetEnemy ? float.NegativeInfinity : currentFloorY;
        }

        /// <summary>
        /// Tìm kẻ địch còn sống gần nhất nằm ở phía trước mặt nhân vật trong phạm vi maxRange.
        /// </summary>
        private Transform FindBestEnemyTarget(float maxRange, bool groundOnly = false)
        {
            Vector2 origin = transform.position;
            Transform best = null;
            float bestDistance = maxRange * maxRange;
            foreach (var collider in Physics2D.OverlapCircleAll(origin, maxRange, TargetLayers))
            {
                var target = StatusEffectReceiver.EnemyRoot(collider);
                if (!target || SkillEffectOnHit.IsTargetDead(target)) continue;

                Vector2 point = collider.bounds.center;
                float distance = (point - origin).sqrMagnitude;
                if (distance > bestDistance || !IsAhead(point) || GroundBlocks(origin, point)) continue;

                if (groundOnly && collider.bounds.min.y - FindGroundY(target.position.x, target) > .7f)
                    continue;

                bestDistance = distance;
                best = target;
            }
            return best;
        }

        internal LayerMask TargetLayers => enemyLayers.value == 0 ? (LayerMask)Physics2D.AllLayers :
            (LayerMask)(enemyLayers.value | LayerMask.GetMask("Default", "Enemy"));

        private bool IsAhead(Vector2 point)
        {
            return (point.x - transform.position.x) * Mathf.Sign(transform.localScale.x) >= -.12f;
        }

        private static bool GroundBlocks(Vector2 from, Vector2 to)
        {
            var hits = Physics2D.LinecastAll(from, to, LayerMask.GetMask("Ground"));
            foreach (var hit in hits)
                if (hit.collider && !hit.collider.isTrigger && hit.fraction > 0f && hit.fraction < .98f) return true;
            return false;
        }

        /// <summary>
        /// Gây sát thương diện rộng hình tròn lên tất cả kẻ địch trong bán kính radius quanh vị trí center.
        /// </summary>
        public void ApplyAreaDamageToEnemies(Vector3 center, float radius, int damageAmount, ElementType element)
        {
            ApplyAreaDamageToEnemies(center, radius, damageAmount, element, QuestHit.None);
        }

        private void ApplyAreaDamageToEnemies(Vector3 center, float radius, int damageAmount, ElementType element, QuestHit questHit, bool applyDebuff = true)
        {
            Collider2D[] colliders = Physics2D.OverlapCircleAll(center, radius, TargetLayers);
            if (colliders == null || colliders.Length == 0) return;

            int finalDamage = damageAmount;
            bool isCrit = false;

            if (_armorPierceBonus > 0f)
            {
                finalDamage = Mathf.RoundToInt(finalDamage * (1f + _armorPierceBonus));
            }
            if (_critChanceBonus > 0f && UnityEngine.Random.value < _critChanceBonus)
            {
                finalDamage = Mathf.RoundToInt(finalDamage * 1.5f);
                isCrit = true;
                Debug.Log($"[PlayerCombat] BẠO KÍCH (CRIT)! Sát thương x1.5: {finalDamage}");
            }

            int totalDamageDealt = ApplyDirectHits(colliders, finalDamage, isCrit, element, applyDebuff, questHit);

            // Hút máu (Lifesteal)
            if (_lifestealBonus > 0f && totalDamageDealt > 0)
            {
                PlayerHealth playerHealth = GetComponent<PlayerHealth>();
                if (playerHealth != null)
                {
                    int healAmount = Mathf.Max(1, Mathf.RoundToInt(totalDamageDealt * _lifestealBonus));
                    playerHealth.Heal(healAmount);
                    Debug.Log($"[PlayerCombat] HÚT MÁU! Hồi {healAmount} HP từ {totalDamageDealt} sát thương diện rộng.");
                }
            }
        }

        #endregion

        IEnumerator DealDamageAfterDelay(int damageAmount, float delay, float customRange = -1f, bool isElemental = false, ElementType element = ElementType.None)
        {
            yield return new WaitForSeconds(delay);
            ApplyDamageToEnemies(damageAmount, customRange < 0f ? attackRange : customRange, isElemental, element, SwordQuestHit);
        }

        public void TriggerDamage()
        {
            ApplyDamageToEnemies(EffectiveAttackDamage, -1f, false, ElementType.None, SwordQuestHit);
        }

        private Vector3 GetEffectiveAttackPoint()
        {
            if (attackPoint != null) return attackPoint.position;
            float facingDir = Mathf.Sign(transform.localScale.x);
            return transform.position + new Vector3(facingDir * 0.8f, 0, 0);
        }

        private void ApplyDamageToEnemies(int damageAmount, float range = -1f, bool isElemental = false, ElementType element = ElementType.None, QuestHit questHit = QuestHit.None)
        {
            float actualRange = range > 0f ? range : attackRange;
            Vector3 origin = GetEffectiveAttackPoint();

            var hitEnemies = Physics2D.OverlapCircleAll(origin, actualRange, TargetLayers);

            int finalDamage = damageAmount;
            bool isCrit = false;
            if (_armorPierceBonus > 0f)
            {
                finalDamage = Mathf.RoundToInt(finalDamage * (1f + _armorPierceBonus));
            }
            if (_critChanceBonus > 0f && UnityEngine.Random.value < _critChanceBonus)
            {
                finalDamage = Mathf.RoundToInt(finalDamage * 1.5f);
                isCrit = true;
                Debug.Log($"[PlayerCombat] BẠO KÍCH (CRIT)! Sát thương x1.5: {finalDamage}");
            }

            int totalDamageDealt = ApplyDirectHits(hitEnemies, finalDamage, isCrit, element, isElemental, questHit, forwardOnly: true);

            // Hút máu (Lifesteal) từ tổng sát thương gây ra
            if (_lifestealBonus > 0f && totalDamageDealt > 0)
            {
                PlayerHealth playerHealth = GetComponent<PlayerHealth>();
                if (playerHealth != null)
                {
                    int healAmount = Mathf.Max(1, Mathf.RoundToInt(totalDamageDealt * _lifestealBonus));
                    playerHealth.Heal(healAmount);
                    Debug.Log($"[PlayerCombat] HÚT MÁU! Hồi {healAmount} HP từ {totalDamageDealt} sát thương gây ra.");
                }
            }
        }

        private int ApplyDirectHits(Collider2D[] colliders, int damage, bool critical, ElementType element,
            bool applyDebuff, QuestHit questHit, bool forwardOnly = false)
        {
            var seen = new HashSet<Transform>();
            int total = 0;
            foreach (var collider in colliders)
            {
                if (!collider || collider.CompareTag("Player") || collider.gameObject == gameObject) continue;
                var target = StatusEffectReceiver.EnemyRoot(collider);
                if (!target || SkillEffectOnHit.IsTargetDead(target)) continue;
                Vector2 point = collider.bounds.center;
                if (forwardOnly && (!IsAhead(point) || GroundBlocks(transform.position, point))) continue;
                if (!seen.Add(target)) continue;

                var receiver = element == ElementType.None ? null : StatusEffectReceiver.For(target);
                var reaction = receiver ? receiver.PrepareHit(element, this) : StatusEffectReceiver.Reaction.None;
                int hitDamage = StatusEffectReceiver.DirectDamage(damage, reaction);
                if (target.TryGetComponent<EnemyHealth>(out var enemy))
                    enemy.TakeDamage(hitDamage, critical, false, questHit);
                else if (target.TryGetComponent<Dat.EnemyHealth>(out var datEnemy))
                    datEnemy.TakeDamage(hitDamage, critical, false, questHit);
                else if (target.TryGetComponent<global::BossHealth>(out var boss))
                    boss.TakeDamage(hitDamage, critical, false);
                else if (target.TryGetComponent<Dat.BossHealth>(out var datBoss))
                    datBoss.TakeDamage(hitDamage, critical, false);
                total += hitDamage;
                if (reaction != StatusEffectReceiver.Reaction.None)
                    receiver.FinishHit(reaction, damage, questHit);
                else if (applyDebuff && element != ElementType.None)
                    SpawnElementalEffectOnTarget(target, damage, element);
            }
            return total;
        }

        private void SpawnElementalEffectOnTarget(Transform target, int baseDamage = 20, ElementType element = ElementType.None)
        {
            if (target == null || element == ElementType.None || SkillEffectOnHit.IsTargetDead(target)) return;

            var receiver = StatusEffectReceiver.For(target);
            receiver.ShowElementStatus(element, StatusEffectReceiver.GetDebuffDuration(element));
            receiver.ApplyDebuff(element, baseDamage);
        }

        private void SpawnCastVisual()
        {
            if (SkillTreeManager.Instance == null) return;
            Sprite[] elemSprites = SkillTreeManager.Instance.GetActiveElementalEffectSprites(GetEffectiveCharacterId());
            if (elemSprites == null) elemSprites = SkillTreeManager.Instance.GetActiveElementalEffectSprites();

            if (elemSprites != null)
            {
                Vector3 spawnPos = GetEffectiveAttackPoint();
                SkillEffectOnHit.SpawnCastEffect(spawnPos, elemSprites, 0.7f, 1.2f);
            }
        }

        public string GetEffectiveCharacterId()
        {
            var type = GetEffectiveCharacterType();
            switch (type)
            {
                case CharacterType.Enchantress: return "Enchantress";
                case CharacterType.Archer: return "Archer";
                case CharacterType.Swordsman: return "Swordsman";
                default: return "DefaultPlayer";
            }
        }

        // ─── API DÀNH CHO SKILL TREE VÀ EQUIPMENT MANAGER ───
        public void SetAttackDamage(int value)
        {
            if (value <= 0) value = 20;
            attackDamage = value;
            _baseAttackDamage = value;
            OnDamageChanged?.Invoke(attackDamage);
        }

        public void SetDamagePercentBonus(float percent)
        {
            _damagePercentBonus = percent;
            attackDamage = Mathf.RoundToInt(_baseAttackDamage * (1f + _damagePercentBonus));
            OnDamageChanged?.Invoke(attackDamage);
        }

        public void SetSkillDamagePercentBonus(float percent)
        {
            _skillDamagePercentBonus = percent;
        }

        public void SetAttackSpeedBonus(float percent)
        {
            _attackSpeedPercentBonus = percent;
            attackCooldown = _baseAttackCooldown / (1f + _attackSpeedPercentBonus);
        }

        public void SetAttackRangeBonus(float percent)
        {
            _attackRangePercentBonus = percent;
            if (_baseAttackRange <= 0f) _baseAttackRange = attackRange > 0.8f ? attackRange : 1.3f;
            if (_baseArcherNormalArrowRange <= 0f) _baseArcherNormalArrowRange = archerNormalArrowRange > 0f ? archerNormalArrowRange : 8.0f;
            if (_baseArcherSkill1Range <= 0f) _baseArcherSkill1Range = archerSkill1Range > 0f ? archerSkill1Range : 10.0f;
            if (_baseArcherSkill2Range <= 0f) _baseArcherSkill2Range = archerSkill2Range > 0f ? archerSkill2Range : 12.0f;
            if (_baseEnchantressSkill1TargetRange <= 0f) _baseEnchantressSkill1TargetRange = enchantressSkill1TargetRange > 0f ? enchantressSkill1TargetRange : 8.0f;
            if (_baseEnchantressSkill2TargetRange <= 0f) _baseEnchantressSkill2TargetRange = enchantressSkill2TargetRange > 0f ? enchantressSkill2TargetRange : 8.5f;

            float multiplier = 1f + _attackRangePercentBonus;
            attackRange = _baseAttackRange * multiplier;
            archerNormalArrowRange = _baseArcherNormalArrowRange * multiplier;
            archerSkill1Range = _baseArcherSkill1Range * multiplier;
            archerSkill2Range = _baseArcherSkill2Range * multiplier;
            enchantressSkill1TargetRange = _baseEnchantressSkill1TargetRange * multiplier;
            enchantressSkill2TargetRange = _baseEnchantressSkill2TargetRange * multiplier;

            Debug.Log($"[PlayerCombat] Bonus tầm đánh/tầm bay: +{_attackRangePercentBonus * 100:F1}%. Tầm cận chiến: {attackRange:F2}m, Tên thường: {archerNormalArrowRange:F2}m, Skill 1: {archerSkill1Range:F2}m, Skill 2: {archerSkill2Range:F2}m");
        }

        public void SetCombatSecondaryBonuses(float crit, float pierce, float lifesteal)
        {
            _critChanceBonus = crit;
            _armorPierceBonus = pierce;
            _lifestealBonus = lifesteal;
            Debug.Log($"[PlayerCombat] Bonus chiến đấu phụ: Bạo kích {_critChanceBonus * 100:F1}%, Xuyên giáp {_armorPierceBonus * 100:F1}%, Hút máu {_lifestealBonus * 100:F1}%");
        }

        public void AddAttackDamage(int amount)
        {
            attackDamage += amount;
            _baseAttackDamage = attackDamage;
            OnDamageChanged?.Invoke(attackDamage);
        }

        // ─── CUỒNG BẠO (NODE 8 CHIẾN ĐẤU - KÍCH HOẠT KHI MÁU <= 15%) ───
        [Header("=== CUỒNG BẠO (NODE 8 CHIẾN ĐẤU) ===")]
        public bool isBerserkActive = false;
        private Coroutine _berserkCoroutine;

        public void TriggerBerserk(float duration = 8.0f)
        {
            if (_berserkCoroutine != null) StopCoroutine(_berserkCoroutine);

            // PHÁT ÂM THANH TIẾNG GẦM CUỒNG NỘ BỘC PHÁT SỨC MẠNH
            Game.Audio.GameSFX.PlayBerserkRoar();

            _berserkCoroutine = StartCoroutine(BerserkRoutine(duration));
        }

        private IEnumerator BerserkRoutine(float duration)
        {
            isBerserkActive = true;
            // Tăng đột biến: Sát thương +40%, Tốc đánh +40%, Hút máu +10%
            _damagePercentBonus += 0.40f;
            _attackSpeedPercentBonus += 0.40f;
            _lifestealBonus += 0.10f;
            attackCooldown = _baseAttackCooldown / (1f + _attackSpeedPercentBonus);
            attackDamage = Mathf.RoundToInt(_baseAttackDamage * (1f + _damagePercentBonus));
            OnDamageChanged?.Invoke(attackDamage);

            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            Color originalColor = sr != null ? sr.color : Color.white;

            Debug.Log($"<color=red>[PlayerCombat] KÍCH HOẠT CUỒNG BẠO! Sát thương +40% (ATK -> {attackDamage}), Tốc đánh +40%, Hút máu +10% trong 8s!</color>");

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                if (sr != null)
                {
                    float pingPong = Mathf.PingPong(Time.time * 5f, 0.35f);
                    sr.color = new Color(1f, 0.25f + pingPong, 0.25f + pingPong, 1f);
                }
                yield return null;
            }

            _damagePercentBonus -= 0.40f;
            _attackSpeedPercentBonus -= 0.40f;
            _lifestealBonus -= 0.10f;
            attackCooldown = _baseAttackCooldown / (1f + _attackSpeedPercentBonus);
            attackDamage = Mathf.RoundToInt(_baseAttackDamage * (1f + _damagePercentBonus));
            OnDamageChanged?.Invoke(attackDamage);
            if (sr != null) sr.color = originalColor;

            isBerserkActive = false;
            _berserkCoroutine = null;
            Debug.Log($"[PlayerCombat] Kết thúc trạng thái Cuồng Bạo. ATK phục hồi -> {attackDamage}.");
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(GetEffectiveAttackPoint(), attackRange);
        }
    }
}