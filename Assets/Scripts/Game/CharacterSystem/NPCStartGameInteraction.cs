using UnityEngine;
using TMPro;

namespace Game.CharacterSystem
{
    /// <summary>
    /// NPCStartGameInteraction — Gắn vào GameObject NPC Citizen4 (hoặc NPC cổng game tại sảnh SANH).
    /// Khi nhân vật lại gần và nhấn phím E, mở bảng UI_StartGamePanel với các lựa chọn:
    ///   - Chơi mới
    ///   - Chơi tiếp
    ///   - Thoát
    /// </summary>
    [AddComponentMenu("Game/NPC Start Game Interaction")]
    public class NPCStartGameInteraction : MonoBehaviour
    {
        [Header("=== REFERENCES ===")]
        [Tooltip("Kéo bảng UI_StartGamePanel (ẩn trong Canvas) vào đây")]
        public UI_StartGamePanel startGamePanel;

        [Header("=== NPC CONFIGURATION ===")]
        public Sprite npcAvatar;
        public string npcName = "Người Giữ Cổng";
        [TextArea(3, 5)]
        public string npcDialogue = "Cánh cổng phía trước không có chỗ cho kẻ yếu đuối đâu.\nHãy sống sót trở về!";

        [Header("=== INTERACTION PROMPT UI ===")]
        public GameObject interactionPromptGO;
        public TextMeshProUGUI promptText;

        [Header("=== SETTINGS ===")]
        public KeyCode interactKey = KeyCode.E;
        public string promptMessage = "[E] Tương tác";

        private bool playerInRange = false;

        void Start()
        {
            // Tự động tìm PromptBG trong hierarchy nếu chưa gán thủ công
            if (interactionPromptGO == null)
            {
                Transform promptT = transform.Find("Canvas/PromptBG")
                                 ?? transform.Find("Canvas_Prompt/PromptBG")
                                 ?? transform.Find("PromptBG");
                if (promptT == null)
                {
                    var canvas = GetComponentInChildren<Canvas>(true);
                    if (canvas != null)
                    {
                        var bg = canvas.transform.Find("PromptBG");
                        if (bg != null) promptT = bg;
                    }
                }
                if (promptT != null)
                    interactionPromptGO = promptT.gameObject;
            }

            if (promptText == null && interactionPromptGO != null)
            {
                promptText = interactionPromptGO.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            SetPromptVisible(false);
            if (promptText != null)
                promptText.text = promptMessage;
        }

        void Update()
        {
            // Kiểm tra khoảng cách thực tế đến nhân vật active (Fail-safe giống Smith)
            CheckDistanceToPlayer();

            if (playerInRange && !Nhan.ReviveStonePickup.BlocksInput && Input.GetKeyDown(interactKey))
            {
                OpenStartGamePanel();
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

                if (!inDist && startGamePanel != null && startGamePanel.gameObject.activeSelf)
                {
                    startGamePanel.Close();
                }
            }
        }

        private void OpenStartGamePanel()
        {
            SetPromptVisible(false);
            if (startGamePanel != null)
            {
                startGamePanel.Open(npcAvatar, npcName, npcDialogue);
            }
            else
            {
                Debug.LogWarning("[NPCStartGameInteraction] Chưa gán UI_StartGamePanel!");
            }
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (IsActiveCharacter(other.gameObject))
            {
                playerInRange = true;
                SetPromptVisible(true);
            }
        }

        void OnTriggerExit2D(Collider2D other)
        {
            if (IsActiveCharacter(other.gameObject))
            {
                playerInRange = false;
                SetPromptVisible(false);

                if (startGamePanel != null && startGamePanel.gameObject.activeSelf)
                {
                    startGamePanel.Close();
                }
            }
        }

        private bool IsActiveCharacter(GameObject go)
        {
            if (CharacterManager.Instance != null && CharacterManager.Instance.ActiveSlot != null)
            {
                var activeGo = CharacterManager.Instance.ActiveCharacterTransform?.gameObject;
                if (activeGo != null && (go == activeGo || go.transform.IsChildOf(activeGo.transform)))
                    return true;
            }
            if (go.CompareTag("Player")) return true;
            return false;
        }

        private void SetPromptVisible(bool visible)
        {
            if (interactionPromptGO != null)
                interactionPromptGO.SetActive(visible);
        }
    }
}
