using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.CharacterSystem
{
    /// <summary>
    /// NPCInteractionPanel — Bảng UI đối thoại/tương tác với NPC (UI_Interaction).
    /// Hiển thị avatar, tên, mô tả, nút đổi nhân vật và nút rời khỏi.
    ///
    /// GẮN VÀO: GameObject "NPCInteractionPanel" trong Canvas (ẩn mặc định).
    /// </summary>
    public class NPCInteractionPanel : MonoBehaviour
    {
        [Header("=== UI ELEMENTS ===")]
        [Tooltip("Ảnh đại diện chân dung của NPC (ô vuông bên trái)")]
        public Image avatarImage;
        [Tooltip("Text tên NPC (ô chữ nhật gỗ nhỏ ghi tên)")]
        public TextMeshProUGUI nameText;
        [Tooltip("Text đối thoại/mô tả của NPC (ô giữa)")]
        public TextMeshProUGUI dialogueText;

        [Header("=== BUTTONS ===")]
        [Tooltip("Nút đổi nhân vật (nút có biểu tượng hai thanh kiếm bắt chéo)")]
        public Button switchCharacterButton;
        [Tooltip("Nút rời khỏi (nút có biểu tượng cánh cửa đi ra)")]
        public Button leaveButton;

        // ─── Private / References ─────────────────────────────────────────
        private CharacterSelectionPanel _selectionPanel;

        void Awake()
        {
            if (switchCharacterButton != null)
            {
                switchCharacterButton.gameObject.SetActive(false);
            }
            if (leaveButton != null)
                leaveButton.onClick.AddListener(Close);
        }

        /// <summary>Mở bảng tương tác với thông tin NPC tương ứng.</summary>
        public void Open(Sprite npcAvatar, string npcName, string npcDialogue, CharacterSelectionPanel charSelectionPanel)
        {
            _selectionPanel = charSelectionPanel;

            if (avatarImage != null && npcAvatar != null)
                avatarImage.sprite = npcAvatar;
            
            if (nameText != null)
                nameText.text = npcName;

            if (dialogueText != null)
                dialogueText.text = npcDialogue;

            gameObject.SetActive(true);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void OnSwitchCharacterClicked()
        {
            Close();
            if (_selectionPanel != null)
            {
                _selectionPanel.Open();
            }
            else
            {
                Debug.LogWarning("[NPCInteractionPanel] Chưa gán CharacterSelectionPanel!");
            }
        }
    }
}
