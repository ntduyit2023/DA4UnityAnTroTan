using UnityEngine;
using Nhan; // namespace của PlayerController, PlayerCombat, PlayerHealth

namespace Game.CharacterSystem
{
    /// <summary>
    /// Gộp CharacterData + CharacterRuntimeState + tham chiếu tới các Component
    /// thực tế trên GameObject nhân vật trong Scene.
    /// CharacterManager giữ một List<CharacterSlot> cho cả 3 nhân vật.
    /// </summary>
    [System.Serializable]
    public class CharacterSlot
    {
        // ─── Dữ liệu tĩnh ─────────────────────────────────────────────────
        [Tooltip("Kéo CharacterData ScriptableObject vào đây")]
        public CharacterData data;

        // ─── GameObject thực trong Scene ───────────────────────────────────
        [Tooltip("Kéo GameObject nhân vật (Archer/Swordsman/Enchantress) trong Scene vào đây")]
        public GameObject characterGameObject;

        // ─── Component references — tự tìm khi Init() ─────────────────────
        [HideInInspector] public PlayerController controller;
        [HideInInspector] public PlayerCombat      combat;
        [HideInInspector] public PlayerHealth      health;
        [HideInInspector] public Animator          animator;

        // ─── Trạng thái runtime (giữ nguyên khi không active) ─────────────
        [HideInInspector] public CharacterRuntimeState runtimeState;

        /// <summary>
        /// Gọi một lần khi CharacterManager khởi động để cache component references
        /// và khởi tạo RuntimeState ban đầu.
        /// </summary>
        public void Init()
        {
            if (characterGameObject == null)
            {
                Debug.LogError($"[CharacterSlot] characterGameObject chưa được gán cho {data?.characterId}!");
                return;
            }

            // Tự tìm các component cần thiết
            controller = characterGameObject.GetComponent<PlayerController>();
            combat     = characterGameObject.GetComponent<PlayerCombat>();
            health     = characterGameObject.GetComponent<PlayerHealth>();
            animator   = characterGameObject.GetComponent<Animator>();

            // Khởi tạo trạng thái ban đầu từ CharacterData
            runtimeState = new CharacterRuntimeState(data);

            // Đồng bộ maxHealth/maxMana từ CharacterData vào PlayerHealth
            if (health != null)
            {
                int baseHp = (data != null && data.maxHealth > 0) ? data.maxHealth : 100;
                health.SetBaseMaxHealth(baseHp);
                if (health.CurrentHealth <= 0)
                    health.SetHealth(health.maxHealth);
            }

            if (controller != null)
                controller.moveSpeed = (data != null && data.moveSpeed > 0) ? data.moveSpeed : 8f;
        }

        /// <summary>Tên nhận dạng cho debug log.</summary>
        public string Name => data != null ? data.displayName : "Unknown";

        /// <summary>Transform của nhân vật — dùng cho Camera và EnemyAI.</summary>
        public Transform Transform => characterGameObject != null ? characterGameObject.transform : null;

        /// <summary>Nhân vật còn sống không?</summary>
        public bool IsAlive => runtimeState != null && !runtimeState.isDead;
    }
}
