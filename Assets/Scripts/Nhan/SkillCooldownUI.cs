using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game.UI;

namespace Nhan
{
    /// <summary>
    /// Hiển thị UI cooldown cho 2 skill Z và X ở góc dưới phải màn hình.
    /// Gắn script này vào GameObject "SkillHUD" trong Canvas.
    /// </summary>
    public class SkillCooldownUI : MonoBehaviour
    {
        [Header("=== PLAYER REFERENCE ===")]
        [Tooltip("Kéo PlayerCombat của nhân vật vào đây (tuỳ chọn — tự bind nếu có CharacterManager)")]
        public PlayerCombat playerCombat;

        [Header("=== BASIC ATTACK (Đánh thường) ===")]
        [Tooltip("Image nền icon đánh thường (ô đầu tiên bên trái)")]
        public Image basicAttackIconBG;

        [Header("=== SKILL Z (Skill 1) ===")]
        [Tooltip("Image nền icon skill Z — gán sprite ảnh skill_fire vào đây")]
        public Image skill1IconBG;
        [Tooltip("Image overlay tối phủ lên icon khi đang hồi chiêu (Image Type = Filled, Fill Method = Radial 360)")]
        public Image skill1CooldownOverlay;
        [Tooltip("Text hiện thời gian hồi còn lại, ví dụ: '3.2s'")]
        public TextMeshProUGUI skill1CooldownText;
        [Tooltip("Text hiển thị phím tắt (Z)")]
        public TextMeshProUGUI skill1KeyLabel;

        [Header("=== SKILL X (Skill 2) ===")]
        [Tooltip("Image nền icon skill X — gán sprite ảnh skill_thunder vào đây")]
        public Image skill2IconBG;
        [Tooltip("Image overlay tối phủ lên icon khi đang hồi chiêu (Image Type = Filled, Fill Method = Radial 360)")]
        public Image skill2CooldownOverlay;
        [Tooltip("Text hiện thời gian hồi còn lại")]
        public TextMeshProUGUI skill2CooldownText;
        [Tooltip("Text hiển thị phím tắt (X)")]
        public TextMeshProUGUI skill2KeyLabel;

        [Header("=== TINT COLORS ===")]
        [Tooltip("Màu tint icon khi chiêu ĐÃ SẴN SÀNG (trắng = giữ nguyên màu ảnh gốc)")]
        public Color readyTint    = new Color(1f, 1f, 1f, 1f);        // Trắng = ảnh gốc
        [Tooltip("Màu tint icon khi ĐANG HỒI CHIÊU (tối đi nhưng vẫn thấy ảnh)")]
        public Color cooldownTint = new Color(0.25f, 0.25f, 0.30f, 1f); // Xám tối
        [Tooltip("Màu của overlay hồi chiêu (bán trong suốt đen)")]
        public Color overlayColor = new Color(0f, 0f, 0f, 0.65f);

        // --- Private ---
        private float skill1Cooldown;
        private float skill2Cooldown;
        private bool isSkill1Ready = true;
        private bool isSkill2Ready = true;

        void OnEnable()
        {
            Game.CharacterSystem.CharacterManager.OnCharacterSwitched += OnCharacterSwitched;
        }

        void OnDisable()
        {
            Game.CharacterSystem.CharacterManager.OnCharacterSwitched -= OnCharacterSwitched;
        }

        // Gọi tự động khi CharacterManager chuyển nhân vật
        private void OnCharacterSwitched(Game.CharacterSystem.CharacterSlot newSlot)
        {
            if (newSlot?.combat != null)
                BindToCharacter(newSlot.combat);
        }

        /// <summary>Rebind SkillHUD sang PlayerCombat mới — được gọi khi switch nhân vật.</summary>
        public void BindToCharacter(PlayerCombat newCombat)
        {
            playerCombat = newCombat;
            if (playerCombat == null) return;

            skill1Cooldown = playerCombat.skill1Cooldown;
            skill2Cooldown = playerCombat.skill2Cooldown;

            // Cập nhật icon skill từ CharacterData nếu có
            var slot = Game.CharacterSystem.CharacterManager.Instance?.ActiveSlot;
            if (slot?.data != null)
            {
                if (basicAttackIconBG != null && slot.data.basicAttackIcon != null)
                    basicAttackIconBG.sprite = slot.data.basicAttackIcon;
                if (skill1IconBG != null && slot.data.skill1Icon != null)
                    skill1IconBG.sprite = slot.data.skill1Icon;
                if (skill2IconBG != null && slot.data.skill2Icon != null)
                    skill2IconBG.sprite = slot.data.skill2Icon;
            }

            // Force-reset trạng thái UI ngay lập tức
            bool skill1OnCD = Time.time < playerCombat.GetNextSkill1Time();
            bool skill2OnCD = Time.time < playerCombat.GetNextSkill2Time();

            isSkill1Ready = !skill1OnCD;
            isSkill2Ready = !skill2OnCD;

            SetSkill1Ready(!skill1OnCD);
            SetSkill2Ready(!skill2OnCD);
        }

        void Start()
        {
            ApplyObsidianStyle();
            // Nếu đã gán thủ công trong Inspector thì dùng, không thì lấy từ CharacterManager
            if (playerCombat == null && Game.CharacterSystem.CharacterManager.Instance != null)
                playerCombat = Game.CharacterSystem.CharacterManager.Instance.ActiveSlot?.combat;

            if (playerCombat == null)
                playerCombat = FindFirstObjectByType<PlayerCombat>();

            if (playerCombat == null)
            {
                return;
            }

            skill1Cooldown = playerCombat.skill1Cooldown;
            skill2Cooldown = playerCombat.skill2Cooldown;

            // Gán màu overlay
            if (skill1CooldownOverlay != null) skill1CooldownOverlay.color = overlayColor;
            if (skill2CooldownOverlay != null) skill2CooldownOverlay.color = overlayColor;

            // Label phím tắt
            if (skill1KeyLabel != null) skill1KeyLabel.text = "Z";
            if (skill2KeyLabel != null) skill2KeyLabel.text = "X";

            // Trạng thái khởi đầu: sẵn sàng
            isSkill1Ready = true;
            isSkill2Ready = true;
            SetSkill1Ready(true);
            SetSkill2Ready(true);
        }

        internal void ApplyObsidianStyle()
        {
            if (gameObject.name != "SkillHUD" || !TryGetComponent<Image>(out var frame) ||
                !TryGetSlot(basicAttackIconBG, out var attack) ||
                !TryGetSlot(skill1IconBG, out var first) ||
                !TryGetSlot(skill2IconBG, out var second))
                return;

            ObsidianMenuSkin.UsePlate(frame);
            frame.color = Color.white;
            frame.raycastTarget = false;
            var rect = frame.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-20f, 18f);
            rect.sizeDelta = new Vector2(378f, 148f);

            var gold = new Color32(238, 190, 123, 255);
            StyleSlot(attack, basicAttackIconBG, null, null, null, "A", 68f, gold);
            StyleSlot(first, skill1IconBG, skill1CooldownOverlay, skill1CooldownText, skill1KeyLabel, "Z", 188f, gold);
            StyleSlot(second, skill2IconBG, skill2CooldownOverlay, skill2CooldownText, skill2KeyLabel, "X", 308f, gold);
        }

        private bool TryGetSlot(Image icon, out RectTransform slot)
        {
            slot = icon ? icon.rectTransform.parent as RectTransform : null;
            return slot && slot.parent == transform;
        }

        private static void StyleSlot(RectTransform slot, Image icon, Image overlay, TextMeshProUGUI timer,
            TextMeshProUGUI keyLabel, string key, float x, Color gold)
        {
            var center = new Vector2(.5f, .5f);
            SetRect(slot, Vector2.zero, center, new Vector2(x, 75.3f), new Vector2(106f, 106f));
            var bezel = CreatePlate(slot, "Skill slot frame");
            SetRect(bezel.rectTransform, center, center, Vector2.zero, new Vector2(106f, 106f));
            bezel.transform.SetAsFirstSibling();

            SetRect(icon.rectTransform, center, center, Vector2.zero, new Vector2(84f, 84f));
            icon.preserveAspect = true;
            if (overlay) SetRect(overlay.rectTransform, center, center, Vector2.zero, new Vector2(84f, 84f));
            if (timer) timer.transform.SetAsLastSibling();

            var badge = CreatePlate(slot, "Key frame " + key);
            SetRect(badge.rectTransform, center, center, new Vector2(0f, -50f), new Vector2(38f, 31f));
            badge.pixelsPerUnitMultiplier = 1.3f;
            if (!keyLabel)
                keyLabel = badge.GetComponentInChildren<TextMeshProUGUI>(true);
            if (!keyLabel)
                keyLabel = ObsidianMenuSkin.NewLabel(badge.rectTransform, "Key " + key, key);
            ObsidianMenuSkin.SetText(keyLabel, badge.rectTransform, new Vector2(3f, 1f), new Vector2(32f, 28f),
                21f, gold, TextAlignmentOptions.Center, FontStyles.Bold);
        }

        private static Image CreatePlate(RectTransform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing && existing.TryGetComponent<Image>(out var found))
                return found;
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.raycastTarget = false;
            ObsidianMenuSkin.UsePlate(image);
            image.pixelsPerUnitMultiplier = .9f;
            return image;
        }

        private static void SetRect(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        void Update()
        {
            if (playerCombat == null)
            {
                playerCombat = FindFirstObjectByType<PlayerCombat>();
                if (playerCombat != null) BindToCharacter(playerCombat);
                return;
            }

            // ── Skill 1 (Z) ──────────────────────────────────────────────
            float s1Remain = playerCombat.GetNextSkill1Time() - Time.time;
            if (s1Remain > 0f)
            {
                if (isSkill1Ready)
                {
                    isSkill1Ready = false;
                    SetSkill1Ready(false);
                }
                if (skill1CooldownOverlay != null && skill1Cooldown > 0f)
                    skill1CooldownOverlay.fillAmount = s1Remain / skill1Cooldown;
                if (skill1CooldownText != null)
                    skill1CooldownText.text = s1Remain.ToString("F1") + "s";
            }
            else
            {
                if (!isSkill1Ready)
                {
                    isSkill1Ready = true;
                    SetSkill1Ready(true);
                }
            }

            // ── Skill 2 (X) ──────────────────────────────────────────────
            float s2Remain = playerCombat.GetNextSkill2Time() - Time.time;
            if (s2Remain > 0f)
            {
                if (isSkill2Ready)
                {
                    isSkill2Ready = false;
                    SetSkill2Ready(false);
                }
                if (skill2CooldownOverlay != null && skill2Cooldown > 0f)
                    skill2CooldownOverlay.fillAmount = s2Remain / skill2Cooldown;
                if (skill2CooldownText != null)
                    skill2CooldownText.text = s2Remain.ToString("F1") + "s";
            }
            else
            {
                if (!isSkill2Ready)
                {
                    isSkill2Ready = true;
                    SetSkill2Ready(true);
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────
        void SetSkill1Ready(bool ready)
        {
            // Tint ảnh nền: sẵn sàng = màu gốc, hồi chiêu = tối đi
            if (skill1IconBG != null)
                skill1IconBG.color = ready ? readyTint : cooldownTint;

            // Overlay
            if (skill1CooldownOverlay != null)
            {
                skill1CooldownOverlay.fillAmount = ready ? 0f : 1f;
                skill1CooldownOverlay.gameObject.SetActive(!ready);
            }

            // Text đếm ngược
            if (skill1CooldownText != null)
            {
                skill1CooldownText.gameObject.SetActive(!ready);
                if (ready) skill1CooldownText.text = "";
            }
        }

        void SetSkill2Ready(bool ready)
        {
            if (skill2IconBG != null)
                skill2IconBG.color = ready ? readyTint : cooldownTint;

            if (skill2CooldownOverlay != null)
            {
                skill2CooldownOverlay.fillAmount = ready ? 0f : 1f;
                skill2CooldownOverlay.gameObject.SetActive(!ready);
            }

            if (skill2CooldownText != null)
            {
                skill2CooldownText.gameObject.SetActive(!ready);
                if (ready) skill2CooldownText.text = "";
            }
        }
    }
}
