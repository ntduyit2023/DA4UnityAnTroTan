namespace Game.CharacterSystem
{
    /// <summary>
    /// Lưu trạng thái RUNTIME của từng nhân vật khi đang chơi.
    /// Đây là plain class (không MonoBehaviour), được CharacterManager giữ để
    /// snapshot trước khi switch và restore sau khi switch về.
    /// </summary>
    [System.Serializable]
    public class CharacterRuntimeState
    {
        // ─── Máu & Năng lượng & Sát thương ────────────────────────────────
        public int currentHealth;
        public int currentMana;
        public int currentDamage;

        // ─── Cooldown kỹ năng ─────────────────────────────────────────────
        // Lưu Time.time tuyệt đối khi skill được dùng xong
        // (giống cách PlayerCombat lưu nextSkill1Time, nextSkill2Time)
        public float skill1NextAvailableTime;
        public float skill2NextAvailableTime;

        // ─── Trạng thái khác (mở rộng sau) ────────────────────────────────
        public bool isDead;

        /// <summary>Khởi tạo trạng thái ban đầu từ CharacterData.</summary>
        public CharacterRuntimeState(CharacterData data)
        {
            currentHealth = (data != null && data.maxHealth > 0) ? data.maxHealth : 100;
            currentMana   = (data != null && data.maxMana > 0) ? data.maxMana : 50;
            currentDamage = (data != null && data.baseDamage > 0) ? data.baseDamage : 20;
            skill1NextAvailableTime = 0f;
            skill2NextAvailableTime = 0f;
            isDead = false;
        }
    }
}
