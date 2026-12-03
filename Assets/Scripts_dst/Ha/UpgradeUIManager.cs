using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using Nhan; // Sử dụng namespace Nhan chứa PlayerHealth, PlayerCombat, PlayerController

namespace Ha
{
    /// <summary>
    /// Quản lý giao diện UI của Menu Sách Nâng Cấp.
    /// Lắng nghe phím bấm chủ động để mở/đóng menu.
    /// Điều khiển Animator của UI Image quyển sách và đồng bộ trạng thái nâng cấp.
    /// </summary>
    public class UpgradeUIManager : MonoBehaviour
    {
        [Header("=== PHÍM TẮT CHỦ ĐỘNG ===")]
        [Tooltip("Phím bấm để đóng/mở menu sách")]
        public KeyCode toggleKey = KeyCode.U;

        [Header("=== CÁC PHÂN PHẦN GIAO DIỆN (UI COMPONENTS) ===")]
        [Tooltip("Animator gắn trên UI Image Quyển Sách")]
        public Animator bookAnimator;

        [Tooltip("Panel đen mờ làm nền tối khi mở menu")]
        public GameObject backgroundOverlay;

        [Tooltip("Panel chứa thông tin các chỉ số nâng cấp (hiển thị đè lên trang sách)")]
        public GameObject infoPanel;

        [Tooltip("Text hiển thị điểm nâng cấp hiện có")]
        public TextMeshProUGUI pointsText;

        [Header("=== THÔNG TIN CHỈ SỐ MÁU ===")]
        public TextMeshProUGUI hpLevelText;
        public TextMeshProUGUI hpValueText;
        public Button hpUpgradeButton;

        [Header("=== THÔNG TIN CHỈ SỐ SÁT THƯƠNG ===")]
        public TextMeshProUGUI dmgLevelText;
        public TextMeshProUGUI dmgValueText;
        public Button dmgUpgradeButton;

        [Header("=== THÔNG TIN TỐC ĐỘ CHẠY ===")]
        public TextMeshProUGUI speedLevelText;
        public TextMeshProUGUI speedValueText;
        public Button speedUpgradeButton;

        [Header("=== THÔNG TIN TỐC ĐỘ ĐÁNH ===")]
        public TextMeshProUGUI atkSpeedLevelText;
        public TextMeshProUGUI atkSpeedValueText;
        public Button atkSpeedUpgradeButton;

        [Header("=== NÚT ĐÓNG GIAO DIỆN ===")]
        public Button closeButton;

        private bool isMenuOpen = false;
        private bool isAnimating = false; // Chặn spam phím khi đang chạy animation đóng/mở
        
        private PlayerHealth playerHealth;
        private PlayerCombat playerCombat;
        private PlayerController playerController;

        private void Start()
        {
            // Ẩn giao diện ban đầu
            if (backgroundOverlay != null) backgroundOverlay.SetActive(false);
            if (infoPanel != null) infoPanel.SetActive(false);

            // Gán sự kiện click cho các nút
            if (hpUpgradeButton != null) hpUpgradeButton.onClick.AddListener(OnUpgradeHPClick);
            if (dmgUpgradeButton != null) dmgUpgradeButton.onClick.AddListener(OnUpgradeDmgClick);
            if (speedUpgradeButton != null) speedUpgradeButton.onClick.AddListener(OnUpgradeSpeedClick);
            if (atkSpeedUpgradeButton != null) atkSpeedUpgradeButton.onClick.AddListener(OnUpgradeAtkSpeedClick);
            if (closeButton != null) closeButton.onClick.AddListener(ToggleMenu);

            FindPlayerReferences();
        }

        private void Update()
        {
            // Nhấn phím tắt U để đóng/mở chủ động
            if (Input.GetKeyDown(toggleKey) && !isAnimating)
            {
                ToggleMenu();
            }

            // Phím Q và R hỗ trợ lật trang khi sách đang mở
            if (isMenuOpen && !isAnimating)
            {
                if (Input.GetKeyDown(KeyCode.Q))
                {
                    StartCoroutine(TriggerPageTurn("turnLeft"));
                }
                if (Input.GetKeyDown(KeyCode.R))
                {
                    StartCoroutine(TriggerPageTurn("turnRight"));
                }
            }
        }

        private void FindPlayerReferences()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                playerHealth = player.GetComponent<PlayerHealth>();
                playerCombat = player.GetComponent<PlayerCombat>();
                playerController = player.GetComponent<PlayerController>();
            }
        }

        /// <summary>
        /// Đóng/Mở menu chủ động
        /// </summary>
        public void ToggleMenu()
        {
            if (isMenuOpen)
            {
                StartCoroutine(CloseMenuRoutine());
            }
            else
            {
                StartCoroutine(OpenMenuRoutine());
            }
        }

        /// <summary>
        /// Coroutine xử lý mở menu: chạy animation mở -> hiện panel chữ -> pause game
        /// </summary>
        private IEnumerator OpenMenuRoutine()
        {
            isAnimating = true;
            isMenuOpen = true;

            // Đảm bảo cập nhật tham chiếu chỉ số mới nhất của Player trước khi hiện
            FindPlayerReferences();
            UpdateStatsDisplay();

            // 1. Hiện hình ảnh sách và màn che đen
            if (backgroundOverlay != null) backgroundOverlay.SetActive(true);
            if (bookAnimator != null)
            {
                bookAnimator.gameObject.SetActive(true);
                bookAnimator.SetBool("isOpen", true);
            }

            // 2. Chờ animation mở sách chạy xong (~ 1.0 giây tùy thuộc tốc độ đặt trong Animator)
            yield return new WaitForSecondsRealtime(1.0f);

            // 3. Hiện các nút và thông số chữ đè lên trang sách
            if (infoPanel != null) infoPanel.SetActive(true);

            // 4. Tạm dừng game để người chơi an toàn nâng cấp chỉ số
            Time.timeScale = 0f;
            isAnimating = false;
        }

        /// <summary>
        /// Coroutine xử lý đóng menu: resume game -> ẩn panel chữ -> chạy animation đóng -> ẩn hoàn toàn
        /// </summary>
        private IEnumerator CloseMenuRoutine()
        {
            isAnimating = true;
            isMenuOpen = false;

            // 1. Resume game trước để tính toán thời gian bình thường
            Time.timeScale = 1f;

            // 2. Ẩn thông tin chữ ngay lập tức
            if (infoPanel != null) infoPanel.SetActive(false);

            // 3. Chạy animation đóng sách
            if (bookAnimator != null)
            {
                bookAnimator.SetBool("isOpen", false);
            }

            // 4. Chờ animation đóng sách kết thúc
            yield return new WaitForSeconds(1.0f);

            // 5. Ẩn hẳn màn che đen và sách
            if (backgroundOverlay != null) backgroundOverlay.SetActive(false);
            if (bookAnimator != null) bookAnimator.gameObject.SetActive(false);

            isAnimating = false;
        }

        /// <summary>
        /// Coroutine xử lý lật trang khi nhấn phím Q hoặc R: ẩn chữ -> lật trang -> hiện lại chữ
        /// </summary>
        private IEnumerator TriggerPageTurn(string triggerName)
        {
            if (bookAnimator == null) yield break;

            isAnimating = true;

            // 1. Ẩn chữ đi để tránh chữ đứng im trong lúc trang đang lật
            if (infoPanel != null) infoPanel.SetActive(false);

            // 2. Kích hoạt trigger lật trang
            bookAnimator.SetTrigger(triggerName);

            // Phát âm thanh mở sách khi lật trang nếu có AudioManager
            if (AudioManager.Instance != null && AudioManager.Instance.bgmSource != null)
            {
                // Phát SFX thông thường
                // AudioManager.Instance.PlaySFX(...);
            }

            // 3. Chờ lật trang xong (~ 1.25 giây theo Samples 12)
            yield return new WaitForSecondsRealtime(1.25f);

            // 4. Hiện lại chữ với các thông số cập nhật mới (nếu có)
            UpdateStatsDisplay();
            if (infoPanel != null) infoPanel.SetActive(true);

            isAnimating = false;
        }

        /// <summary>
        /// Cập nhật hiển thị chỉ số của người chơi lên giao diện Text
        /// </summary>
        public void UpdateStatsDisplay()
        {
            if (UpgradeManager.Instance == null) return;

            // Cập nhật điểm nâng cấp hiện có
            if (pointsText != null) pointsText.text = $"⭐ Điểm nâng cấp: {UpgradeManager.Instance.upgradePoints}";

            // ─── Cập nhật chỉ số MÁU ───
            int hpLvl = UpgradeManager.Instance.healthLevel;
            int hpMax = UpgradeManager.Instance.maxLevel;
            if (hpLevelText != null) hpLevelText.text = $"MÁU (Cấp {hpLvl}/{hpMax})";
            if (playerHealth != null)
            {
                int nextHp = playerHealth.maxHealth + UpgradeManager.Instance.hpIncrement;
                if (hpValueText != null) hpValueText.text = hpLvl >= hpMax ? $"{playerHealth.maxHealth} (Max)" : $"{playerHealth.maxHealth} ➔ <color=green>{nextHp}</color>";
            }
            if (hpUpgradeButton != null) hpUpgradeButton.interactable = (hpLvl < hpMax && UpgradeManager.Instance.upgradePoints >= UpgradeManager.Instance.costPerUpgrade);

            // ─── Cập nhật chỉ số SÁT THƯƠNG ───
            int dmgLvl = UpgradeManager.Instance.damageLevel;
            int dmgMax = UpgradeManager.Instance.maxLevel;
            if (dmgLevelText != null) dmgLevelText.text = $"SÁT THƯƠNG (Cấp {dmgLvl}/{dmgMax})";
            if (playerCombat != null)
            {
                int nextDmg = playerCombat.attackDamage + UpgradeManager.Instance.damageIncrement;
                if (dmgValueText != null) dmgValueText.text = dmgLvl >= dmgMax ? $"{playerCombat.attackDamage} (Max)" : $"{playerCombat.attackDamage} ➔ <color=green>{nextDmg}</color>";
            }
            if (dmgUpgradeButton != null) dmgUpgradeButton.interactable = (dmgLvl < dmgMax && UpgradeManager.Instance.upgradePoints >= UpgradeManager.Instance.costPerUpgrade);

            // ─── Cập nhật chỉ số TỐC ĐỘ CHẠY ───
            int spdLvl = UpgradeManager.Instance.speedLevel;
            int spdMax = UpgradeManager.Instance.maxLevel;
            if (speedLevelText != null) speedLevelText.text = $"TỐC ĐỘ CHẠY (Cấp {spdLvl}/{spdMax})";
            if (playerController != null)
            {
                float nextSpd = playerController.moveSpeed + UpgradeManager.Instance.speedIncrement;
                if (speedValueText != null) speedValueText.text = spdLvl >= spdMax ? $"{playerController.moveSpeed:F1} (Max)" : $"{playerController.moveSpeed:F1} ➔ <color=green>{nextSpd:F1}</color>";
            }
            if (speedUpgradeButton != null) speedUpgradeButton.interactable = (spdLvl < spdMax && UpgradeManager.Instance.upgradePoints >= UpgradeManager.Instance.costPerUpgrade);

            // ─── Cập nhật chỉ số TỐC ĐỘ ĐÁNH ───
            int atkLvl = UpgradeManager.Instance.atkSpeedLevel;
            int atkMax = UpgradeManager.Instance.maxLevel;
            if (atkSpeedLevelText != null) atkSpeedLevelText.text = $"TỐC ĐỘ ĐÁNH (Cấp {atkLvl}/{atkMax})";
            if (playerCombat != null)
            {
                float nextAtk = Mathf.Max(0.05f, playerCombat.attackCooldown - UpgradeManager.Instance.atkSpeedIncrement);
                // Hiển thị cooldown đòn đánh (càng thấp càng chém nhanh)
                if (atkSpeedValueText != null) atkSpeedValueText.text = atkLvl >= atkMax ? $"{playerCombat.attackCooldown:F2}s (Max)" : $"{playerCombat.attackCooldown:F2}s ➔ <color=green>{nextAtk:F2}s</color>";
            }
            if (atkSpeedUpgradeButton != null) atkSpeedUpgradeButton.interactable = (atkLvl < atkMax && UpgradeManager.Instance.upgradePoints >= UpgradeManager.Instance.costPerUpgrade);
        }

        // ─────────────────────────────────────────────────────────────────
        //  SỰ KIỆN CLICK NÚT NÂNG CẤP (BUTTON CLICK LISTENERS)
        // ─────────────────────────────────────────────────────────────────

        private void OnUpgradeHPClick()
        {
            if (UpgradeManager.Instance != null && UpgradeManager.Instance.UpgradeHealth())
            {
                UpdateStatsDisplay();
                PlayUpgradeSoundEffect();
            }
        }

        private void OnUpgradeDmgClick()
        {
            if (UpgradeManager.Instance != null && UpgradeManager.Instance.UpgradeDamage())
            {
                UpdateStatsDisplay();
                PlayUpgradeSoundEffect();
            }
        }

        private void OnUpgradeSpeedClick()
        {
            if (UpgradeManager.Instance != null && UpgradeManager.Instance.UpgradeSpeed())
            {
                UpdateStatsDisplay();
                PlayUpgradeSoundEffect();
            }
        }

        private void OnUpgradeAtkSpeedClick()
        {
            if (UpgradeManager.Instance != null && UpgradeManager.Instance.UpgradeAttackSpeed())
            {
                UpdateStatsDisplay();
                PlayUpgradeSoundEffect();
            }
        }

        private void PlayUpgradeSoundEffect()
        {
            // Phát âm thanh nâng cấp thành công nếu có AudioManager
            if (AudioManager.Instance != null)
            {
                // Thêm âm thanh nâng cấp vào nếu bạn thích, ví dụ:
                // AudioManager.Instance.PlaySFX(AudioManager.Instance.hitEnemyClip);
            }
        }
    }
}
