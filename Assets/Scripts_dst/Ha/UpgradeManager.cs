using UnityEngine;
using Nhan; // Sử dụng namespace Nhan chứa PlayerHealth, PlayerCombat, PlayerController

namespace Ha
{
    /// <summary>
    /// Quản lý logic nâng cấp chỉ số thực tế của Player.
    /// Lưu trữ cấp độ nâng cấp và áp dụng chỉ số mới lên nhân vật.
    /// </summary>
    public class UpgradeManager : MonoBehaviour
    {
        public static UpgradeManager Instance { get; private set; }

        [Header("=== Chỉ Số Tiêu Hao ===")]
        [Tooltip("Điểm nâng cấp hiện có của người chơi")]
        public int upgradePoints = 5; // Mặc định cho sẵn 5 điểm để test

        [Header("=== Cấp Độ Nâng Cấp Hiện Tại ===")]
        public int healthLevel = 0;
        public int damageLevel = 0;
        public int speedLevel = 0;
        public int atkSpeedLevel = 0;

        [Header("=== Cấp Độ Tối Đa ===")]
        public int maxLevel = 10;

        [Header("=== Chỉ Số Cộng Thêm Mỗi Cấp ===")]
        public int hpIncrement = 20;         // +20 HP mỗi cấp
        public int damageIncrement = 5;       // +5 sát thương mỗi cấp
        public float speedIncrement = 0.8f;    // +0.8 tốc độ chạy mỗi cấp
        public float atkSpeedIncrement = 0.03f; // Giảm 0.03 giây cooldown mỗi cấp

        [Header("=== Giá Nâng Cấp ===")]
        [Tooltip("Số điểm nâng cấp cần tiêu tốn cho mỗi lần nâng")]
        public int costPerUpgrade = 1;

        private PlayerHealth playerHealth;
        private PlayerCombat playerCombat;
        private PlayerController playerController;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            FindPlayerReferences();
        }

        /// <summary>
        /// Tìm tham chiếu tới nhân vật Player trong Scene
        /// </summary>
        public void FindPlayerReferences()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                playerHealth = player.GetComponent<PlayerHealth>();
                playerCombat = player.GetComponent<PlayerCombat>();
                playerController = player.GetComponent<PlayerController>();
            }
            else
            {
                Debug.LogWarning("[UpgradeManager] Không tìm thấy đối tượng có Tag là 'Player' trong Scene.");
            }
        }

        // ─────────────────────────────────────────────────────────────────
        //  CÁC PHƯƠNG THỨC NÂNG CẤP CHỈ SỐ (UPGRADE METHODS)
        // ─────────────────────────────────────────────────────────────────

        /// <summary>
        /// Nâng cấp Máu Tối Đa (Max Health)
        /// </summary>
        public bool UpgradeHealth()
        {
            if (playerHealth == null) FindPlayerReferences();
            if (playerHealth == null) return false;

            if (healthLevel >= maxLevel)
            {
                Debug.Log("[UpgradeManager] Chỉ số Máu đã đạt cấp tối đa.");
                return false;
            }

            if (upgradePoints >= costPerUpgrade)
            {
                upgradePoints -= costPerUpgrade;
                healthLevel++;
                
                // Áp dụng chỉ số mới
                playerHealth.maxHealth += hpIncrement;
                playerHealth.Heal(hpIncrement); // Hồi máu ngay bằng lượng máu tăng thêm
                
                Debug.Log($"[UpgradeManager] Nâng cấp Máu thành công! Cấp: {healthLevel}/{maxLevel}. Max HP hiện tại: {playerHealth.maxHealth}");
                return true;
            }

            Debug.LogWarning("[UpgradeManager] Không đủ điểm nâng cấp.");
            return false;
        }

        /// <summary>
        /// Nâng cấp Sát Thương Tấn Công (Attack Damage)
        /// </summary>
        public bool UpgradeDamage()
        {
            if (playerCombat == null) FindPlayerReferences();
            if (playerCombat == null) return false;

            if (damageLevel >= maxLevel)
            {
                Debug.Log("[UpgradeManager] Chỉ số Sát thương đã đạt cấp tối đa.");
                return false;
            }

            if (upgradePoints >= costPerUpgrade)
            {
                upgradePoints -= costPerUpgrade;
                damageLevel++;

                // Áp dụng chỉ số mới
                playerCombat.AddAttackDamage(damageIncrement);

                Debug.Log($"[UpgradeManager] Nâng cấp Sát thương thành công! Cấp: {damageLevel}/{maxLevel}. Sát thương hiện tại: {playerCombat.attackDamage}");
                return true;
            }

            Debug.LogWarning("[UpgradeManager] Không đủ điểm nâng cấp.");
            return false;
        }

        /// <summary>
        /// Nâng cấp Tốc Độ Di Chuyển (Move Speed)
        /// </summary>
        public bool UpgradeSpeed()
        {
            if (playerController == null) FindPlayerReferences();
            if (playerController == null) return false;

            if (speedLevel >= maxLevel)
            {
                Debug.Log("[UpgradeManager] Chỉ số Tốc độ chạy đã đạt cấp tối đa.");
                return false;
            }

            if (upgradePoints >= costPerUpgrade)
            {
                upgradePoints -= costPerUpgrade;
                speedLevel++;

                // Áp dụng chỉ số mới
                playerController.moveSpeed += speedIncrement;

                Debug.Log($"[UpgradeManager] Nâng cấp Tốc độ chạy thành công! Cấp: {speedLevel}/{maxLevel}. Tốc độ chạy hiện tại: {playerController.moveSpeed}");
                return true;
            }

            Debug.LogWarning("[UpgradeManager] Không đủ điểm nâng cấp.");
            return false;
        }

        /// <summary>
        /// Nâng cấp Tốc Độ Đánh (Attack Speed - giảm Attack Cooldown)
        /// </summary>
        public bool UpgradeAttackSpeed()
        {
            if (playerCombat == null) FindPlayerReferences();
            if (playerCombat == null) return false;

            if (atkSpeedLevel >= maxLevel)
            {
                Debug.Log("[UpgradeManager] Chỉ số Tốc độ đánh đã đạt cấp tối đa.");
                return false;
            }

            if (upgradePoints >= costPerUpgrade)
            {
                upgradePoints -= costPerUpgrade;
                atkSpeedLevel++;

                // Giảm thời gian chờ giữa các đòn đánh
                playerCombat.attackCooldown = Mathf.Max(0.05f, playerCombat.attackCooldown - atkSpeedIncrement);

                Debug.Log($"[UpgradeManager] Nâng cấp Tốc độ đánh thành công! Cấp: {atkSpeedLevel}/{maxLevel}. Cooldown hiện tại: {playerCombat.attackCooldown}s");
                return true;
            }

            Debug.LogWarning("[UpgradeManager] Không đủ điểm nâng cấp.");
            return false;
        }

        /// <summary>
        /// Nhận điểm nâng cấp (gọi khi tiêu diệt quái, nhặt vật phẩm...)
        /// </summary>
        public void AddUpgradePoints(int amount)
        {
            upgradePoints += amount;
            Debug.Log($"[UpgradeManager] Nhận thêm {amount} điểm nâng cấp. Tổng điểm: {upgradePoints}");
        }
    }
}
