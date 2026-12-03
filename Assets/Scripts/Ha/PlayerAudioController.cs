using UnityEngine;
using System.Collections;

namespace Ha
{
    /// <summary>
    /// Gắn script này vào GameObject từng Nhân Vật trong Scene.
    /// Tự lắng nghe Input và trạng thái nhân vật.
    ///
    /// CHUẨN LOGIC 100%:
    /// Nhận dạng chính xác 100% Swordsman, Archer, Enchantress.
    /// </summary>
    public class PlayerAudioController : MonoBehaviour
    {
        [Header("=== Kiểm Tra Mặt Đất ===")]
        [Tooltip("Kéo thả object GroundCheck (con của Player) vào đây")]
        public Transform groundCheck;

        [Tooltip("Chọn Layer của nền đất (nếu để Nothing sẽ tự nhận diện qua Rigidbody/Collider)")]
        public LayerMask groundLayer;

        [Tooltip("Bán kính kiểm tra đất")]
        public float groundCheckRadius = 0.25f;

        [Header("=== Cooldown Âm Thanh Bấm Phím ===")]
        public float attackSoundCooldown = 0.35f;
        public float skill1SoundCooldown = 0.5f;
        public float skill2SoundCooldown = 1.0f;

        // Biến trạng thái nội bộ
        private bool isGrounded;
        private bool wasGrounded;
        private bool wasMoving;
        private float lastAttackSoundTime = -999f;
        private float lastSkill1SoundTime = -999f;
        private float lastSkill2SoundTime = -999f;

        private int lastHP = -1;
        private Nhan.PlayerHealth playerHealth;
        private Collider2D playerCollider;
        private Nhan.PlayerCombat playerCombat;
        private Nhan.PlayerController playerController;
        private Rigidbody2D rb;

        /// <summary>
        /// Ưu tiên nhận dạng theo tên GameObject trước, sau đó mới đọc PlayerCombat.
        /// Bảo đảm 100% Swordsman -> Swordsman audio, Enchantress -> Enchantress audio, Archer -> Archer audio.
        /// </summary>
        public Nhan.PlayerCombat.CharacterType CurrentCharacterType
        {
            get
            {
                string nameLower = gameObject.name.ToLower();

                if (nameLower.Contains("enchant") || nameLower.Contains("phap") || nameLower.Contains("mage") || nameLower.Contains("wizard"))
                    return Nhan.PlayerCombat.CharacterType.Enchantress;

                if (nameLower.Contains("arch") || nameLower.Contains("cung") || nameLower.Contains("hunter"))
                    return Nhan.PlayerCombat.CharacterType.Archer;

                if (nameLower.Contains("sword") || nameLower.Contains("kiem") || nameLower.Contains("knight") || nameLower.Contains("warrior"))
                    return Nhan.PlayerCombat.CharacterType.Swordsman;

                if (playerCombat != null)
                    return playerCombat.characterType;

                return Nhan.PlayerCombat.CharacterType.Swordsman;
            }
        }

        void Awake()
        {
            playerHealth = GetComponent<Nhan.PlayerHealth>();
            playerCollider = GetComponent<Collider2D>();
            playerCombat = GetComponent<Nhan.PlayerCombat>();
            playerController = GetComponent<Nhan.PlayerController>();
            rb = GetComponent<Rigidbody2D>();
        }

        void Start()
        {
            if (playerHealth != null)
                lastHP = playerHealth.CurrentHealth;

            SyncGroundLayer();
            SyncCharacterAudioState();
        }

        void OnEnable()
        {
            SyncGroundLayer();
            SyncCharacterAudioState();
        }

        private void SyncGroundLayer()
        {
            if (playerController != null && playerController.groundLayer != 0)
            {
                groundLayer = playerController.groundLayer;
            }
            else if (groundLayer == 0 || groundLayer == 64)
            {
                groundLayer = LayerMask.GetMask("Ground", "Default");
                if (groundLayer.value == 0) groundLayer = (1 << 6) | 1;
            }
        }

        void OnDisable()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopRunning();
            }
        }

        void Update()
        {
            if (AudioManager.Instance == null) return;

            UpdateGroundedState();
            HandleLandingSound();
            HandleJumpSound();
            HandleRunSound();
            HandleHurtSound();

            // ĐÃ TẮT: HandleAttackKeySound() và HandleSkillKeySounds()
            // Lý do: Âm thanh chiến đấu sẽ được phát ĐỘC QUYỀN từ SoundAnimationBridge (Animation Events)
            // để đảm bảo 100% đồng bộ với hình ảnh và không bị phát đúp 2 lần!
            // HandleAttackKeySound();
            // HandleSkillKeySounds();
        }

        public void SyncCharacterAudioState()
        {
            if (AudioManager.Instance == null) return;

            switch (CurrentCharacterType)
            {
                case Nhan.PlayerCombat.CharacterType.Swordsman:
                    AudioManager.Instance.activeCharacterAudio = AudioManager.ActiveCharacterAudio.Swordsman;
                    break;
                case Nhan.PlayerCombat.CharacterType.Archer:
                    AudioManager.Instance.activeCharacterAudio = AudioManager.ActiveCharacterAudio.Archer;
                    break;
                case Nhan.PlayerCombat.CharacterType.Enchantress:
                    AudioManager.Instance.activeCharacterAudio = AudioManager.ActiveCharacterAudio.Enchantress;
                    break;
            }

            AudioManager.Instance.StopRunning();
        }

        void UpdateGroundedState()
        {
            wasGrounded = isGrounded;

            if (groundLayer != 0)
            {
                Vector2 checkPos;
                if (groundCheck != null)
                    checkPos = groundCheck.position;
                else if (playerCollider != null)
                    checkPos = new Vector2(transform.position.x, playerCollider.bounds.min.y);
                else
                    checkPos = transform.position;

                isGrounded = Physics2D.OverlapCircle(checkPos, groundCheckRadius, groundLayer);
            }
            else if (rb != null)
            {
                isGrounded = Mathf.Abs(rb.linearVelocity.y) < 0.1f;
            }
            else
            {
                isGrounded = true;
            }

            // Đồng bộ fallback từ PlayerController: nếu PlayerController đang đứng trên đất thì chắc chắn isGrounded = true
            if (!isGrounded && playerController != null && playerController.IsGrounded)
            {
                isGrounded = true;
            }
        }

        void HandleLandingSound()
        {
            if (!wasGrounded && isGrounded)
            {
                AudioManager.Instance.PlayLand(CurrentCharacterType);
            }
        }

        void HandleJumpSound()
        {
            bool jumpKeyPressed = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W);

            if (jumpKeyPressed && isGrounded)
            {
                AudioManager.Instance.PlayJump(CurrentCharacterType);
            }
        }

        void HandleRunSound()
        {
            bool isMoving = isGrounded &&
                            (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow) ||
                             Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.D) ||
                             Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.1f);

            if (isMoving && !wasMoving)
            {
                AudioManager.Instance.StartRunning(CurrentCharacterType);
            }
            else if (!isMoving && wasMoving)
            {
                AudioManager.Instance.StopRunning();
            }

            wasMoving = isMoving;
        }

        void HandleAttackKeySound()
        {
            float cd = playerCombat != null ? playerCombat.attackCooldown : attackSoundCooldown;
            if (Input.GetKeyDown(KeyCode.A) && Time.time >= lastAttackSoundTime + cd)
            {
                lastAttackSoundTime = Time.time;
                float delay = playerCombat != null ? playerCombat.damageDelay : 0.1f;
                StartCoroutine(PlaySoundDelayed(delay, () => AudioManager.Instance?.PlayAttack(CurrentCharacterType)));
            }
        }

        void HandleSkillKeySounds()
        {
            if (Input.GetKeyDown(KeyCode.Z))
            {
                bool canUseSkill1 = playerCombat == null || Time.time >= playerCombat.GetNextSkill1Time();
                if (canUseSkill1 && Time.time >= lastSkill1SoundTime + skill1SoundCooldown)
                {
                    lastSkill1SoundTime = Time.time;
                    float delay = playerCombat != null ? playerCombat.skill1DamageDelay : 0.2f;
                    StartCoroutine(PlaySoundDelayed(delay, () => AudioManager.Instance?.PlaySkill1(CurrentCharacterType)));
                }
            }

            if (Input.GetKeyDown(KeyCode.X))
            {
                bool canUseSkill2 = playerCombat == null || Time.time >= playerCombat.GetNextSkill2Time();
                if (canUseSkill2 && Time.time >= lastSkill2SoundTime + skill2SoundCooldown)
                {
                    lastSkill2SoundTime = Time.time;
                    float delay = 0.15f;
                    StartCoroutine(PlaySoundDelayed(delay, () => AudioManager.Instance?.PlaySkill2(CurrentCharacterType)));
                }
            }
        }

        private IEnumerator PlaySoundDelayed(float delay, System.Action playAction)
        {
            if (delay > 0)
                yield return new WaitForSeconds(delay);
            playAction?.Invoke();
        }

        void HandleHurtSound()
        {
            if (playerHealth == null || playerHealth.isDead) return;

            int currentHP = playerHealth.CurrentHealth;

            if (lastHP > 0 && currentHP < lastHP)
            {
                AudioManager.Instance.PlayHurt(CurrentCharacterType);
            }

            lastHP = currentHP;
        }

        private void OnDrawGizmos()
        {
            if (groundCheck != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
            }
        }
    }
}
