using UnityEngine;
using TMPro;
using Game.InventorySystem;

namespace Game.CharacterSystem
{
    /// <summary>
    /// NPCUpgradeInteraction — Gắn vào GameObject NPC Smith (Thợ Rèn).
    /// Khi nhân vật active bước vào vùng trigger và bấm E, mở bảng Ghép / Nâng cấp trang bị (ItemUpgradeUI).
    /// </summary>
    [AddComponentMenu("Game/NPC Upgrade Interaction")]
    public class NPCUpgradeInteraction : MonoBehaviour
    {
        [Header("=== NPC CONFIGURATION ===")]
        [Tooltip("Tên của Thợ Rèn")]
        public string npcName = "Thợ rèn";

        [Header("=== INTERACTION PROMPT UI ===")]
        [Tooltip("GameObject chứa UI 'Nhấn E để nâng cấp' (ví dụ PromptBG)")]
        public GameObject interactionPromptGO;

        [Tooltip("(Tuỳ chọn) Text prompt")]
        public TextMeshProUGUI promptText;

        [Header("=== SETTINGS ===")]
        [Tooltip("Phím tương tác")]
        public KeyCode interactKey = KeyCode.E;

        [Tooltip("Nội dung hiển thị")]
        public string promptMessage = "Nhấn E để Nâng Cấp";

        // ─── Runtime ──────────────────────────────────────────────────────
        private bool playerInRange = false;
        private int collidersInRange = 0;

        void Start()
        {
            SetPromptVisible(false);
            if (promptText != null)
                promptText.text = promptMessage;
        }

        void Update()
        {
            // Kiểm tra khoảng cách thực tế đến nhân vật active (Fail-safe)
            CheckDistanceToPlayer();

            if (playerInRange && !Nhan.ReviveStonePickup.BlocksInput && Input.GetKeyDown(interactKey))
            {
                OpenUpgradeUI();
            }
        }

        private void CheckDistanceToPlayer()
        {
            if (CharacterManager.Instance == null) return;
            Transform activeTransform = CharacterManager.Instance.ActiveCharacterTransform;
            if (activeTransform == null) return;

            float dist = Vector2.Distance(transform.position, activeTransform.position);
            bool inDist = dist <= 2.5f;

            if (inDist != playerInRange)
            {
                playerInRange = inDist;
                SetPromptVisible(inDist);

                if (!inDist && ItemUpgradeUI.Instance != null)
                    ItemUpgradeUI.Instance.ClosePanel();
            }
        }

        void OnTriggerEnter2D(Collider2D other)
        {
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

                if (ItemUpgradeUI.Instance != null)
                    ItemUpgradeUI.Instance.ClosePanel();
            }
        }

        private void OpenUpgradeUI()
        {
            Debug.Log("[NPCUpgradeInteraction] Đã nhấn phím E gần Smith!");
            SetPromptVisible(false);

            ItemUpgradeUI ui = ItemUpgradeUI.Instance;
            if (ui == null)
            {
                ui = Object.FindAnyObjectByType<ItemUpgradeUI>(FindObjectsInactive.Include);
            }

            if (ui != null)
            {
                ui.gameObject.SetActive(true);
                ui.OpenPanel();
            }
            else
            {
                Debug.LogWarning("[NPCUpgradeInteraction] Chưa tìm thấy ItemUpgradeUI trong Scene! Đảm bảo script ItemUpgradeUI đã được gắn vào UpgradePanel.");
            }
        }

        private void SetPromptVisible(bool visible)
        {
            if (interactionPromptGO != null)
                interactionPromptGO.SetActive(visible);
        }

        private bool IsActiveCharacter(GameObject go)
        {
            if (CharacterManager.Instance == null) return false;
            Transform activeTransform = CharacterManager.Instance.ActiveCharacterTransform;
            if (activeTransform == null) return false;

            return go.transform == activeTransform ||
                   go.transform.IsChildOf(activeTransform) ||
                   activeTransform.IsChildOf(go.transform);
        }
    }
}
