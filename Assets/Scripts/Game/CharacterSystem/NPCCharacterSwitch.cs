using UnityEngine;
using TMPro;

namespace Game.CharacterSystem
{
    /// <summary>
    /// NPCCharacterSwitch — Gắn vào GameObject NPC trong Scene (ví dụ: NPC Smith).
    /// Khi nhân vật active bước vào vùng Trigger Collider 2D, hiện prompt "Nhấn E để tương tác".
    /// Khi nhấn E, mở NPCInteractionPanel (UI_Interaction).
    /// </summary>
    public class NPCCharacterSwitch : MonoBehaviour
    {
        [Header("=== REFERENCES ===")]
        [Tooltip("Kéo NPCInteractionPanel (đang ẩn trong Canvas) vào đây")]
        public NPCInteractionPanel interactionPanel;

        [Tooltip("Kéo CharacterSelectionPanel (đang ẩn trong Canvas) vào đây để truyền cho bảng tương tác")]
        public CharacterSelectionPanel selectionPanel;

        [Header("=== NPC CONFIGURATION ===")]
        [Tooltip("Ảnh đại diện chân dung của NPC hiển thị trên khung đối thoại")]
        public Sprite npcAvatar;
        [Tooltip("Tên của NPC hiển thị trên ô tên gỗ")]
        public string npcName = "Dân làng";
        [Tooltip("Lời đối thoại/Mô tả hiển thị ở ô giữa")]
        [TextArea(3, 5)]
        public string npcDialogue = "Chào cậu, tôi là dân làng ở đây. Tôi có thể giúp gì cho cậu?";

        [Header("=== INTERACTION PROMPT UI ===")]
        [Tooltip("GameObject chứa UI 'Nhấn E để tương tác' — ẩn mặc định")]
        public GameObject interactionPromptGO;

        [Tooltip("(Tuỳ chọn) Text của prompt — tự điền nếu muốn thay đổi nội dung")]
        public TextMeshProUGUI promptText;

        [Header("=== SETTINGS ===")]
        [Tooltip("Phím tương tác với NPC")]
        public KeyCode interactKey = KeyCode.E;

        [Tooltip("Nội dung hiển thị trong prompt")]
        public string promptMessage = "Nhấn E để tương tác";

        // ─── Runtime ──────────────────────────────────────────────────────
        private bool playerInRange = false;
        private int collidersInRange = 0;

        void Start()
        {
            // Ẩn prompt khi bắt đầu
            SetPromptVisible(false);

            // Bỏ cơ chế đổi tướng qua NPC, chuyển sang dùng phím 1-2-3 ở Sảnh
            this.enabled = false;
        }

        void Update()
        {
            // Chỉ lắng nghe phím khi player trong vùng trigger
            if (playerInRange && Input.GetKeyDown(interactKey))
            {
                OpenInteractionPanel();
            }
        }

        // ─── Trigger Callbacks ────────────────────────────────────────────

        void OnTriggerEnter2D(Collider2D other)
        {
            // Chỉ phản ứng với nhân vật đang active
            if (!IsActiveCharacter(other.gameObject)) return;

            collidersInRange++;
            playerInRange = true;
            SetPromptVisible(true);
        }

        void OnTriggerExit2D(Collider2D other)
        {
            if (!IsActiveCharacter(other.gameObject)) return;

            collidersInRange--;
            if (collidersInRange <= 0)
            {
                collidersInRange = 0;
                playerInRange = false;
                SetPromptVisible(false);

                // Tự động đóng bảng tương tác khi đi quá xa
                if (interactionPanel != null)
                    interactionPanel.Close();
            }
        }

        // ─── Helpers ──────────────────────────────────────────────────────

        private void OpenInteractionPanel()
        {
            if (interactionPanel == null)
            {
                interactionPanel = UnityEngine.Object.FindFirstObjectByType<NPCInteractionPanel>(FindObjectsInactive.Include);
            }
            if (selectionPanel == null)
            {
                selectionPanel = UnityEngine.Object.FindFirstObjectByType<CharacterSelectionPanel>(FindObjectsInactive.Include);
            }

            if (interactionPanel == null)
            {
                Debug.LogWarning("[NPCCharacterSwitch] Chưa gán NPCInteractionPanel!");
                return;
            }

            SetPromptVisible(false);
            interactionPanel.Open(npcAvatar, npcName, npcDialogue, selectionPanel);
        }

        private void SetPromptVisible(bool visible)
        {
            if (interactionPromptGO != null)
                interactionPromptGO.SetActive(visible);
        }

        /// <summary>
        /// Kiểm tra GameObject có phải nhân vật đang active không.
        /// So sánh với ActiveCharacterTransform của CharacterManager.
        /// </summary>
        private bool IsActiveCharacter(GameObject go)
        {
            if (go == null) return false;
            if (go.CompareTag("Player")) return true;

            if (CharacterManager.Instance != null)
            {
                Transform activeTransform = CharacterManager.Instance.ActiveCharacterTransform;
                if (activeTransform != null)
                {
                    return go.transform == activeTransform ||
                           go.transform.IsChildOf(activeTransform) ||
                           activeTransform.IsChildOf(go.transform);
                }
            }
            return false;
        }
    }
}
