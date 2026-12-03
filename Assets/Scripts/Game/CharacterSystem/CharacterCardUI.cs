using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace Game.CharacterSystem
{
    /// <summary>
    /// CharacterCardUI — Hiển thị thông tin 1 nhân vật trong panel chọn nhân vật.
    /// Mỗi card hiển thị: icon, tên, HP bar, Mana bar, skill icons.
    ///
    /// GẮN VÀO: Mỗi GameObject "CharacterCard" con trong CharacterSelectionPanel.
    /// </summary>
    public class CharacterCardUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("=== UI ELEMENTS ===")]
        [Tooltip("Ảnh avatar nhân vật (ô đen lớn trong card)")]
        public Image characterIcon;

        [Tooltip("Text tên nhân vật")]
        public TextMeshProUGUI nameText;

        [Tooltip("Text mô tả nhân vật")]
        public TextMeshProUGUI descriptionText;

        [Tooltip("Fill của thanh máu (Image, Filled hoặc Scale X)")]
        public Image healthFill;

        [Tooltip("Fill của thanh Mana (Image, Filled hoặc Scale X)")]
        public Image manaFill;

        [Tooltip("Text máu (vd: 90/100)")]
        public TextMeshProUGUI healthText;

        [Tooltip("Text mana (vd: 40/50)")]
        public TextMeshProUGUI manaText;

        [Tooltip("Icon skill 1")]
        public Image skill1Icon;

        [Tooltip("Icon skill 2")]
        public Image skill2Icon;

        [Header("=== TRẠNG THÁI CARD ===")]
        [Tooltip("Border highlight khi card này đang được chọn")]
        public GameObject selectedBorder;

        [Tooltip("Overlay tối khi nhân vật bị khóa")]
        public GameObject lockedOverlay;

        [Tooltip("Text điều kiện mở khóa")]
        public TextMeshProUGUI lockConditionText;

        [Tooltip("Overlay khi nhân vật đang active (tag 'ACTIVE')")]
        public GameObject activeBadge;

        [Header("=== COLORS ===")]
        public Color healthColor  = new Color(0.85f, 0.12f, 0.12f, 1f);
        public Color manaColor    = new Color(0.18f, 0.52f, 1.00f, 1f);
        public Color deadColor    = new Color(0.4f, 0.4f, 0.4f, 1f);

        // ─── Runtime ──────────────────────────────────────────────────────
        private CharacterSlot _slot;
        private bool _isSelected = false;

        // ─────────────────────────────────────────────────────────────────

        /// <summary>Gán dữ liệu slot cho card này và cập nhật UI.</summary>
        public void Setup(CharacterSlot slot, bool isCurrentActive)
        {
            _slot = slot;
            if (slot == null) return;

            CharacterData data         = slot.data;
            CharacterRuntimeState state = slot.runtimeState;

            // ─── Icon & Tên ─────────────────────────────────────────────
            if (characterIcon != null && data.icon != null)
                characterIcon.sprite = data.icon;

            if (nameText != null)
                nameText.text = data.displayName;

            if (descriptionText != null)
                descriptionText.text = data.description;

            // ─── Thanh máu & Sức mạnh (Dame) ─────────────────────────────────
            if (state != null)
            {
                float hpRatio   = (float)state.currentHealth / Mathf.Max(1, data.maxHealth);
                
                // Quy đổi tỉ lệ sát thương tương tự như PlayerHUD
                int maxDamageDisplay = 100;
                float damageRatio = (float)state.currentDamage / maxDamageDisplay;

                if (healthFill != null)
                    healthFill.transform.localScale = new Vector3(Mathf.Clamp01(hpRatio), 1f, 1f);
                if (manaFill != null)
                    manaFill.transform.localScale   = new Vector3(Mathf.Clamp01(damageRatio), 1f, 1f);

                if (healthText != null)
                    healthText.text = $"{state.currentHealth} / {data.maxHealth}";
                if (manaText != null)
                    manaText.text   = $"Tấn công: {state.currentDamage}";

                // Màu xám nếu chết
                if (state.isDead)
                {
                    if (healthFill != null) healthFill.color = deadColor;
                    if (manaFill   != null) manaFill.color   = deadColor;
                }
                else
                {
                    if (healthFill != null) healthFill.color = healthColor;
                    if (manaFill   != null) manaFill.color   = manaColor;
                }
            }

            // ─── Skill Icons ─────────────────────────────────────────────
            if (skill1Icon != null && data.skill1Icon != null)
                skill1Icon.sprite = data.skill1Icon;
            if (skill2Icon != null && data.skill2Icon != null)
                skill2Icon.sprite = data.skill2Icon;

            // ─── Trạng thái khóa ─────────────────────────────────────────
            bool locked = !data.isUnlocked || (state != null && state.isDead);
            if (lockedOverlay != null)
                lockedOverlay.SetActive(locked);
            if (lockConditionText != null)
                lockConditionText.text = locked ? data.unlockCondition : "";

            // ─── Active Badge ─────────────────────────────────────────────
            if (activeBadge != null)
                activeBadge.SetActive(isCurrentActive);

            // ─── Thiết lập pivot cho fill bars ───────────────────────────
            SetPivotLeft(healthFill);
            SetPivotLeft(manaFill);

            SetSelected(false);
        }

        /// <summary>Đổi trạng thái được chọn/bỏ chọn của card.</summary>
        public void SetSelected(bool selected)
        {
            _isSelected = selected;
            if (selectedBorder != null)
                selectedBorder.SetActive(selected);
        }

        /// <summary>Nhân vật của card này có thể chọn được không?</summary>
        public bool IsSelectable()
        {
            if (_slot == null || _slot.data == null) return false;
            return _slot.data.isUnlocked && _slot.IsAlive;
        }

        /// <summary>Character ID của nhân vật trong card này.</summary>
        public string GetCharacterId() => _slot?.data?.characterId ?? "";

        private void SetPivotLeft(Image img)
        {
            if (img == null) return;
            var rt = img.GetComponent<RectTransform>();
            if (rt != null) rt.pivot = new Vector2(0f, 0.5f);
        }

        // ─── Hover Events (Di chuột qua hiện viền xanh) ────────────────────
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (selectedBorder != null)
                selectedBorder.SetActive(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            // Tắt viền xanh đi nếu card này KHÔNG phải card đang được click chọn
            if (selectedBorder != null && !_isSelected)
                selectedBorder.SetActive(false);
        }
    }
}
