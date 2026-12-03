using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Game.SaveSystem;
using Game.InventorySystem;

namespace Game.CharacterSystem
{
    /// <summary>
    /// ====================================================================================
    /// UI_STARTGAMEPANEL — BẢNG TƯƠNG TÁC KHI GẶP NPC CITIZEN4 TẠI SẢNH (SANH)
    /// ====================================================================================
    /// Hiển thị giao diện "TƯƠNG TÁC NPC" với 3 lựa chọn:
    ///   1. Chơi mới (New Game): Xóa save cũ, reset toàn bộ dữ liệu, vào MAP từ vị trí ban đầu.
    ///   2. Chơi tiếp (Continue): Đọc file save, khôi phục vị trí, đồ đạc, Skill Tree, vào MAP.
    ///   3. Thoát (Exit): Đóng bảng UI đối thoại.
    /// ====================================================================================
    /// </summary>
    public class UI_StartGamePanel : MonoBehaviour
    {
        [Header("=== UI ELEMENTS ===")]
        public TextMeshProUGUI titleText;
        public Image avatarImage;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI dialogueText;

        [Header("=== BUTTONS ===")]
        public Button newGameButton;
        public Button continueButton;
        public Button exitButton;

        [Header("=== DATABASE PRELOAD (DÙNG CHO LOAD DỮ LIỆU) ===")]
        public ItemData[] itemDatabase;

        void Awake()
        {
            Game.UI.ObsidianMenuSkin.StyleEntry(gameObject, titleText, avatarImage, nameText, dialogueText,
                newGameButton, continueButton, exitButton);

            if (newGameButton != null)
                newGameButton.onClick.AddListener(() =>
                {
                    Game.Audio.GameSFX.PlayUIButtonClick();
                    OnNewGameClicked();
                });

            if (continueButton != null)
                continueButton.onClick.AddListener(() =>
                {
                    Game.Audio.GameSFX.PlayUIButtonClick();
                    OnContinueClicked();
                });

            if (exitButton != null)
                exitButton.onClick.AddListener(() =>
                {
                    Game.Audio.GameSFX.PlayUIButtonClick();
                    Close();
                });
        }

        public void Open(Sprite npcAvatar, string npcName, string npcDialogue)
        {
            if (avatarImage != null && npcAvatar != null)
                avatarImage.sprite = npcAvatar;

            if (nameText != null && !string.IsNullOrEmpty(npcName))
                nameText.text = npcName;

            string displayDialogue = (!string.IsNullOrEmpty(npcDialogue) && !npcDialogue.Contains("Chào bạn, tôi là người giữ cổng"))
                ? npcDialogue
                : "Cánh cổng phía trước không có chỗ cho kẻ yếu đuối đâu.\nHãy sống sót trở về!";

            if (dialogueText != null)
                dialogueText.text = displayDialogue;

            if (continueButton != null)
            {
                // Làm mờ/tắt nút "Chơi tiếp" nếu chưa có file save
                bool hasSave = GameSaveManager.HasSaveData();
                continueButton.interactable = hasSave;
            }

            gameObject.SetActive(true);

            // Phát âm thanh lời thoại Người Giữ Cổng
            Game.Audio.GameSFX.PlayGatekeeperGreeting();
        }

        public void Close()
        {
            Game.Audio.GameSFX.StopVoice();
            gameObject.SetActive(false);
        }

        private void OnNewGameClicked()
        {
            Game.Audio.GameSFX.StopVoice();
            Close();
            if (GameDHN.Story.AnTroTanStory.TryOpening(OnNewGameClicked)) return;
            Debug.Log("[UI_StartGamePanel] Chọn CHƠI MỚI -> Reset toàn bộ dữ liệu save.");
            if (CharacterManager.Instance != null && CharacterManager.Instance.ActiveSlot != null)
            {
                CharacterManager.SelectedCharacterIndex = CharacterManager.Instance.ActiveIndex;
                CharacterManager.SelectedCharacterId = CharacterManager.Instance.ActiveSlot.data != null
                    ? CharacterManager.Instance.ActiveSlot.data.characterId
                    : null;
            }
            GameSaveManager.ResetNewGame();
            Close();
            SceneManager.LoadScene("MAP");
        }

        private void OnContinueClicked()
        {
            Game.Audio.GameSFX.StopVoice();
            Debug.Log("[UI_StartGamePanel] Chọn CHƠI TIẾP -> Khôi phục dữ liệu từ save.");
            if (GameSaveManager.HasSaveData())
            {
                GameSaveManager.isPendingLoadGame = true;
                Close();
                SceneManager.LoadScene("MAP");
            }
            else
            {
                Debug.LogWarning("[UI_StartGamePanel] Chưa có dữ liệu save. Tự động chuyển sang Chơi Mới.");
                OnNewGameClicked();
            }
        }
    }
}
