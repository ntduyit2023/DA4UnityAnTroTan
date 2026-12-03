using System;
using System.Collections.Generic;
using UnityEngine;
using Nhan;

namespace Game.CharacterSystem
{
    /// <summary>
    /// CharacterManager — Singleton trung tâm quản lý toàn bộ hệ thống nhân vật.
    /// 
    /// TRÁCH NHIỆM:
    ///   1. Lưu danh sách 3 nhân vật (CharacterSlot)
    ///   2. Biết nhân vật nào đang Active
    ///   3. Thực hiện chuyển nhân vật (SwitchCharacter)
    ///   4. Lưu & khôi phục trạng thái (HP, Mana, Cooldown) khi switch
    ///   5. Bắn event OnCharacterSwitched để Camera, HUD, Enemy tự cập nhật
    ///
    /// GẮN VÀO: GameObject trống tên "CharacterManager" trong Scene.
    /// </summary>
    public class CharacterManager : MonoBehaviour
    {
        // ─── SINGLETON ────────────────────────────────────────────────────
        public static CharacterManager Instance { get; private set; }

        // ─── EVENT: bắn sau mỗi lần chuyển nhân vật ───────────────────────
        /// <summary>
        /// Bắn khi chuyển nhân vật thành công.
        /// Tham số: CharacterSlot mới (chứa Data, RuntimeState, Component refs)
        /// </summary>
        public static event Action<CharacterSlot> OnCharacterSwitched;

        // ─── INSPECTOR FIELDS ─────────────────────────────────────────────
        [Header("=== DANH SÁCH NHÂN VẬT ===")]
        [Tooltip("Kéo 3 CharacterSlot vào đây. Mỗi slot cần: CharacterData + GameObject trong Scene")]
        public List<CharacterSlot> characterSlots = new List<CharacterSlot>();

        [Header("=== NHÂN VẬT MẶC ĐỊNH ===")]
        [Tooltip("Index của nhân vật được chọn khi bắt đầu game (0 = Archer, 1 = Swordsman, 2 = Enchantress)")]
        [Range(0, 2)]
        public int defaultActiveIndex = 0;

        // ─── RUNTIME & PERSISTENT STATIC STATE ─────────────────────────────
        public static string SelectedCharacterId = null;
        public static int SelectedCharacterIndex = -1;

        private int activeIndex = -1;
        private int queuedHero = -1;
        private float nextCombatSwitchTime;
        public int ActiveIndex => activeIndex;

        /// <summary>Slot của nhân vật đang được điều khiển.</summary>
        public CharacterSlot ActiveSlot => (activeIndex >= 0 && activeIndex < characterSlots.Count)
                                            ? characterSlots[activeIndex] : null;

        /// <summary>Transform nhân vật active — dùng cho Camera và EnemyAI.</summary>
        public Transform ActiveCharacterTransform => ActiveSlot?.Transform;

        // ─────────────────────────────────────────────────────────────────
        #region Unity Lifecycle

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            // Khởi tạo tất cả các slot
            foreach (var slot in characterSlots)
                slot.Init();

            int targetIndex = defaultActiveIndex;
            if (SelectedCharacterIndex >= 0 && SelectedCharacterIndex < characterSlots.Count)
            {
                targetIndex = SelectedCharacterIndex;
            }
            else if (!string.IsNullOrEmpty(SelectedCharacterId))
            {
                int idx = FindIndexById(SelectedCharacterId);
                if (idx >= 0) targetIndex = idx;
            }
            else
            {
                // Nếu chưa có trong RAM nhưng có file save, đọc nhanh activeCharacterId từ file save
                try
                {
                    if (System.IO.File.Exists(Game.SaveSystem.GameSaveManager.SavePath))
                    {
                        string json = System.IO.File.ReadAllText(Game.SaveSystem.GameSaveManager.SavePath);
                        var tempPayload = JsonUtility.FromJson<Game.SaveSystem.FullGameSavePayload>(json);
                        if (tempPayload != null && !string.IsNullOrEmpty(tempPayload.activeCharacterId))
                        {
                            int idx = FindIndexById(tempPayload.activeCharacterId);
                            if (idx >= 0)
                            {
                                targetIndex = idx;
                                SelectedCharacterId = tempPayload.activeCharacterId;
                                SelectedCharacterIndex = idx;
                            }
                        }
                    }
                }
                catch { }
            }

            // Tắt input và ẩn tất cả các nhân vật không active ban đầu
            for (int i = 0; i < characterSlots.Count; i++)
            {
                SetCharacterInputEnabled(characterSlots[i], false);
                if (i != targetIndex)
                {
                    if (characterSlots[i].characterGameObject != null)
                        characterSlots[i].characterGameObject.SetActive(false);
                }
            }

            // Kích hoạt nhân vật được chọn
            activeIndex = targetIndex;
            SelectedCharacterIndex = activeIndex;
            if (ActiveSlot != null && ActiveSlot.data != null)
            {
                SelectedCharacterId = ActiveSlot.data.characterId;
            }
            ActivateSlot(ActiveSlot, isFirstActivation: true);

            // Bắn event khởi tạo ban đầu để các hệ thống UI/Camera liên kết đúng nhân vật active
            OnCharacterSwitched?.Invoke(ActiveSlot);
        }

        private void Update()
        {
            if (Time.timeScale == 0f || ActiveSlot?.health == null || ActiveSlot.health.isDead)
            {
                queuedHero = -1;
                return;
            }

            var scene = gameObject.scene.path;
            bool inCombat = scene == "Assets/Scenes/Nhan/MAP.unity" || scene == "Assets/Map2/Map2.unity";
            if (!inCombat && scene != "Assets/Scenes/Nhan/SANH.unity") return;

            var selection = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
            if (selection && selection.TryGetComponent<TMPro.TMP_InputField>(out var input) && input.isFocused)
            {
                queuedHero = -1;
                return;
            }

            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
                QueueSwitch("Archer");
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
                QueueSwitch("Swordsman");
            else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
                QueueSwitch("Enchantress");

            ProcessQueuedSwitch(inCombat);
        }

        private void QueueSwitch(string characterId)
        {
            int index = FindIndexById(characterId);
            queuedHero = index == activeIndex ? -1 : index;
        }

        private void ProcessQueuedSwitch(bool inCombat)
        {
            if (queuedHero < 0) return;
            if (inCombat && (Time.time < nextCombatSwitchTime ||
                (ActiveSlot.combat && ActiveSlot.combat.IsSkillReleasePending))) return;

            int index = queuedHero;
            queuedHero = -1;
            int previous = activeIndex;
            SwitchCharacter(index);
            if (inCombat && activeIndex != previous)
                nextCombatSwitchTime = Time.time + .35f;
        }

        #endregion

        // ─────────────────────────────────────────────────────────────────
        #region Public API

        /// <summary>
        /// Chuyển sang nhân vật theo characterId (ví dụ: "Archer", "Swordsman").
        /// Được gọi từ NPCCharacterSwitch sau khi người chơi chọn trong UI.
        /// </summary>
        public void SwitchCharacter(string characterId)
        {
            int newIndex = FindIndexById(characterId);
            if (newIndex < 0)
            {
                Debug.LogWarning($"[CharacterManager] Không tìm thấy nhân vật ID: {characterId}");
                return;
            }
            SwitchCharacter(newIndex);
        }

        /// <summary>Chuyển sang nhân vật theo characterId (ví dụ: Archer, Swordsman, Enchantress).</summary>
        public void SwitchCharacterById(string characterId)
        {
            int idx = FindIndexById(characterId);
            if (idx >= 0)
                SwitchCharacter(idx);
        }

        internal bool TryContinueAfterDefeat(PlayerHealth defeated, Vector3? handoffPosition)
        {
            if (gameObject.scene != defeated.gameObject.scene)
                return false;

            var defeatedSlot = characterSlots.Find(slot => slot?.health == defeated);
            if (defeatedSlot == null)
                return false;

            SaveRuntimeState(defeatedSlot);
            if (defeatedSlot != ActiveSlot)
                return true;

            queuedHero = -1;
            nextCombatSwitchTime = 0f;

            // Theo thứ tự đội hình, bắt đầu từ nhân vật tiếp theo.
            for (int offset = 1; offset < characterSlots.Count; offset++)
            {
                int index = (activeIndex + offset) % characterSlots.Count;
                var slot = characterSlots[index];
                if (!CanControl(slot))
                    continue;

                SwitchCharacter(index, handoffPosition);
                return true;
            }

            return false;
        }

        internal static bool CanRevivePartyMember(CharacterSlot slot)
        {
            return slot?.runtimeState != null && slot.runtimeState.isDead && slot.health &&
                   slot.health.isDead && slot.characterGameObject && slot.data && slot.data.isUnlocked;
        }

        internal bool TryRevivePartyMember(PlayerHealth collector, CharacterSlot target, float healthFraction,
            float manaFraction)
        {
            if (!collector || ActiveSlot?.health != collector || collector.isDead || collector.CurrentHealth <= 0 ||
                !characterSlots.Contains(target) || !CanRevivePartyMember(target) ||
                !target.health.TryRevive(healthFraction, manaFraction))
                return false;

            SaveRuntimeState(target);
            return true;
        }

        private static bool CanControl(CharacterSlot slot)
        {
            return slot != null && slot.characterGameObject && slot.health &&
                   slot.IsAlive && !slot.health.isDead && slot.runtimeState.currentHealth > 0 &&
                   (slot.data == null || slot.data.isUnlocked);
        }

        /// <summary>Chuyển sang nhân vật theo index trong danh sách.</summary>
        public void SwitchCharacter(int newIndex) => SwitchCharacter(newIndex, null);

        private void SwitchCharacter(int newIndex, Vector3? handoffPosition)
        {
            if (newIndex == activeIndex)
            {
                Debug.Log($"[CharacterManager] Đang dùng nhân vật này rồi.");
                return;
            }

            if (newIndex < 0 || newIndex >= characterSlots.Count)
            {
                Debug.LogWarning($"[CharacterManager] Index {newIndex} không hợp lệ.");
                return;
            }

            CharacterSlot oldSlot = ActiveSlot;
            CharacterSlot newSlot = characterSlots[newIndex];

            if (!CanControl(newSlot))
            {
                Debug.LogWarning($"[CharacterManager] Không thể điều khiển {newSlot?.Name}.");
                return;
            }

            // 1. LƯU trạng thái và vị trí nhân vật CŨ
            Vector3 lastPosition = Vector3.zero;
            Quaternion lastRotation = Quaternion.identity;
            Transform oldTransform = oldSlot?.Transform;
            var oldBody = oldSlot?.characterGameObject ? oldSlot.characterGameObject.GetComponent<Rigidbody2D>() : null;
            Vector2 momentum = oldBody ? oldBody.linearVelocity : Vector2.zero;
            float facing = oldTransform ? Mathf.Sign(oldTransform.localScale.x) : 1f;
            if (oldSlot != null)
            {
                SaveRuntimeState(oldSlot);
                if (oldSlot.Transform != null)
                {
                    lastPosition = oldSlot.Transform.position;
                    lastRotation = oldSlot.Transform.rotation;
                }
            }

            // 2. TẮT input và ẨN nhân vật cũ đi
            if (oldSlot != null)
            {
                SetCharacterInputEnabled(oldSlot, false);
                if (oldSlot.characterGameObject != null)
                    oldSlot.characterGameObject.SetActive(false);
            }

            // 3. CẬP NHẬT index active & static selection
            activeIndex = newIndex;
            SelectedCharacterIndex = newIndex;
            if (newSlot.data != null && !string.IsNullOrEmpty(newSlot.data.characterId))
            {
                SelectedCharacterId = newSlot.data.characterId;
            }

            // 4. Dịch chuyển nhân vật mới sang vị trí cũ
            if (newSlot.Transform != null && oldTransform != null)
            {
                newSlot.Transform.position = handoffPosition ?? lastPosition;
                newSlot.Transform.rotation = lastRotation;
                Vector3 scale = newSlot.Transform.localScale;
                scale.x = Mathf.Abs(scale.x) * facing;
                newSlot.Transform.localScale = scale;
            }

            // 5. BẬT input, kích hoạt & KHÔI PHỤC trạng thái nhân vật mới
            ActivateSlot(newSlot, isFirstActivation: false);
            if (newSlot.controller) newSlot.controller.InheritMovementFrom(oldSlot?.controller);
            if (oldBody && newSlot.characterGameObject.TryGetComponent<Rigidbody2D>(out var newBody))
                newBody.linearVelocity = momentum;

            // PHÁT ÂM THANH TIẾNG GIÓ VÚT HOÁN ĐỔI NHÂN VẬT
            Game.Audio.GameSFX.PlayCharacterSwap();

            Debug.Log($"[CharacterManager] Đã chuyển sang: {newSlot.Name}");

            // 6. BẮN EVENT → Camera, HUD, SkillUI, Enemy tự cập nhật
            OnCharacterSwitched?.Invoke(newSlot);

            // 7. LƯU NGAY NHÂN VẬT ACTIVE MỚI VÀO FILE SAVE
            if (gameObject.scene.name == "SANH")
                Game.SaveSystem.GameSaveManager.SaveGame();
        }

        /// <summary>Lấy slot theo characterId. Trả null nếu không tìm thấy.</summary>
        public CharacterSlot GetSlotById(string characterId)
        {
            int idx = FindIndexById(characterId);
            return idx >= 0 ? characterSlots[idx] : null;
        }

        /// <summary>Lấy danh sách tất cả slot (để CharacterSelectionPanel đọc).</summary>
        public IReadOnlyList<CharacterSlot> GetAllSlots() => characterSlots.AsReadOnly();

        #endregion

        // ─────────────────────────────────────────────────────────────────
        #region Internal Helpers

        /// <summary>
        /// Kích hoạt một slot: khôi phục trạng thái runtime và bật input.
        /// </summary>
        private void ActivateSlot(CharacterSlot slot, bool isFirstActivation)
        {
            if (slot == null) return;

            // Đảm bảo chỉ số trang bị (nếu có) được cập nhật trước khi khôi phục trạng thái
            if (Game.InventorySystem.EquipmentManager.Instance != null)
            {
                Game.InventorySystem.EquipmentManager.Instance.ApplyStats();
            }

            // Khôi phục HP và Cooldown từ RuntimeState (trừ lần đầu tiên)
            if (!isFirstActivation)
                RestoreRuntimeState(slot);

            // Bật input
            SetCharacterInputEnabled(slot, true);

            // Đảm bảo nhân vật vẫn nhìn thấy được (không bị ẩn)
            if (slot.characterGameObject != null)
                slot.characterGameObject.SetActive(true);
        }

        /// <summary>
        /// Tắt/Bật input của nhân vật.
        /// Chỉ disable PlayerController và PlayerCombat — KHÔNG disable Animator hay Health.
        /// </summary>
        private void SetCharacterInputEnabled(CharacterSlot slot, bool enabled)
        {
            if (slot == null) return;

            if (slot.controller != null)
                slot.controller.enabled = enabled;

            if (slot.combat != null)
                slot.combat.enabled = enabled;
        }

        /// <summary>
        /// Lưu trạng thái runtime HIỆN TẠI từ Component vào CharacterRuntimeState.
        /// </summary>
        private void SaveRuntimeState(CharacterSlot slot)
        {
            if (slot == null || slot.runtimeState == null) return;

            // Lưu HP
            if (slot.health != null)
            {
                slot.runtimeState.currentHealth = slot.health.CurrentHealth;
                slot.runtimeState.isDead = slot.health.isDead;
            }

            // Lưu Mana
            if (slot.health != null)
                slot.runtimeState.currentMana = slot.health.CurrentMana;

            // Lưu cooldown kỹ năng và sát thương
            if (slot.combat != null)
            {
                slot.runtimeState.skill1NextAvailableTime = slot.combat.GetNextSkill1Time();
                slot.runtimeState.skill2NextAvailableTime = slot.combat.GetNextSkill2Time();
                slot.runtimeState.currentDamage = slot.combat.attackDamage;
            }
        }

        /// <summary>
        /// Khôi phục trạng thái từ CharacterRuntimeState vào Component.
        /// </summary>
        private void RestoreRuntimeState(CharacterSlot slot)
        {
            if (slot == null || slot.runtimeState == null) return;

            // Khôi phục HP
            if (slot.health != null)
                slot.health.SetHealth(slot.runtimeState.currentHealth);

            // Khôi phục Mana
            if (slot.health != null)
                slot.health.SetMana(slot.runtimeState.currentMana);

            // Khôi phục cooldown và sát thương
            if (slot.combat != null)
            {
                slot.combat.RestoreSkillTimers(
                    slot.runtimeState.skill1NextAvailableTime,
                    slot.runtimeState.skill2NextAvailableTime);
                slot.combat.SetAttackDamage(slot.runtimeState.currentDamage);
            }
        }

        /// <summary>Tìm index slot theo characterId. Trả -1 nếu không tìm thấy.</summary>
        public int FindIndexById(string characterId)
        {
            for (int i = 0; i < characterSlots.Count; i++)
            {
                if (characterSlots[i].data != null &&
                    characterSlots[i].data.characterId == characterId)
                    return i;
            }
            return -1;
        }

        #endregion
    }
}
