using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace Nhan
{
    /// <summary>
    /// Điều khiển 2 panel kết thúc game: Victory và Game Over.
    /// Gắn script này vào GameObject WinEndUI trong Canvas.
    /// </summary>
    public class WinLoseUI : MonoBehaviour
    {
        [Header("=== PANELS ===")]
        public GameObject victoryPanel;   // Kéo VictoryUI vào đây
        public GameObject losePanel;      // Kéo LoseUI vào đây

        [Header("=== VICTORY UI TEXTS ===")]
        public TextMeshProUGUI victoryKillText;   // VictoryUI > KilledCount
        public TextMeshProUGUI victoryTimeText;   // VictoryUI > TimeCount

        [Header("=== LOSE UI TEXTS ===")]
        public TextMeshProUGUI loseKillText;      // LoseUI > KilledCount
        public TextMeshProUGUI loseTimeText;      // LoseUI > TimeCount

        // Audio được xử lý qua Ha.AudioManager.Instance (singleton DontDestroyOnLoad)
        // Xem MenuAudioData.cs để biết các hàm: PlayWinMusic(), PlayLostMusic()

        [Header("=== HUDs CẦN ẨN KHI KẾT THÚC ===")]
        [Tooltip("Kéo GameObject PlayerHUD vào đây")]
        public GameObject playerHUD;    // Kéo PlayerHUD vào đây
        [Tooltip("Kéo GameObject SkillHUD vào đây")]
        public GameObject skillHUD;     // Kéo SkillHUD vào đây
        [Tooltip("Kéo GameObject HealthBarManager vào đây (nếu có)")]
        public GameObject healthBarManager; // Kéo HealthBarManager vào đây nếu có

        // CanvasGroup dùng để bật/tắt khả năng chặn click của WinEndUI
        private CanvasGroup canvasGroup;
        private Image backdropImage;

        void Awake()
        {
            // Đảm bảo cả 2 panel đều ẩn lúc khởi động
            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (losePanel    != null) losePanel.SetActive(false);

            // Lấy hoặc tự thêm CanvasGroup vào WinEndUI
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = gameObject.AddComponent<CanvasGroup>();

            // Lấy backdrop Image trên WinEndUI
            backdropImage = GetComponent<Image>();
            if (backdropImage == null)
                backdropImage = gameObject.AddComponent<Image>();

            // Mặc định lúc chơi game: KHÔNG chặn click và nền hoàn toàn trong suốt / tắt
            SetBlocking(false);
            if (backdropImage != null)
            {
                backdropImage.color = new Color(0f, 0f, 0f, 0f);
                backdropImage.raycastTarget = false;
                backdropImage.enabled = false;
            }

            SetupFallbackHUDReferences();
            SetupButtonListeners();
        }

        void Start()
        {
            SetupFallbackHUDReferences();
            SetupButtonListeners();

            // Đảm bảo lúc bắt đầu game nền luôn trong suốt, không bao giờ che màn hình khi đang chơi
            if (backdropImage != null)
            {
                backdropImage.color = new Color(0f, 0f, 0f, 0f);
                backdropImage.raycastTarget = false;
                backdropImage.enabled = false;
            }
        }

        /// <summary>
        /// Tự động tìm các HUD trong Scene nếu chưa được kéo vào Inspector
        /// </summary>
        private void SetupFallbackHUDReferences()
        {
            if (playerHUD == null)
            {
                var go = GameObject.Find("PlayerHUD");
                if (go != null) playerHUD = go;
            }

            if (skillHUD == null || !skillHUD.activeInHierarchy)
            {
                // Ưu tiên tìm SkillHUD đang active trong Scene
                var allSkillHUDs = Resources.FindObjectsOfTypeAll<GameObject>();
                foreach (var go in allSkillHUDs)
                {
                    if (go.name == "SkillHUD" && go.scene.isLoaded && go.transform.parent != null)
                    {
                        if (go.activeSelf || skillHUD == null)
                        {
                            skillHUD = go;
                            if (go.activeSelf) break;
                        }
                    }
                }
            }

            if (healthBarManager == null)
            {
                var go = GameObject.Find("HealthBarManager");
                if (go != null) healthBarManager = go;
            }
        }

        /// <summary>
        /// Tự động gắn listener cho các nút trong LoseUI và VictoryUI để đảm bảo nút luôn hoạt động
        /// </summary>
        private void SetupButtonListeners()
        {
            // Bắt sự kiện cho losePanel
            if (losePanel != null)
            {
                var buttons = losePanel.GetComponentsInChildren<Button>(true);
                foreach (var btn in buttons)
                {
                    string btnName = btn.gameObject.name.ToLower();
                    var tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
                    string textContent = tmp != null ? tmp.text.ToLower() : "";

                    if (btnName.Contains("next") || textContent.Contains("again") || textContent.Contains("chơi lại"))
                    {
                        btn.onClick.RemoveListener(PlayAgain);
                        btn.onClick.AddListener(PlayAgain);
                    }
                    else if (btnName.Contains("button") || textContent.Contains("main") || textContent.Contains("menu") || textContent.Contains("sảnh"))
                    {
                        btn.onClick.RemoveListener(GoToMainMenu);
                        btn.onClick.AddListener(GoToMainMenu);
                    }
                }
            }

            // Bắt sự kiện cho victoryPanel
            if (victoryPanel != null)
            {
                var buttons = victoryPanel.GetComponentsInChildren<Button>(true);
                foreach (var btn in buttons)
                {
                    string btnName = btn.gameObject.name.ToLower();
                    var tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
                    string textContent = tmp != null ? tmp.text.ToLower() : "";

                    if (btnName.Contains("next") || textContent.Contains("next") || textContent.Contains("tiếp"))
                    {
                        btn.onClick.RemoveListener(NextLevel);
                        btn.onClick.AddListener(NextLevel);
                    }
                    else if (btnName.Contains("button") || textContent.Contains("main") || textContent.Contains("menu") || textContent.Contains("sảnh"))
                    {
                        btn.onClick.RemoveListener(GoToMainMenu);
                        btn.onClick.AddListener(GoToMainMenu);
                    }
                }
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  PUBLIC API — gọi từ GameManager
        // ─────────────────────────────────────────────────────────────

        /// <summary>Hiển thị màn Victory khi Boss bị tiêu diệt.</summary>
        public void ShowVictory()
        {
            if (GameDHN.Story.AnTroTanStory.TryVictory(ShowVictory)) return;
            MakeFullscreenOverlay();
            PopulateStats(victoryKillText, victoryTimeText);
            HideHUDs();                         // Ẩn thanh máu, skill HUD
            SetBlocking(true);                  // Bắt đầu chặn click
            Game.UI.ObsidianMenuSkin.StyleResult(victoryPanel, victoryKillText, victoryTimeText, true,
                SceneManager.GetActiveScene().name == "Map2");
            if (victoryPanel != null) victoryPanel.SetActive(true);
            // Phát nhạc Win qua AudioManager singleton (tự dừng BGM gameplay bên trong)
            if (Ha.AudioManager.Instance != null) Ha.AudioManager.Instance.PlayWinMusic();
            Time.timeScale = 0f;                // Freeze game
        }

        /// <summary>Hiển thị màn Game Over khi Player chết.</summary>
        public void ShowGameOver()
        {
            MakeFullscreenOverlay();
            PopulateStats(loseKillText, loseTimeText);
            HideHUDs();                         // Ẩn thanh máu, skill HUD
            SetBlocking(true);                  // Bắt đầu chặn click
            Game.UI.ObsidianMenuSkin.StyleResult(losePanel, loseKillText, loseTimeText, false, false);
            if (losePanel != null) losePanel.SetActive(true);
            // Phát nhạc Lost qua AudioManager singleton (tự dừng BGM gameplay bên trong)
            if (Ha.AudioManager.Instance != null) Ha.AudioManager.Instance.PlayLostMusic();
            Time.timeScale = 0f;                // Freeze game
        }

        // ─────────────────────────────────────────────────────────────
        //  BUTTON CALLBACKS
        // ─────────────────────────────────────────────────────────────

        /// <summary>Nút Play Again / Next: reload lại scene MAP hiện tại.</summary>
        public void PlayAgain()
        {
            Time.timeScale = 1f;
            try
            {
                Game.SaveSystem.GameSaveManager.SaveGame();
                Debug.Log("[WinLoseUI] Đã lưu dữ liệu (Key & Tiến trình) trước khi Play Again.");
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[WinLoseUI] Lỗi SaveGame trước khi Play Again: " + ex.Message);
            }
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>Nút Main Menu: lưu tiến trình và quay về Sảnh (SANH) / Menu.</summary>
        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            try
            {
                Game.SaveSystem.GameSaveManager.SaveGame();
                Debug.Log("[WinLoseUI] Đã lưu dữ liệu trước khi trở về Sảnh / Main Menu.");
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[WinLoseUI] Lỗi SaveGame trước khi về Menu: " + ex.Message);
            }

            if (Application.CanStreamedLevelBeLoaded("SANH"))
            {
                SceneManager.LoadScene("SANH");
            }
            else if (Application.CanStreamedLevelBeLoaded("Menu"))
            {
                SceneManager.LoadScene("Menu");
            }
            else
            {
                SceneManager.LoadScene(0);
            }
        }

        /// <summary>Nút Next Level (Victory): Lưu lại dữ liệu nhân vật, kỹ năng, túi đồ và chuyển qua Map 2 (Map2_Volcanic).</summary>
        public void NextLevel()
        {
            if (GameDHN.Story.AnTroTanStory.IsMap2Ending)
            {
                GoToMainMenu();
                return;
            }
            Time.timeScale = 1f;
            try
            {
                Game.SaveSystem.GameSaveManager.SaveGame();
                Debug.Log("[WinLoseUI] ĐÃ LƯU TOÀN BỘ TIẾN TRÌNH GAME TRƯỚC KHI CHUYỂN SANG MAP 2!");
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[WinLoseUI] Lỗi khi lưu dữ liệu trước khi chuyển map: " + ex.Message);
            }

            if (Application.CanStreamedLevelBeLoaded("Map2_Volcanic"))
            {
                SceneManager.LoadScene("Map2_Volcanic");
            }
            else
            {
                int nextIndex = SceneManager.GetActiveScene().buildIndex + 1;
                if (nextIndex < SceneManager.sceneCountInBuildSettings)
                    SceneManager.LoadScene(nextIndex);
                else
                    GoToMainMenu();
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  PRIVATE HELPERS
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Căng WinEndUI phủ toàn màn hình, đưa lên lớp trên cùng của Canvas và bật nền đen đặc che hoàn toàn map
        /// </summary>
        void MakeFullscreenOverlay()
        {
            // Đưa WinEndUI lên trên cùng của Canvas (Last Sibling) để đè lên mọi HUD
            transform.SetAsLastSibling();

            RectTransform rt = GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = Vector2.zero;
                rt.localScale = Vector3.one;
            }

            if (backdropImage == null) backdropImage = GetComponent<Image>();
            if (backdropImage != null)
            {
                // Nền đen đặc 100% che phủ hoàn toàn thế giới bên dưới (kể cả tỉ lệ màn hình siêu rộng)
                backdropImage.color = new Color(0f, 0f, 0f, 1f);
                backdropImage.raycastTarget = true;
            }

            // Kéo căng cả 2 panel LoseUI và VictoryUI phủ kín toàn màn hình
            StretchPanelToFullscreen(losePanel);
            StretchPanelToFullscreen(victoryPanel);
        }

        /// <summary>
        /// Kéo căng panel kết thúc (LoseUI / VictoryUI) phủ kín 100% màn hình, căn giữa các text và nút bấm
        /// </summary>
        private void StretchPanelToFullscreen(GameObject panel)
        {
            if (panel == null) return;
            RectTransform prt = panel.GetComponent<RectTransform>();
            if (prt != null)
            {
                prt.anchorMin = Vector2.zero;
                prt.anchorMax = Vector2.one;
                prt.offsetMin = Vector2.zero;
                prt.offsetMax = Vector2.zero;
                prt.anchoredPosition = Vector2.zero;
                prt.sizeDelta = Vector2.zero;
                prt.localScale = Vector3.one;
            }

            // Đảm bảo ảnh background phủ kín toàn bộ màn hình
            var img = panel.GetComponent<Image>();
            if (img != null)
            {
                img.preserveAspect = false; // Phủ kín toàn bộ viewport
            }

            // Căn chuẩn toạ độ các text số liệu ở giữa màn hình
            FixStatTextAlignment(panel.transform.Find("KilledCount"), new Vector2(0f, 45f));
            FixStatTextAlignment(panel.transform.Find("TimeCount"), new Vector2(1f, -36f));
        }

        private void FixStatTextAlignment(Transform t, Vector2 targetPos)
        {
            if (t == null) return;
            RectTransform trt = t.GetComponent<RectTransform>();
            if (trt != null)
            {
                trt.anchorMin = new Vector2(0.5f, 0.5f);
                trt.anchorMax = new Vector2(0.5f, 0.5f);
                trt.pivot = new Vector2(0.5f, 0.5f);
                trt.sizeDelta = new Vector2(780f, 50f);
                trt.anchoredPosition = targetPos;
            }
        }

        /// <summary>Điền số liệu kill và thời gian vào cặp Text tương ứng.</summary>
        void PopulateStats(TextMeshProUGUI killText, TextMeshProUGUI timeText)
        {
            if (GameManager.Instance == null) return;

            if (killText != null)
                killText.text = GameManager.Instance.SkeletonsKilled.ToString();

            if (timeText != null)
                timeText.text = GameManager.Instance.GetFormattedTime();
        }

        /// <summary>
        /// Ẩn triệt để tất cả các HUD (thanh máu, avatar, kỹ năng) để panel kết thúc game hiển thị toàn màn hình.
        /// </summary>
        void HideHUDs()
        {
            SetupFallbackHUDReferences();

            if (playerHUD != null) playerHUD.SetActive(false);
            if (skillHUD  != null) skillHUD.SetActive(false);
            if (healthBarManager != null) healthBarManager.SetActive(false);

            // Quét tìm tất cả các Canvas trong Scene và tắt triệt để các HUD / thanh máu quái / thanh máu người
            var allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var canvas in allCanvases)
            {
                if (canvas.name == "EnemyHealthBarCanvas")
                {
                    canvas.gameObject.SetActive(false);
                    continue;
                }

                foreach (var t in canvas.GetComponentsInChildren<Transform>(true))
                {
                    if (t == null || t.gameObject == gameObject || t.IsChildOf(transform)) continue;
                    string lowerName = t.name.ToLower();
                    if (lowerName == "playerhud" || lowerName == "skillhud" || lowerName == "healthbarmanager" ||
                        lowerName.Contains("avatar") || lowerName.Contains("damagebar") || lowerName.Contains("minimap") ||
                        lowerName.Contains("bosshealth") || lowerName.Contains("playerhp"))
                    {
                        t.gameObject.SetActive(false);
                    }
                }
            }
        }

        /// <summary>
        /// Bật/tắt khả năng chặn click của toàn bộ WinEndUI.
        /// false = trong suốt với click (PauseMenu hoạt động bình thường).
        /// true  = chặn tất cả click (khi đang hiện kết quả game).
        /// </summary>
        void SetBlocking(bool blocking)
        {
            if (canvasGroup == null) return;
            canvasGroup.blocksRaycasts = blocking;
            canvasGroup.interactable   = blocking;
        }
    }
}
