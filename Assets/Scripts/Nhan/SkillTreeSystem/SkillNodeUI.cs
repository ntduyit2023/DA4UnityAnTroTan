using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace Nhan
{
    [AddComponentMenu("Game/Skill Node UI")]
    public class SkillNodeUI : MonoBehaviour, IPointerClickHandler
    {
        [Header("=== ĐỊNH DANH NODE ===")]
        public SkillNodeId nodeId;

        [Header("=== THÀNH PHẦN UI THAM CHIẾU ===")]
        public Image iconImage;
        public Image borderImage;
        public Image lockOverlayImage;
        public GameObject lockIconGO;
        public Image selectionHighlightImage;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI costText;
        public TextMeshProUGUI levelText;

        [Header("=== CÀI ĐẶT TEXT TÊN SKILL ===")]
        [Tooltip("Nếu tích chọn, script sẽ tự động ép cỡ chữ theo min/max. Nếu bỏ chọn (mặc định), script giữ nguyên toàn bộ cài đặt cỡ chữ, màu sắc bạn chỉnh trên Prefab / Inspector.")]
        public bool overrideNameTextFormatting = false;
        public bool enableNameAutoSizing = true;
        public float minFontSize = 9.5f;
        public float maxFontSize = 13f;

        [Header("=== CÀI ĐẶT OVERLAY KHÓA ===")]
        [Tooltip("Bật/tắt lớp phủ làm tối ô. Mặc định là false để ô hiển thị tinh tế, sạch đẹp qua màu icon và viền.")]
        public bool useLockOverlay = false;

        [Header("=== CÀI ĐẶT MÀU SẮC TRẠNG THÁI ===")]
        public Color unlockedColor = Color.white;
        public Color availableColor = new Color(0.95f, 0.95f, 0.95f, 1f);
        public Color lockedColor = new Color(0.60f, 0.60f, 0.65f, 0.85f);
        public Color elementSealedColor = new Color(0.35f, 0.25f, 0.25f, 0.65f);
        public Color unlockedBorderColor = new Color(1.0f, 0.84f, 0.0f, 1f);
        public Color availableBorderColor = new Color(0.2f, 0.8f, 1f, 1f);
        public Color lockedBorderColor = new Color(0.45f, 0.45f, 0.5f, 0.65f);
        public Color elementSealedBorderColor = new Color(0.45f, 0.2f, 0.2f, 0.65f);

        private SkillTreeUI _parentUI;
        private SkillNodeDef _nodeDef;

        void Awake()
        {
            // Tự động phân giải nodeId chính xác 100% theo tên GameObject Visual_<SkillNodeId>
            if (gameObject.name.StartsWith("Visual_"))
            {
                string rawId = gameObject.name.Substring("Visual_".Length);
                if (System.Enum.TryParse<SkillNodeId>(rawId, true, out var parsedId))
                {
                    nodeId = parsedId;
                }
            }

            AutoBindComponents();

            Image rootImg = GetComponent<Image>();
            if (rootImg != null)
            {
                rootImg.raycastTarget = true;
            }

            // Đảm bảo lockOverlayImage không chắn tia Raycast bắt sự kiện nhấp chuột
            if (lockOverlayImage != null)
            {
                lockOverlayImage.raycastTarget = false;
            }
            if (iconImage != null)
            {
                iconImage.raycastTarget = false;
            }

            Button btn = GetComponent<Button>();
            if (btn == null)
            {
                btn = gameObject.AddComponent<Button>();
            }
            btn.onClick.RemoveListener(OnNodeClicked);
            btn.onClick.AddListener(OnNodeClicked);
        }

        [ContextMenu("Tự Động Bắt Thành Phần Con")]
        public void AutoBindComponents()
        {
            if (iconImage == null)
            {
                Transform t = transform.Find("Icon_Skill") ?? transform.Find("Icon");
                if (t != null) iconImage = t.GetComponent<Image>();

                if (iconImage == null)
                {
                    var allImgs = GetComponentsInChildren<Image>(true);
                    foreach (var img in allImgs)
                    {
                        if (img.gameObject == gameObject) continue;
                        string n = img.name.ToLower();
                        if (n.Contains("icon") || n.Contains("skill") || n.Contains("sprite"))
                        {
                            iconImage = img;
                            break;
                        }
                    }
                    if (iconImage == null)
                    {
                        foreach (var img in allImgs)
                        {
                            if (img.gameObject != gameObject && !img.name.ToLower().Contains("border") && !img.name.ToLower().Contains("lock") && !img.name.ToLower().Contains("badge"))
                            {
                                iconImage = img;
                                break;
                            }
                        }
                    }
                }
            }

            if (borderImage == null)
            {
                Transform t = transform.Find("Border") ?? transform.Find("Border_Glow");
                if (t != null) borderImage = t.GetComponent<Image>();
            }

            if (lockOverlayImage == null)
            {
                Transform t = transform.Find("Lock_Overlay") ?? transform.Find("LockOverlay");
                if (t != null) lockOverlayImage = t.GetComponent<Image>();
            }

            if (selectionHighlightImage == null)
            {
                Transform t = transform.Find("Selected_Highlight") ?? transform.Find("Highlight") ?? transform.Find("Selection") ?? transform.Find("Border_Glow");
                if (t != null && t != (borderImage != null ? borderImage.transform : null))
                {
                    selectionHighlightImage = t.GetComponent<Image>();
                }
            }

            if (costText == null)
            {
                Transform t = transform.Find("Status_Badge/Text_Status") ?? transform.Find("Text_Status") ?? transform.Find("Text_Cost") ?? transform.Find("Cost");
                if (t != null)
                {
                    costText = t.GetComponent<TextMeshProUGUI>();
                }
            }

            if (levelText == null)
            {
                Transform t = transform.Find("Badge_Level") ?? transform.Find("Text_Level");
                if (t != null)
                {
                    levelText = t.GetComponent<TextMeshProUGUI>() ?? t.GetComponentInChildren<TextMeshProUGUI>();
                }
            }

            if (nameText == null)
            {
                Transform t = transform.Find("Text_Name") ?? transform.Find("Name") ?? transform.Find("NameText");
                if (t != null)
                {
                    nameText = t.GetComponent<TextMeshProUGUI>();
                }
                else
                {
                    var allTMPs = GetComponentsInChildren<TextMeshProUGUI>(true);
                    foreach (var tmp in allTMPs)
                    {
                        if (tmp != levelText && tmp != costText)
                        {
                            nameText = tmp;
                            break;
                        }
                    }
                }
            }
        }

        public Image GetIconImage()
        {
            if (iconImage != null && iconImage.sprite != null) return iconImage;
            AutoBindComponents();
            if (iconImage != null && iconImage.sprite != null) return iconImage;

            var allImgs = GetComponentsInChildren<Image>(true);
            foreach (var img in allImgs)
            {
                if (img.gameObject != gameObject && img.sprite != null && img != borderImage && img != lockOverlayImage)
                {
                    iconImage = img;
                    return iconImage;
                }
            }
            return iconImage;
        }

        void Start()
        {
            if (nameText == null) AutoBindComponents();
            if (SkillTreeManager.Instance != null)
            {
                _nodeDef = SkillTreeManager.Instance.GetNodeDef(nodeId);
                if (nameText != null && !string.IsNullOrEmpty(_nodeDef.displayName))
                {
                    nameText.text = _nodeDef.displayName;
                }
            }
            UpdateVisualState();
        }

        public void Init(SkillTreeUI parentUI)
        {
            _parentUI = parentUI;
            AutoBindComponents();

            _nodeDef = SkillTreeManager.Instance?.GetNodeDef(nodeId) ?? default;

            if (nameText != null && !string.IsNullOrEmpty(_nodeDef.displayName))
                nameText.text = _nodeDef.displayName;

            SetSelected(false);
            UpdateVisualState();
        }

        public void UpdateVisualState()
        {
            if (SkillTreeManager.Instance == null) return;

            if (nameText == null)
            {
                Transform t = transform.Find("Text_Name") ?? transform.Find("Name");
                if (t != null) nameText = t.GetComponent<TextMeshProUGUI>();
            }

            if (string.IsNullOrEmpty(_nodeDef.displayName))
            {
                _nodeDef = SkillTreeManager.Instance.GetNodeDef(nodeId);
            }

            if (nameText != null && !string.IsNullOrEmpty(_nodeDef.displayName))
            {
                nameText.text = _nodeDef.displayName;

                if (overrideNameTextFormatting)
                {
                    nameText.enableAutoSizing = enableNameAutoSizing;
                    nameText.fontSizeMin = minFontSize;
                    nameText.fontSizeMax = maxFontSize;
                    nameText.alignment = TextAlignmentOptions.Center;
                    nameText.overflowMode = TextOverflowModes.Ellipsis;
                }
                else
                {
                    // Tự động căn chỉnh cỡ chữ vừa vặn hoàn hảo theo kích thước khung thẻ
                    nameText.enableAutoSizing = true;
                    var rt = GetComponent<RectTransform>();
                    float h = rt != null ? rt.rect.height : 100f;
                    if (h > 110f)
                    {
                        // Thẻ Chiến Đấu / Sinh Tồn (223 x 142)
                        nameText.fontSizeMin = 9.5f;
                        nameText.fontSizeMax = 16f;
                    }
                    else
                    {
                        // Thẻ Nguyên Tố (185 x 98)
                        nameText.fontSizeMin = 7.5f;
                        nameText.fontSizeMax = 13.5f;
                    }
                    nameText.alignment = TextAlignmentOptions.Center;
                    nameText.overflowMode = TextOverflowModes.Ellipsis;
                }
            }

            bool isUnlocked = SkillTreeManager.Instance.IsNodeUnlocked(nodeId);
            var blockReason = SkillTreeManager.Instance.GetElementBlockReason(nodeId);
            bool isBlockedByElement = (blockReason != SkillTreeManager.ElementBlockReason.None);
            bool arePrereqsMet = SkillTreeManager.Instance.ArePrerequisitesMet(nodeId);
            bool canAfford = SkillTreeManager.Instance.CanUnlock(nodeId);

            if (isUnlocked)
            {
                if (iconImage != null) iconImage.color = unlockedColor;
                if (borderImage != null) borderImage.color = unlockedBorderColor;
                if (nameText != null) nameText.color = Color.white;
                if (lockIconGO != null) lockIconGO.SetActive(false);
                if (lockOverlayImage != null) lockOverlayImage.gameObject.SetActive(false);
                if (costText != null) costText.text = "<color=#00FF88>Đã mở</color>";
                if (levelText != null)
                {
                    levelText.gameObject.SetActive(true);
                    levelText.text = "1/1";
                }
            }
            else if (isBlockedByElement)
            {
                // Bị phong ấn do đã chọn hệ nguyên tố khác hoặc lớp nhân vật không tương thích
                if (iconImage != null) iconImage.color = elementSealedColor;
                if (borderImage != null) borderImage.color = elementSealedBorderColor;
                if (nameText != null) nameText.color = new Color(0.6f, 0.35f, 0.35f, 0.6f);
                if (lockIconGO != null) lockIconGO.SetActive(true);

                if (lockOverlayImage != null)
                {
                    if (useLockOverlay)
                    {
                        lockOverlayImage.gameObject.SetActive(true);
                        lockOverlayImage.color = new Color(0.35f, 0.05f, 0.05f, 0.35f);
                    }
                    else
                    {
                        lockOverlayImage.gameObject.SetActive(false);
                    }
                }

                if (costText != null)
                {
                    costText.text = (blockReason == SkillTreeManager.ElementBlockReason.IncompatibleWithClass)
                        ? "<color=#888888>Không hợp</color>"
                        : "<color=#FF4444>Khóa hệ</color>";
                }
                if (levelText != null)
                {
                    levelText.gameObject.SetActive(true);
                    levelText.text = "0/1";
                }
            }
            else if (arePrereqsMet)
            {
                // Đủ điều kiện để học
                if (iconImage != null) iconImage.color = availableColor;
                if (borderImage != null) borderImage.color = canAfford ? availableBorderColor : lockedBorderColor;
                if (nameText != null) nameText.color = Color.white;
                if (lockIconGO != null) lockIconGO.SetActive(false);
                if (lockOverlayImage != null) lockOverlayImage.gameObject.SetActive(false);
                if (costText != null)
                {
                    string colorHex = canAfford ? "#FFCC00" : "#FF5555";
                    costText.text = $"<color={colorHex}>{_nodeDef.keyCost} chìa khóa</color>";
                }
                if (levelText != null)
                {
                    levelText.gameObject.SetActive(true);
                    levelText.text = "0/1";
                }
            }
            else
            {
                // Chưa mở do chưa học các node phía trước (Làm tối icon nhẹ nhàng, viền xám tro, chữ mờ tinh tế)
                if (iconImage != null) iconImage.color = lockedColor;
                if (borderImage != null) borderImage.color = lockedBorderColor;
                if (nameText != null) nameText.color = new Color(0.55f, 0.6f, 0.65f, 0.65f);
                if (lockIconGO != null) lockIconGO.SetActive(true);

                if (lockOverlayImage != null)
                {
                    if (useLockOverlay)
                    {
                        lockOverlayImage.gameObject.SetActive(true);
                        lockOverlayImage.color = new Color(0f, 0f, 0f, 0.35f);
                    }
                    else
                    {
                        lockOverlayImage.gameObject.SetActive(false);
                    }
                }

                if (costText != null) costText.text = "<color=#888888>Chưa mở</color>";
                if (levelText != null) levelText.text = "0/1";
            }
            if (gameObject.name.StartsWith("Visual_"))
                SkillTreeObsidian.StyleNode(this, isUnlocked, blockReason, arePrereqsMet, canAfford);
        }

        public void SetSelected(bool selected)
        {
            if (selectionHighlightImage != null)
            {
                selectionHighlightImage.gameObject.SetActive(selected);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            OnNodeClicked();
        }

        private void OnNodeClicked()
        {
            if (_parentUI == null)
            {
                _parentUI = GetComponentInParent<SkillTreeUI>();
            }

            if (_parentUI != null)
            {
                _parentUI.SelectNode(this);
            }
            else
            {
                Debug.LogWarning($"[SkillNodeUI] Không tìm thấy SkillTreeUI cha cho node {nodeId}!");
            }
        }
    }
}
