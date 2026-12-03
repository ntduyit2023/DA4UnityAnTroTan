using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.CharacterSystem
{
    /// <summary>
    /// CharacterSelectionPanel — Bảng UI chọn nhân vật khi tương tác với NPC.
    /// Hiển thị 3 card nhân vật, cho phép chọn và xác nhận.
    ///
    /// GẮN VÀO: GameObject "CharacterSelectionPanel" trong Canvas (ẩn mặc định).
    /// </summary>
    public class CharacterSelectionPanel : MonoBehaviour
    {
        [Header("=== TITLE ===")]
        [Tooltip("Text tiêu đề panel (vd: 'CHỌN NHÂN VẬT')")]
        public TextMeshProUGUI titleText;

        [Header("=== CHARACTER CARDS ===")]
        [Tooltip("Kéo 3 CharacterCardUI vào đây theo thứ tự: Archer, Swordsman, Enchantress")]
        public List<CharacterCardUI> characterCards = new List<CharacterCardUI>();

        [Header("=== BUTTONS ===")]
        public Button confirmButton;
        public Button cancelButton;

        [Tooltip("Text trên nút xác nhận")]
        public TextMeshProUGUI confirmButtonText;

        // ─── Runtime ──────────────────────────────────────────────────────
        private string selectedCharacterId = "";
        private int    selectedCardIndex   = -1;

        // ─────────────────────────────────────────────────────────────────
        void Awake()
        {
            // Gán sự kiện nút
            if (confirmButton != null)
                confirmButton.onClick.AddListener(OnConfirmClicked);
            if (cancelButton != null)
                cancelButton.onClick.AddListener(OnCancelClicked);
        }

        // ─────────────────────────────────────────────────────────────────

        /// <summary>
        /// Mở panel — được gọi từ NPCCharacterSwitch khi người chơi nhấn E.
        /// </summary>
        public void Open()
        {
            RefreshCards();
            gameObject.SetActive(true);

            // Dừng game time khi mở panel (tùy chọn)
            // Time.timeScale = 0f;

            // Mặc định không có card nào được chọn
            selectedCharacterId = "";
            selectedCardIndex   = -1;
            if (confirmButton != null)
                confirmButton.interactable = false;
        }

        /// <summary>Đóng panel — không thực hiện switch.</summary>
        public void Close()
        {
            gameObject.SetActive(false);
            // Time.timeScale = 1f;
        }

        // ─────────────────────────────────────────────────────────────────

        /// <summary>Cập nhật nội dung tất cả các card từ CharacterManager.</summary>
        private void RefreshCards()
        {
            if (CharacterManager.Instance == null) return;

            var slots = CharacterManager.Instance.GetAllSlots();
            string activeId = CharacterManager.Instance.ActiveSlot?.data?.characterId ?? "";

            // Đồng bộ HP/Mana hiện tại vào RuntimeState trước khi hiển thị
            // (nhân vật đang active chưa được lưu vào RuntimeState)
            var activeSlot = CharacterManager.Instance.ActiveSlot;
            if (activeSlot?.health != null && activeSlot.runtimeState != null)
            {
                activeSlot.runtimeState.currentHealth = activeSlot.health.CurrentHealth;
                activeSlot.runtimeState.currentMana   = activeSlot.health.CurrentMana;
            }

            for (int i = 0; i < characterCards.Count && i < slots.Count; i++)
            {
                bool isActive = slots[i].data?.characterId == activeId;
                characterCards[i].Setup(slots[i], isActive);

                // Gán sự kiện click card
                int capturedIndex = i; // Capture biến loop
                var button = characterCards[i].GetComponent<Button>();
                if (button != null)
                {
                    button.onClick.RemoveAllListeners();
                    button.onClick.AddListener(() => OnCardClicked(capturedIndex));
                }
            }
        }

        private void OnCardClicked(int cardIndex)
        {
            if (cardIndex < 0 || cardIndex >= characterCards.Count) return;

            CharacterCardUI card = characterCards[cardIndex];

            // Kiểm tra có thể chọn không
            if (!card.IsSelectable())
            {
                Debug.Log("[CharacterSelectionPanel] Nhân vật này không thể chọn (bị khóa hoặc đã chết).");
                return;
            }

            // Bỏ chọn card cũ
            if (selectedCardIndex >= 0 && selectedCardIndex < characterCards.Count)
                characterCards[selectedCardIndex].SetSelected(false);

            // Chọn card mới
            selectedCardIndex   = cardIndex;
            selectedCharacterId = card.GetCharacterId();
            card.SetSelected(true);

            // Bật nút xác nhận
            if (confirmButton != null)
            {
                confirmButton.interactable = true;
            }
        }

        private void OnConfirmClicked()
        {
            if (string.IsNullOrEmpty(selectedCharacterId)) return;

            // Thực hiện switch nhân vật
            CharacterManager.Instance?.SwitchCharacter(selectedCharacterId);
            Game.SaveSystem.GameSaveManager.SaveGame();

            Close();
        }

        private void OnCancelClicked()
        {
            Close();
        }
    }
}
