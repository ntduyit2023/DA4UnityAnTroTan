using System;
using System.Collections.Generic;
using UnityEngine;
using Game.CharacterSystem;

namespace Nhan
{
    /// <summary>
    /// ====================================================================================
    /// SINGLETON QUẢN LÝ HỆ THỐNG CÂY KỸ NĂNG (SKILL TREE MANAGER)
    /// ====================================================================================
    /// - Quản lý 32 node kỹ năng theo bản thiết kế chuẩn (4 Hệ Nguyên Tố + Chiến Đấu + Sinh Tồn).
    /// - Cơ chế Exclusive Elemental Lock: Chọn 1 hệ sẽ tự động phong ấn 3 hệ còn lại.
    /// - Quản lý cây kỹ năng ĐỘC LẬP cho từng nhân vật, dùng chung chìa khóa.
    /// - Cung cấp Sprite hiệu ứng đạn dính quái (On-Hit Effect) cho PlayerMagicOrb.
    /// ====================================================================================
    /// </summary>
    [AddComponentMenu("Game/Skill Tree Manager")]
    public class SkillTreeManager : MonoBehaviour
    {
        public static SkillTreeManager Instance { get; private set; }

        public event Action<int> OnKeyCountChanged;
        public event Action<SkillNodeId> OnNodeUnlocked;

        [Header("=== CÀI ĐẶT CHÌA KHÓA KHỞI ĐẦU ===")]
        [Tooltip("Số chìa khóa cấp sẵn khi bắt đầu game mới (kho dùng chung toàn Party)")]
        public int startingKeys = 10;

        // Lưu kho chìa khóa DÙNG CHUNG CHO TOÀN PARTY
        [SerializeField] private int _sharedKeyCount = -1;

        /// <summary>
        /// Số chìa khóa dùng chung của toàn party.
        /// </summary>
        public int KeyCount => GetKeyCount();

        [Header("=== SPRITE SHEET HIỆU ỨNG DÍNH QUÁI (ON-HIT EFFECT) ===")]
        [Tooltip("Kéo toàn bộ các frame của spritesheet băng vào đây")]
        public Sprite[] iceHitSprites;
        [Tooltip("Kéo toàn bộ các frame của spritesheet lửa vào đây")]
        public Sprite[] fireHitSprites;
        [Tooltip("Kéo toàn bộ các frame của spritesheet sấm sét vào đây")]
        public Sprite[] lightningHitSprites;
        [Tooltip("Kéo toàn bộ các frame của spritesheet độc vào đây")]
        public Sprite[] poisonHitSprites;

        // Lưu danh sách node đã mở khóa RIÊNG CHO TỪNG NHÂN VẬT (Key: characterId)
        private Dictionary<string, HashSet<SkillNodeId>> _characterUnlockedNodes = new Dictionary<string, HashSet<SkillNodeId>>();
        
        // Dictionary lưu cơ sở dữ liệu tĩnh của 32 node
        private Dictionary<SkillNodeId, SkillNodeDef> _nodeDatabase = new Dictionary<SkillNodeId, SkillNodeDef>();

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeDatabase();
        }

        void Start()
        {
            CharacterManager.OnCharacterSwitched += OnCharacterSwitchedHandler;

            // Nếu là game mới (chưa có Save), cấp startingKeys nếu chưa có dữ liệu
            if (!Game.SaveSystem.GameSaveManager.HasSaveData())
            {
                if (_sharedKeyCount < 0)
                {
                    SetKeyCount(startingKeys);
                }
            }
        }

        [ContextMenu("Cộng 20 Chìa Khóa Test")]
        public void Add20TestKeys()
        {
            AddKeys(20);
        }

        void OnDestroy()
        {
            CharacterManager.OnCharacterSwitched -= OnCharacterSwitchedHandler;
        }

        private void OnCharacterSwitchedHandler(CharacterSlot slot)
        {
            ApplyAllBonuses();
            // Cập nhật số chìa khóa hiển thị theo kho riêng của nhân vật mới
            OnKeyCountChanged?.Invoke(KeyCount);
            if (slot != null && slot.data != null)
            {
                OnNodeUnlocked?.Invoke(SkillNodeId.Ice_T1); // Trigger refresh UI
            }
        }

        private void InitializeDatabase()
        {
            _nodeDatabase.Clear();
            SkillNodeDef[] allNodes = SkillTreeDatabase.GetAllNodes();
            foreach (var node in allNodes)
            {
                _nodeDatabase[node.id] = node;
            }
        }

        /// <summary>
        /// Lấy ID của nhân vật đang active hiện tại.
        /// </summary>
        public string GetCurrentCharacterId()
        {
            var activeSlot = CharacterManager.Instance?.ActiveSlot;
            if (activeSlot != null && activeSlot.data != null && !string.IsNullOrEmpty(activeSlot.data.characterId))
            {
                return activeSlot.data.characterId;
            }
            return "DefaultPlayer";
        }

        /// <summary>
        /// Lấy danh sách node đã mở khóa của 1 nhân vật cụ thể (mặc định = nhân vật active).
        /// </summary>
        public HashSet<SkillNodeId> GetUnlockedNodesForCharacter(string charId = null)
        {
            if (string.IsNullOrEmpty(charId))
                charId = GetCurrentCharacterId();

            if (!_characterUnlockedNodes.TryGetValue(charId, out var set))
            {
                set = new HashSet<SkillNodeId>();
                _characterUnlockedNodes[charId] = set;
            }
            return set;
        }

        /// <summary>
        /// Kiểm tra xem nhân vật đã mở khóa hệ nguyên tố này chưa (học ít nhất 1 node thuộc hệ).
        /// Cho phép mở đồng thời cả 2 hệ nguyên tố của nhân vật tương ứng với 2 kỹ năng.
        /// </summary>
        public bool HasUnlockedElement(ElementType el, string charId = null)
        {
            if (el == ElementType.None) return false;
            var unlockedSet = GetUnlockedNodesForCharacter(charId);
            foreach (var id in unlockedSet)
            {
                if (SkillTreeDatabase.GetNodeElement(id) == el)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Lấy tất cả các hệ nguyên tố mà nhân vật đã mở khóa học.
        /// </summary>
        public List<ElementType> GetChosenElements(string charId = null)
        {
            var list = new List<ElementType>();
            var unlockedSet = GetUnlockedNodesForCharacter(charId);
            foreach (var id in unlockedSet)
            {
                ElementType el = SkillTreeDatabase.GetNodeElement(id);
                if (el != ElementType.None && !list.Contains(el))
                {
                    list.Add(el);
                }
            }
            return list;
        }

        /// <summary>
        /// Lấy Hệ Nguyên Tố đầu tiên đã mở (để tương thích ngược). Trả về ElementType.None nếu chưa mở node nào.
        /// </summary>
        public ElementType GetChosenElement(string charId = null)
        {
            var unlockedSet = GetUnlockedNodesForCharacter(charId);
            foreach (var id in unlockedSet)
            {
                ElementType el = SkillTreeDatabase.GetNodeElement(id);
                if (el != ElementType.None)
                {
                    return el;
                }
            }

            return ElementType.None;
        }

        /// <summary>
        /// Lý do một node bị chặn bởi nguyên tố
        /// </summary>
        public enum ElementBlockReason
        {
            None,
            IncompatibleWithClass,  // Không thuộc hệ nguyên tố của nhân vật này (VD: Kiếm sĩ xem Độc/Sét)
            OppositeElementChosen   // Đã gỡ bỏ: hiện tại cho phép học đồng thời cả 2 hệ!
        }

        /// <summary>
        /// Kiểm tra xem nhân vật có ĐƯỢC PHÉP tiếp cận hệ nguyên tố này không:
        /// - Cung thủ (Archer): Độc (Poison) & Sét (Lightning)
        /// - Kiếm sĩ (Swordsman): Lửa (Fire) & Băng (Ice)
        /// - Pháp sư (Enchantress): Lửa (Fire) & Độc (Poison)
        /// </summary>
        public bool IsElementAllowedForCharacter(ElementType element, string charId = null)
        {
            if (element == ElementType.None) return true; // Nhánh Chiến Đấu & Sinh Tồn luôn cho phép

            if (string.IsNullOrEmpty(charId))
            {
                charId = GetCurrentCharacterId();
            }

            string lower = (charId ?? "").ToLower();

            // Cung thủ: Độc & Sét
            if (lower.Contains("archer") || lower.Contains("cung"))
            {
                return element == ElementType.Poison || element == ElementType.Lightning;
            }
            // Kiếm sĩ: Lửa & Băng
            if (lower.Contains("sword") || lower.Contains("kiem") || lower.Contains("kiếm"))
            {
                return element == ElementType.Fire || element == ElementType.Ice;
            }
            // Pháp sư: Lửa & Độc
            if (lower.Contains("enchant") || lower.Contains("phap") || lower.Contains("pháp") || lower.Contains("mage"))
            {
                return element == ElementType.Fire || element == ElementType.Poison;
            }

            // Fallback: nếu không nhận diện được ID thì cho phép
            return true;
        }

        /// <summary>
        /// Lấy lý do cụ thể node nguyên tố bị chặn (để UI hiển thị thông báo chính xác cho người chơi).
        /// ĐÃ BỎ CHẶN PHONG ẤN HỆ: Cho phép học đồng thời cả 2 hệ nguyên tố tương ứng với 2 kỹ năng.
        /// </summary>
        public ElementBlockReason GetElementBlockReason(SkillNodeId nodeId, string charId = null)
        {
            ElementType nodeEl = SkillTreeDatabase.GetNodeElement(nodeId);
            if (nodeEl == ElementType.None) return ElementBlockReason.None;

            if (string.IsNullOrEmpty(charId)) charId = GetCurrentCharacterId();

            // Kiểm tra giới hạn nguyên tố theo class nhân vật (không đúng class thì chặn)
            if (!IsElementAllowedForCharacter(nodeEl, charId))
            {
                return ElementBlockReason.IncompatibleWithClass;
            }

            // ĐÃ GỠ BỎ giới hạn chọn 1 trong 2: Nhân vật có thể mở cả 2 hệ cùng lúc!
            return ElementBlockReason.None;
        }

        /// <summary>
        /// Kiểm tra xem 1 node nguyên tố có bị khóa/phong ấn không:
        /// 1) Bị khóa do nhân vật KHÔNG TƯƠNG THÍCH hệ này (VD: Kiếm sĩ xem Độc/Sét).
        /// 2) Bị phong ấn do nhân vật đã chuyên tu hệ kia (chỉ chọn 1 trong 2 hệ).
        /// </summary>
        public bool IsNodeBlockedByElementSelection(SkillNodeId nodeId, string charId = null)
        {
            return GetElementBlockReason(nodeId, charId) != ElementBlockReason.None;
        }

        /// <summary>
        /// Trả về Mảng Sprite[] hiệu ứng đạn dính quái theo loại nguyên tố truyền vào.
        /// </summary>
        public Sprite[] GetElementalEffectSprites(ElementType el)
        {
            Sprite[] s = null;
            switch (el)
            {
                case ElementType.Ice: s = iceHitSprites; break;
                case ElementType.Fire: s = fireHitSprites; break;
                case ElementType.Lightning: s = lightningHitSprites; break;
                case ElementType.Poison: s = poisonHitSprites; break;
            }

            if (s != null && s.Length > 0) return s;

            // Fallback
            if (poisonHitSprites != null && poisonHitSprites.Length > 0 && el == ElementType.Poison) return poisonHitSprites;
            if (iceHitSprites != null && iceHitSprites.Length > 0 && el == ElementType.Ice) return iceHitSprites;
            if (fireHitSprites != null && fireHitSprites.Length > 0 && el == ElementType.Fire) return fireHitSprites;
            if (lightningHitSprites != null && lightningHitSprites.Length > 0 && el == ElementType.Lightning) return lightningHitSprites;

            return null;
        }

        /// <summary>
        /// Trả về Mảng Sprite[] hiệu ứng đạn dính quái theo hệ nguyên tố nhân vật đang chọn.
        /// </summary>
        public Sprite[] GetActiveElementalEffectSprites(string charId = null)
        {
            ElementType el = GetChosenElement(charId);
            return GetElementalEffectSprites(el);
        }

        /// <summary>
        /// Lấy số chìa khóa dùng chung của cả party.
        /// </summary>
        public int GetKeyCount(string charId = null)
        {
            if (_sharedKeyCount < 0)
            {
                _sharedKeyCount = startingKeys;
            }
            return _sharedKeyCount;
        }

        public void AddKeys(int amount, string charId = null)
        {
            if (amount <= 0) return;
            if (_sharedKeyCount < 0) _sharedKeyCount = startingKeys;
            _sharedKeyCount += amount;
            OnKeyCountChanged?.Invoke(_sharedKeyCount);
            Debug.Log($"[SkillTreeManager] +{amount} Chìa Khóa (Party Shared). Tổng hiện tại: {_sharedKeyCount}");
        }

        public bool SpendKeys(int amount, string charId = null)
        {
            if (amount <= 0) return true;
            if (_sharedKeyCount < 0) _sharedKeyCount = startingKeys;
            if (_sharedKeyCount < amount) return false;

            _sharedKeyCount -= amount;
            OnKeyCountChanged?.Invoke(_sharedKeyCount);
            return true;
        }

        public bool IsNodeUnlocked(SkillNodeId nodeId)
        {
            var unlockedSet = GetUnlockedNodesForCharacter();
            return unlockedSet.Contains(nodeId);
        }

        public SkillNodeDef GetNodeDef(SkillNodeId nodeId)
        {
            if (_nodeDatabase.TryGetValue(nodeId, out SkillNodeDef def))
                return def;
            return default;
        }

        public Dictionary<SkillNodeId, SkillNodeDef> GetAllNodeDefs()
        {
            return _nodeDatabase;
        }

        public bool CanUnlock(SkillNodeId nodeId)
        {
            string charId = GetCurrentCharacterId();
            var unlockedSet = GetUnlockedNodesForCharacter(charId);
            if (unlockedSet.Contains(nodeId)) return false;
            if (IsNodeBlockedByElementSelection(nodeId, charId)) return false;
            if (!_nodeDatabase.TryGetValue(nodeId, out SkillNodeDef def)) return false;
            if (GetKeyCount(charId) < def.keyCost) return false;

            if (def.prerequisites != null && def.prerequisites.Length > 0)
            {
                foreach (var prereqId in def.prerequisites)
                {
                    if (!unlockedSet.Contains(prereqId))
                        return false;
                }
            }
            return true;
        }

        public bool ArePrerequisitesMet(SkillNodeId nodeId)
        {
            var unlockedSet = GetUnlockedNodesForCharacter();
            if (unlockedSet.Contains(nodeId)) return true;
            if (IsNodeBlockedByElementSelection(nodeId)) return false;
            if (!_nodeDatabase.TryGetValue(nodeId, out SkillNodeDef def)) return false;
            if (def.prerequisites == null || def.prerequisites.Length == 0) return true;

            foreach (var prereqId in def.prerequisites)
            {
                if (!unlockedSet.Contains(prereqId))
                    return false;
            }
            return true;
        }

        public bool UnlockNode(SkillNodeId nodeId)
        {
            if (!CanUnlock(nodeId)) return false;

            SkillNodeDef def = _nodeDatabase[nodeId];
            string charId = GetCurrentCharacterId();
            if (!SpendKeys(def.keyCost, charId)) return false;

            var unlockedSet = GetUnlockedNodesForCharacter(charId);
            unlockedSet.Add(nodeId);

            ApplyAllBonuses();
            OnNodeUnlocked?.Invoke(nodeId);
            Game.SaveSystem.GameSaveManager.SaveGame();

            Debug.Log($"[SkillTreeManager] Đã mở khóa thành công node [{def.displayName}] cho nhân vật [{charId}] (Còn {GetKeyCount(charId)} keys)");
            return true;
        }

        public void ApplyAllBonuses()
        {
            string charId = GetCurrentCharacterId();
            var unlockedSet = GetUnlockedNodesForCharacter(charId);

            float totalMaxHP = 0;
            float totalHPRegen = 0;
            float totalDamagePercent = 0;
            float totalSkillDamagePercent = 0;
            float totalMoveSpeedPercent = 0;
            float totalAttackSpeedPercent = 0;
            float totalCritChancePercent = 0;
            float totalArmorPiercePercent = 0;
            float totalLifestealPercent = 0;
            float totalDamageReductionPercent = 0;
            float totalDodgeChancePercent = 0;
            float totalAttackRangePercent = 0;

            foreach (var nodeId in unlockedSet)
            {
                if (!_nodeDatabase.TryGetValue(nodeId, out SkillNodeDef def)) continue;

                foreach (var bonus in def.bonuses)
                {
                    switch (bonus.type)
                    {
                        case BonusType.MaxHP: totalMaxHP += bonus.value; break;
                        case BonusType.HPRegenPerSec: totalHPRegen += bonus.value; break;
                        case BonusType.DamagePercent: totalDamagePercent += bonus.value; break;
                        case BonusType.SkillDamagePercent: totalSkillDamagePercent += bonus.value; break;
                        case BonusType.MoveSpeedPercent: totalMoveSpeedPercent += bonus.value; break;
                        case BonusType.AttackSpeedPercent: totalAttackSpeedPercent += bonus.value; break;
                        case BonusType.CritChancePercent: totalCritChancePercent += bonus.value; break;
                        case BonusType.ArmorPiercePercent: totalArmorPiercePercent += bonus.value; break;
                        case BonusType.LifestealPercent: totalLifestealPercent += bonus.value; break;
                        case BonusType.DamageReductionPercent: totalDamageReductionPercent += bonus.value; break;
                        case BonusType.DodgeChancePercent: totalDodgeChancePercent += bonus.value; break;
                        case BonusType.AttackRangePercent: totalAttackRangePercent += bonus.value; break;
                    }
                }
            }

            var charManager = CharacterManager.Instance;
            if (charManager == null || charManager.ActiveSlot == null) return;

            PlayerHealth health = charManager.ActiveSlot.health;
            if (health != null)
            {
                health.SetBonusMaxHealth(Mathf.RoundToInt(totalMaxHP));
                health.SetHpRegen(totalHPRegen);
                health.SetSurvivalBonuses(totalDamageReductionPercent, totalDodgeChancePercent);
            }

            PlayerCombat combat = charManager.ActiveSlot.Transform?.GetComponent<PlayerCombat>();
            if (combat != null)
            {
                combat.SetDamagePercentBonus(totalDamagePercent);
                combat.SetSkillDamagePercentBonus(totalSkillDamagePercent);
                combat.SetAttackSpeedBonus(totalAttackSpeedPercent);
                combat.SetAttackRangeBonus(totalAttackRangePercent);
                combat.SetCombatSecondaryBonuses(totalCritChancePercent, totalArmorPiercePercent, totalLifestealPercent);
            }

            PlayerController controller = charManager.ActiveSlot.Transform?.GetComponent<PlayerController>();
            if (controller != null)
            {
                controller.SetMoveSpeedBonus(totalMoveSpeedPercent);
            }
        }

        public int GetTotalKeysSpent()
        {
            int total = 0;
            foreach (var set in _characterUnlockedNodes.Values)
            {
                foreach (var nodeId in set)
                {
                    if (_nodeDatabase.TryGetValue(nodeId, out SkillNodeDef def))
                        total += def.keyCost;
                }
            }
            return total;
        }

        public int GetTotalKeysRequired()
        {
            int total = 0;
            foreach (var def in _nodeDatabase.Values)
            {
                total += def.keyCost;
            }
            return total;
        }

        public void SetKeyCount(int keys, string charId = null)
        {
            _sharedKeyCount = Mathf.Max(0, keys);
            OnKeyCountChanged?.Invoke(_sharedKeyCount);
        }

        public Dictionary<string, int> GetAllCharacterKeyCounts()
        {
            var dict = new Dictionary<string, int>();
            dict["shared"] = KeyCount;
            return dict;
        }

        public Dictionary<string, HashSet<SkillNodeId>> GetAllCharacterUnlockedNodes()
        {
            return _characterUnlockedNodes;
        }

        public void LoadDataPerCharacter(Dictionary<string, List<SkillNodeId>> savedNodes, Dictionary<string, int> savedKeys)
        {
            _characterUnlockedNodes.Clear();
            if (savedNodes != null)
            {
                foreach (var kvp in savedNodes)
                {
                    _characterUnlockedNodes[kvp.Key] = new HashSet<SkillNodeId>(kvp.Value);
                }
            }

            if (savedKeys != null && savedKeys.Count > 0)
            {
                foreach (var kvp in savedKeys)
                {
                    if (kvp.Value >= 0)
                    {
                        _sharedKeyCount = kvp.Value;
                        break;
                    }
                }
            }

            ApplyAllBonuses();
            OnKeyCountChanged?.Invoke(KeyCount);
            OnNodeUnlocked?.Invoke(SkillNodeId.Ice_T1); // Refresh UI
        }

        public void LoadUnlockedNodes(Dictionary<string, List<SkillNodeId>> savedData, int savedKeyCount)
        {
            _characterUnlockedNodes.Clear();
            if (savedData != null)
            {
                foreach (var kvp in savedData)
                {
                    HashSet<SkillNodeId> set = new HashSet<SkillNodeId>(kvp.Value);
                    _characterUnlockedNodes[kvp.Key] = set;
                }
            }
            SetKeyCount(savedKeyCount);
            ApplyAllBonuses();
            OnNodeUnlocked?.Invoke(SkillNodeId.Ice_T1); // Refresh UI
        }

        public void ResetAllSkillTrees()
        {
            _characterUnlockedNodes.Clear();
            _sharedKeyCount = startingKeys;
            ApplyAllBonuses();
            OnKeyCountChanged?.Invoke(KeyCount);
            OnNodeUnlocked?.Invoke(SkillNodeId.Ice_T1); // Refresh UI
            Debug.Log("[SkillTreeManager] Đã Reset toàn bộ cây kỹ năng và kho key của tất cả nhân vật.");
        }

        /// <summary>
        /// Tẩy tủy (Reset) toàn bộ kỹ năng của nhân vật hiện tại và hoàn trả lại Chìa Khóa vào kho chung.
        /// </summary>
        public void ResetSkillTreeForCurrentCharacter()
        {
            string charId = GetCurrentCharacterId();
            if (!_characterUnlockedNodes.TryGetValue(charId, out var set) || set.Count == 0)
            {
                Debug.Log($"[SkillTreeManager] Nhân vật {charId} chưa học kỹ năng nào để tẩy tủy.");
                return; // Không có gì để reset
            }

            int keysToRefund = 0;
            foreach (var nodeId in set)
            {
                if (_nodeDatabase.TryGetValue(nodeId, out SkillNodeDef def))
                {
                    keysToRefund += def.keyCost;
                }
            }

            // Xóa sạch danh sách đã học của nhân vật này
            set.Clear();

            // Hoàn tiền vào kho chung của party
            AddKeys(keysToRefund);

            // Cập nhật lại chỉ số (về 0)
            ApplyAllBonuses();

            // Mượn Event này để báo cho SkillTreeUI biết cần Refresh lại toàn bộ nút
            OnNodeUnlocked?.Invoke(SkillNodeId.Ice_T1);
            
            // Lưu game
            Game.SaveSystem.GameSaveManager.SaveGame();

            Debug.Log($"[SkillTreeManager] Đã Tẩy Tủy cho {charId}. Hoàn trả {keysToRefund} Chìa Khóa vào kho chung. Tổng key hiện có: {KeyCount}");
        }
    }
}
