using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game.CharacterSystem;

namespace Nhan
{
    /// <summary>
    /// ====================================================================================
    /// SCRIPT QUẢN LÝ GIAO DIỆN BẢNG CÂY KỸ NĂNG (SKILL TREE UI)
    /// ====================================================================================
    /// - Quản lý mở/đóng Canvas SkillTreePanelNew bằng phím 'T' hoặc nút X.
    /// - Quản lý 32 node kỹ năng chia thành 3 nhánh lớn (Nguyên Tố, Chiến Đấu, Sinh Tồn).
    /// - Đồng bộ DetailPanel bên phải (Preview icon 80x80, tên, loại, mô tả, cấp, giá, nút nâng cấp).
    /// - Tự động quét và liên kết các node và thành phần giao diện.
    /// ====================================================================================
    /// </summary>
    [AddComponentMenu("Game/Skill Tree UI")]
    public class SkillTreeUI : MonoBehaviour
    {
        [Header("=== PHÍM TẮT MỞ/ĐÓNG BẢNG ===")]
        public KeyCode toggleKey = KeyCode.T;
        public bool pauseGameWhenOpen = false;

        [Header("=== PANEL THÀNH PHẦN GIAO DIỆN ===")]
        public GameObject mainPanel;
        public TextMeshProUGUI keyCountText;
        public Button closeButton;
        public Button resetButton; // Nút Tẩy Tủy
        public Image activeCharacterIcon;
        public TextMeshProUGUI activeCharacterNameText;

        [Header("=== QUẢN LÝ TAB (3 NHÁNH: NGUYÊN TỐ, CHIẾN ĐẤU, SINH TỒN) ===")]
        public Button tab0ElementalBtn;
        public Button tab1CombatBtn;
        public Button tab2SurvivalBtn;

        public GameObject pageElemental;
        public GameObject pageCombat;
        public GameObject pageSurvival;

        public TextMeshProUGUI branchHeadingText; // "HỆ NGUYÊN TỐ", "HỆ CHIẾN ĐẤU", "HỆ SINH TỒN"

        [Header("=== DANH SÁCH 32 Ô NODE KỸ NĂNG ===")]
        public List<SkillNodeUI> nodeUIList = new List<SkillNodeUI>();

        [Header("=== DANH SÁCH ĐƯỜNG NỐI KỸ NĂNG (CONNECTORS) ===")]
        public List<Duy.SkillTreeConnector> connectorList = new List<Duy.SkillTreeConnector>();

        [Header("=== PANEL CHI TIẾT KỸ NĂNG ĐƯỢC CHỌN ===")]
        public Image previewIconImage;
        public TextMeshProUGUI detailTitleText;
        public TextMeshProUGUI detailTypeText;
        public TextMeshProUGUI detailDescText;
        public TextMeshProUGUI detailLevelText;
        public TextMeshProUGUI detailCostText;
        public Button upgradeButton;
        public TextMeshProUGUI upgradeButtonText;

        private bool _isOpen = false;
        private CanvasGroup _canvasGroup;
        private SkillNodeUI _currentlySelectedNode;
        private int _currentTabIndex = 0;

        void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
            {
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            AutoBindComponents();

            if (closeButton != null)
                closeButton.onClick.AddListener(ClosePanel);

            if (upgradeButton != null)
                upgradeButton.onClick.AddListener(OnUpgradeButtonClicked);
                
            if (resetButton != null)
                resetButton.onClick.AddListener(OnResetButtonClicked);

            if (tab0ElementalBtn != null)
            {
                tab0ElementalBtn.onClick.RemoveAllListeners();
                tab0ElementalBtn.onClick.AddListener(() => { SwitchTab(0); Game.Audio.GameSFX.PlaySkillTabClick(); });
                var txt = tab0ElementalBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null) txt.text = "NGUYÊN TỐ";
            }
            if (tab1CombatBtn != null)
            {
                tab1CombatBtn.onClick.RemoveAllListeners();
                tab1CombatBtn.onClick.AddListener(() => { SwitchTab(1); Game.Audio.GameSFX.PlaySkillTabClick(); });
                var txt = tab1CombatBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null) txt.text = "CHIẾN ĐẤU";
            }
            if (tab2SurvivalBtn != null)
            {
                tab2SurvivalBtn.onClick.RemoveAllListeners();
                tab2SurvivalBtn.onClick.AddListener(() => { SwitchTab(2); Game.Audio.GameSFX.PlaySkillTabClick(); });
                var txt = tab2SurvivalBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null) txt.text = "SINH TỒN";
            }

            AutoScanNodes();
            _obsidianSkin = transform.Find("SkinRemaster_2026") ?? FindChildFuzzy(transform, "SkinRemaster_2026");
            SkillTreeObsidian.Apply(_obsidianSkin);
        }

        private Transform _obsidianSkin;

        [ContextMenu("Tự Động Bắt Liên Kết (Auto Bind)")]
        public void AutoBindComponents()
        {
            if (mainPanel == null) mainPanel = gameObject;

            Transform skinRemaster = transform.Find("SkinRemaster_2026") ?? FindChildFuzzy(transform, "SkinRemaster_2026");
            if (skinRemaster != null)
            {
                if (tab0ElementalBtn == null)
                {
                    Transform t = skinRemaster.Find("Tab_0") ?? FindChildFuzzy(skinRemaster, "Tab_0");
                    if (t != null) tab0ElementalBtn = t.GetComponent<Button>();
                }
                if (tab1CombatBtn == null)
                {
                    Transform t = skinRemaster.Find("Tab_1") ?? FindChildFuzzy(skinRemaster, "Tab_1");
                    if (t != null) tab1CombatBtn = t.GetComponent<Button>();
                }
                if (tab2SurvivalBtn == null)
                {
                    Transform t = skinRemaster.Find("Tab_2") ?? FindChildFuzzy(skinRemaster, "Tab_2");
                    if (t != null) tab2SurvivalBtn = t.GetComponent<Button>();
                }

                Transform leftContainer = skinRemaster.Find("Left_Container") ?? FindChildFuzzy(skinRemaster, "Left_Container");
                if (leftContainer != null)
                {
                    if (pageElemental == null)
                    {
                        Transform t = leftContainer.Find("Page_Elemental") ?? FindChildFuzzy(leftContainer, "Page_Elemental");
                        if (t != null) pageElemental = t.gameObject;
                    }
                    if (pageCombat == null)
                    {
                        Transform t = leftContainer.Find("Page_Combat") ?? FindChildFuzzy(leftContainer, "Page_Combat");
                        if (t != null) pageCombat = t.gameObject;
                    }
                    if (pageSurvival == null)
                    {
                        Transform t = leftContainer.Find("Page_Survival") ?? FindChildFuzzy(leftContainer, "Page_Survival");
                        if (t != null) pageSurvival = t.gameObject;
                    }
                    if (branchHeadingText == null)
                    {
                        Transform t = leftContainer.Find("BranchHeading") ?? FindChildFuzzy(leftContainer, "BranchHeading");
                        if (t != null) branchHeadingText = t.GetComponent<TextMeshProUGUI>();
                    }
                }

                if (closeButton == null)
                {
                    Transform btnClose = skinRemaster.Find("Button_Close") ?? FindChildFuzzy(skinRemaster, "Button_Close");
                    if (btnClose != null) closeButton = btnClose.GetComponent<Button>();
                }

                if (resetButton == null)
                {
                    Transform btnReset = skinRemaster.Find("Status_Footer/Btn_Reset") ?? FindChildFuzzy(skinRemaster, "Btn_Reset");
                    if (btnReset != null) resetButton = btnReset.GetComponent<Button>();
                }
            }

            if (closeButton == null)
            {
                Transform btnT = transform.Find("Button_Close") ?? transform.Find("Header/Button_Close");
                if (btnT != null) closeButton = btnT.GetComponent<Button>();
            }
            
            // Tìm nút Reset
            if (resetButton == null)
            {
                Transform btnResetT = transform.Find("Btn_Reset") 
                    ?? transform.Find("Button_Reset") 
                    ?? transform.Find("Header/Btn_Reset") 
                    ?? FindChildFuzzy(transform, "Btn_Reset");
                if (btnResetT != null) resetButton = btnResetT.GetComponent<Button>();
            }

            // Tìm Panel DetailPanel (ưu tiên Detail_Container trong SkinRemaster)
            Transform detailTrans = (skinRemaster != null ? skinRemaster.Find("Detail_Container") : null)
                ?? transform.Find("Workspace/DetailPanel") 
                ?? transform.Find("DetailPanel");
            if (detailTrans != null)
            {
                if (previewIconImage == null)
                {
                    Transform t = detailTrans.Find("Preview_Icon") ?? detailTrans.Find("Icon_Preview") ?? detailTrans.Find("Preview");
                    if (t != null) previewIconImage = t.GetComponent<Image>();
                }
                if (detailTitleText == null)
                {
                    Transform t = detailTrans.Find("Text_SkillName") ?? detailTrans.Find("Title");
                    if (t != null) detailTitleText = t.GetComponent<TextMeshProUGUI>();
                }
                if (detailTypeText == null)
                {
                    Transform t = detailTrans.Find("Text_SkillType") ?? detailTrans.Find("Type");
                    if (t != null) detailTypeText = t.GetComponent<TextMeshProUGUI>();
                }
                if (detailDescText == null)
                {
                    Transform t = detailTrans.Find("Text_SkillDesc") 
                        ?? detailTrans.Find("Desc") 
                        ?? detailTrans.Find("Text_Desc")
                        ?? detailTrans.Find("Description")
                        ?? detailTrans.Find("Text_Description")
                        ?? FindChildFuzzy(detailTrans, "desc");
                    if (t != null) detailDescText = t.GetComponent<TextMeshProUGUI>();
                    
                    if (detailDescText == null)
                    {
                        Debug.LogWarning("[SkillTreeUI] KHÔNG TÌM THẤY detailDescText trong DetailPanel! " +
                            "Hãy tạo một TextMeshProUGUI tên 'Text_SkillDesc' bên trong DetailPanel.");
                    }
                }
                if (detailLevelText == null)
                {
                    Transform t = detailTrans.Find("Text_SkillLevel") ?? detailTrans.Find("Level");
                    if (t != null) detailLevelText = t.GetComponent<TextMeshProUGUI>();
                }
                if (detailCostText == null)
                {
                    Transform t = detailTrans.Find("Text_SkillCost") ?? detailTrans.Find("Cost");
                    if (t != null) detailCostText = t.GetComponent<TextMeshProUGUI>();
                }
                if (upgradeButton == null)
                {
                    Transform t = detailTrans.Find("Button_Upgrade") ?? detailTrans.Find("UpgradeButton");
                    if (t != null) upgradeButton = t.GetComponent<Button>();
                }
                if (upgradeButton != null && upgradeButtonText == null)
                {
                    upgradeButtonText = upgradeButton.GetComponentInChildren<TextMeshProUGUI>();
                }
            }

            // Tìm Header (ưu tiên Header_Green trong SkinRemaster)
            Transform headerTrans = (skinRemaster != null ? skinRemaster.Find("Header_Green") : null)
                ?? transform.Find("Header");
            if (headerTrans != null)
            {
                if (keyCountText == null)
                {
                    Transform t = headerTrans.Find("Text_Keys") ?? headerTrans.Find("KeyCount");
                    if (t != null) keyCountText = t.GetComponent<TextMeshProUGUI>();
                }
                if (activeCharacterNameText == null)
                {
                    Transform t = headerTrans.Find("Character_Name") ?? headerTrans.Find("Text_CharName") ?? headerTrans.Find("CharName");
                    if (t != null) activeCharacterNameText = t.GetComponent<TextMeshProUGUI>();
                }
            }
        }

        [ContextMenu("Tự Động Quét Node (Auto Scan)")]
        public void AutoScanNodes()
        {
            var detectedNodes = new List<SkillNodeUI>();

            // 1. Quét ưu tiên các node Visual_ trong 3 page của SkinRemaster_2026
            List<GameObject> pages = new List<GameObject> { pageElemental, pageCombat, pageSurvival };
            foreach (var page in pages)
            {
                if (page == null) continue;
                for (int i = 0; i < page.transform.childCount; i++)
                {
                    Transform child = page.transform.GetChild(i);
                    if (child.name.StartsWith("Visual_"))
                    {
                        SkillNodeUI nodeUI = child.GetComponent<SkillNodeUI>();
                        if (nodeUI == null)
                        {
                            nodeUI = child.gameObject.AddComponent<SkillNodeUI>();
                        }

                        // Phân giải chính xác nodeId từ tên GameObject
                        string rawId = child.name.Substring("Visual_".Length);
                        if (System.Enum.TryParse<SkillNodeId>(rawId, true, out var parsedId))
                        {
                            nodeUI.nodeId = parsedId;
                        }

                        nodeUI.AutoBindComponents();
                        if (!detectedNodes.Contains(nodeUI))
                        {
                            detectedNodes.Add(nodeUI);
                        }
                    }
                }
            }

            // 2. Nếu không tìm thấy node Visual_ (fallback giao diện cũ)
            if (detectedNodes.Count == 0)
            {
                var foundNodes = GetComponentsInChildren<SkillNodeUI>(true);
                if (foundNodes != null && foundNodes.Length > 0)
                {
                    detectedNodes.AddRange(foundNodes);
                }
            }

            nodeUIList = detectedNodes;
            Debug.Log($"[SkillTreeUI] Tự động quét tìm thấy {nodeUIList.Count} node kỹ năng trong giao diện!");
        }

        void Start()
        {
            AutoBindComponents();
            AutoScanNodes();
            EnsureConnectorsCreated();

            if (SkillTreeManager.Instance != null)
            {
                SkillTreeManager.Instance.OnKeyCountChanged += UpdateKeyCountUI;
                SkillTreeManager.Instance.OnNodeUnlocked += OnNodeUnlockedCallback;
            }

            CharacterManager.OnCharacterSwitched += OnCharacterSwitchedHandler;

            foreach (var nodeUI in nodeUIList)
            {
                if (nodeUI != null)
                {
                    nodeUI.Init(this);
                }
            }

            // Đảm bảo khởi tạo ban đầu: kích hoạt Tab 0 (Nguyên Tố), tắt 2 tab còn lại
            SwitchTab(0);

            SetPanelVisibility(false);
            UpdateKeyCountUI(SkillTreeManager.Instance?.KeyCount ?? 0);
        }

        void OnDestroy()
        {
            if (SkillTreeManager.Instance != null)
            {
                SkillTreeManager.Instance.OnKeyCountChanged -= UpdateKeyCountUI;
                SkillTreeManager.Instance.OnNodeUnlocked -= OnNodeUnlockedCallback;
            }

            CharacterManager.OnCharacterSwitched -= OnCharacterSwitchedHandler;
        }

        private void OnCharacterSwitchedHandler(CharacterSlot slot)
        {
            if (_isOpen)
            {
                UpdateActiveCharacterDisplay();
                RefreshAllNodesVisual();
                UpdateKeyCountUI(SkillTreeManager.Instance?.KeyCount ?? 0);
                if (_currentlySelectedNode != null)
                    SelectNode(_currentlySelectedNode);
            }
        }

        void Update()
        {
            if (ReviveStonePickup.BlocksInput) return;
            if (Input.GetKeyDown(toggleKey))
            {
                TogglePanel();
            }
        }

        public void TogglePanel()
        {
            if (_isOpen)
                ClosePanel();
            else
                OpenPanel();
        }

        public void OpenPanel()
        {
            _isOpen = true;
            SetPanelVisibility(true);

            Game.Audio.GameSFX.PlaySkillBookOpen();

            UpdateActiveCharacterDisplay();

            // Luôn kích hoạt đúng tab hiện tại (chỉ hiện page của tab đó, tắt 2 tab còn lại)
            SwitchTab(_currentTabIndex);

            RefreshAllNodesVisual();
            UpdateKeyCountUI(SkillTreeManager.Instance?.KeyCount ?? 0);

            if (_currentlySelectedNode == null)
            {
                SelectDefaultNodeForCurrentTab();
            }
            else
            {
                SelectNode(_currentlySelectedNode);
            }

            if (pauseGameWhenOpen)
            {
                Time.timeScale = 0f;
            }
        }

        /// <summary>
        /// Chuyển đổi tab giữa 3 hệ: 0 = Nguyên Tố, 1 = Chiến Đấu, 2 = Sinh Tồn.
        /// Đảm bảo khi bấm tab nào thì CHỈ các node của tab đó xuất hiện.
        /// </summary>
        public void SwitchTab(int tabIndex)
        {
            _currentTabIndex = Mathf.Clamp(tabIndex, 0, 2);

            // 1. Chỉ bật duy nhất page tương ứng, tắt hoàn toàn 2 page còn lại
            if (pageElemental != null) pageElemental.SetActive(_currentTabIndex == 0);
            if (pageCombat != null) pageCombat.SetActive(_currentTabIndex == 1);
            if (pageSurvival != null) pageSurvival.SetActive(_currentTabIndex == 2);

            // 2. Cập nhật tiêu đề nhánh (BranchHeading)
            if (branchHeadingText != null)
            {
                switch (_currentTabIndex)
                {
                    case 0:
                        branchHeadingText.text = "HỆ NGUYÊN TỐ";
                        break;
                    case 1:
                        branchHeadingText.text = "HỆ CHIẾN ĐẤU";
                        break;
                    case 2:
                        branchHeadingText.text = "HỆ SINH TỒN";
                        break;
                }
            }

            // 3. Highlight tab button đang được chọn và làm mờ các tab còn lại
            UpdateTabVisuals(_currentTabIndex);

            // 4. Chọn node mặc định của tab mới mở để hiển thị Detail Panel
            SelectDefaultNodeForCurrentTab();
        }

        private void UpdateTabVisuals(int activeIndex)
        {
            SetSingleTabVisual(tab0ElementalBtn, activeIndex == 0);
            SetSingleTabVisual(tab1CombatBtn, activeIndex == 1);
            SetSingleTabVisual(tab2SurvivalBtn, activeIndex == 2);
        }

        private void SetSingleTabVisual(Button btn, bool isActive)
        {
            if (btn == null) return;
            if (_obsidianSkin && btn.transform.IsChildOf(_obsidianSkin))
            {
                SkillTreeObsidian.StyleTab(btn, isActive);
                return;
            }

            // Đổi màu và kiểu chữ trên Tab
            var label = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
            {
                label.color = isActive ? new Color(1f, 0.85f, 0.2f, 1f) : new Color(0.7f, 0.75f, 0.8f, 0.55f);
                label.fontStyle = isActive ? FontStyles.Bold : FontStyles.Normal;
            }

            // Đổi độ trong suốt của nền Tab
            var img = btn.GetComponent<Image>();
            if (img != null)
            {
                Color c = img.color;
                c.a = isActive ? 1f : 0.45f;
                img.color = c;
            }
        }

        private void SelectDefaultNodeForCurrentTab()
        {
            // Nếu node hiện tại vẫn đang active trong tab này thì giữ nguyên
            if (_currentlySelectedNode != null && _currentlySelectedNode.gameObject.activeInHierarchy)
            {
                UpdateDetailPanel(_currentlySelectedNode);
                return;
            }

            // Nếu node hiện tại bị ẩn (thuộc tab khác) -> Tự động chọn node đầu tiên của tab mới
            GameObject activePage = _currentTabIndex == 0 ? pageElemental : (_currentTabIndex == 1 ? pageCombat : pageSurvival);
            if (activePage != null)
            {
                var nodesInPage = activePage.GetComponentsInChildren<SkillNodeUI>(false);
                if (nodesInPage != null && nodesInPage.Length > 0)
                {
                    SelectNode(nodesInPage[0]);
                    return;
                }
            }
        }

        public void ClosePanel()
        {
            _isOpen = false;
            SetPanelVisibility(false);

            if (pauseGameWhenOpen)
            {
                Time.timeScale = 1f;
            }
        }

        private void UpdateActiveCharacterDisplay()
        {
            var charManager = CharacterManager.Instance;
            if (charManager != null && charManager.ActiveSlot != null && charManager.ActiveSlot.data != null)
            {
                string charName = charManager.ActiveSlot.data.displayName;
                if (activeCharacterNameText != null)
                {
                    activeCharacterNameText.text = $"Nhân vật: <color=#FFD700>{charName}</color>";
                }

                if (activeCharacterIcon != null && charManager.ActiveSlot.data.icon != null)
                {
                    activeCharacterIcon.sprite = charManager.ActiveSlot.data.icon;
                    activeCharacterIcon.gameObject.SetActive(true);
                }
            }
        }

        private void SetPanelVisibility(bool visible)
        {
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = visible ? 1f : 0f;
                _canvasGroup.interactable = visible;
                _canvasGroup.blocksRaycasts = visible;
            }

            if (mainPanel != null && mainPanel != gameObject)
            {
                mainPanel.SetActive(visible);
            }
        }

        public void SelectNode(SkillNodeUI selectedNode)
        {
            if (selectedNode == null) return;

            if (_currentlySelectedNode != null)
            {
                _currentlySelectedNode.SetSelected(false);
            }

            _currentlySelectedNode = selectedNode;
            _currentlySelectedNode.SetSelected(true);
            if (_isOpen) Game.Audio.GameSFX.PlaySkillTabClick();

            UpdateDetailPanel(_currentlySelectedNode);
        }

        private void UpdateDetailPanel(SkillNodeUI nodeUI)
        {
            if (SkillTreeManager.Instance == null || nodeUI == null) return;

            SkillNodeId nodeId = nodeUI.nodeId;
            SkillNodeDef def = SkillTreeManager.Instance.GetNodeDef(nodeId);
            bool isUnlocked = SkillTreeManager.Instance.IsNodeUnlocked(nodeId);
            var blockReason = SkillTreeManager.Instance.GetElementBlockReason(nodeId);
            bool isBlockedByElement = (blockReason != SkillTreeManager.ElementBlockReason.None);
            bool arePrereqsMet = SkillTreeManager.Instance.ArePrerequisitesMet(nodeId);
            bool canAfford = SkillTreeManager.Instance.CanUnlock(nodeId);

            // 1. Tự động tìm previewIconImage nếu chưa gán trong Inspector
            if (previewIconImage == null)
            {
                Transform detailTrans = FindChildFuzzy(transform, "DetailPanel") ?? FindChildFuzzy(transform, "Chi tiet") ?? FindChildFuzzy(transform, "Detail");
                if (detailTrans != null)
                {
                    var allImgs = detailTrans.GetComponentsInChildren<Image>(true);
                    foreach (var img in allImgs)
                    {
                        if (img.gameObject == detailTrans.gameObject) continue;
                        string n = img.name.ToLower();
                        if (n.Contains("preview") || n.Contains("icon") || n.Contains("image") || n.Contains("pic"))
                        {
                            previewIconImage = img;
                            break;
                        }
                    }
                    if (previewIconImage == null)
                    {
                        foreach (var img in allImgs)
                        {
                            if (img.gameObject != detailTrans.gameObject && !img.name.ToLower().Contains("bg") && !img.name.ToLower().Contains("button"))
                            {
                                previewIconImage = img;
                                break;
                            }
                        }
                    }
                }
            }

            // 2. Tìm sprite của node được chọn
            Sprite skillSprite = null;
            Image nodeIcon = nodeUI.GetIconImage();
            if (nodeIcon != null && nodeIcon.sprite != null)
            {
                skillSprite = nodeIcon.sprite;
            }
            else
            {
                var childImgs = nodeUI.GetComponentsInChildren<Image>(true);
                foreach (var img in childImgs)
                {
                    if (img.sprite != null && img.gameObject != nodeUI.gameObject)
                    {
                        skillSprite = img.sprite;
                        break;
                    }
                }
            }

            // 3. Hiển thị lên preview icon
            if (previewIconImage != null)
            {
                if (skillSprite != null)
                {
                    previewIconImage.sprite = skillSprite;
                    previewIconImage.color = Color.white;
                    previewIconImage.enabled = true;
                    previewIconImage.gameObject.SetActive(true);
                }
            }

            if (detailTitleText != null) detailTitleText.text = def.displayName;
            if (detailTypeText != null)
            {
                string typeAndStats = def.skillTypeName;
                if (def.bonuses != null && def.bonuses.Length > 0)
                {
                    typeAndStats += "\n<color=#AAAAAA>---------------------</color>";
                    foreach (var bonus in def.bonuses)
                    {
                        typeAndStats += "\n" + FormatBonusLine(bonus);
                    }
                }
                detailTypeText.text = typeAndStats;
            }
            if (detailDescText != null) detailDescText.text = def.description;

            if (detailLevelText != null)
            {
                if (isUnlocked)
                    detailLevelText.text = "Cấp độ: <color=#00FF88>1 / 1 (Tối đa)</color>";
                else if (blockReason == SkillTreeManager.ElementBlockReason.IncompatibleWithClass)
                    detailLevelText.text = "Cấp độ: <color=#FF4444>0 / 1 (Không phù hợp)</color>";
                else if (blockReason == SkillTreeManager.ElementBlockReason.OppositeElementChosen)
                    detailLevelText.text = "Cấp độ: <color=#FF4444>0 / 1 (Đã khóa hệ)</color>";
                else
                    detailLevelText.text = "Cấp độ: <color=#FFCC00>0 / 1</color>";
            }

            if (detailCostText != null)
            {
                if (isUnlocked)
                    detailCostText.text = "<color=#00FF88>Trạng thái: ĐÃ SỞ HỮU</color>";
                else if (blockReason == SkillTreeManager.ElementBlockReason.IncompatibleWithClass)
                    detailCostText.text = "<color=#FF4444>KHÔNG PHÙ HỢP: Nhân vật không thể học hệ này!</color>";
                else if (blockReason == SkillTreeManager.ElementBlockReason.OppositeElementChosen)
                    detailCostText.text = "<color=#FF4444>PHONG ẤN: Đã chọn hệ nguyên tố khác! Dùng Tẩy Tủy để đổi.</color>";
                else if (!arePrereqsMet)
                    detailCostText.text = "<color=#FFAA00>Yêu cầu: Học kỹ năng cấp trước</color>";
                else
                    detailCostText.text = $"Chi phí: <color=#FFCC00>{def.keyCost} Chìa Khóa</color>";
            }

            if (upgradeButton != null)
            {
                if (isUnlocked)
                {
                    upgradeButton.interactable = false;
                    if (upgradeButtonText != null) upgradeButtonText.text = "ĐÃ SỞ HỮU";
                }
                else if (blockReason == SkillTreeManager.ElementBlockReason.IncompatibleWithClass)
                {
                    upgradeButton.interactable = false;
                    if (upgradeButtonText != null) upgradeButtonText.text = "KHÔNG THỂ HỌC";
                }
                else if (blockReason == SkillTreeManager.ElementBlockReason.OppositeElementChosen)
                {
                    upgradeButton.interactable = false;
                    if (upgradeButtonText != null) upgradeButtonText.text = "BỊ PHONG ẤN";
                }
                else if (!arePrereqsMet)
                {
                    upgradeButton.interactable = false;
                    if (upgradeButtonText != null) upgradeButtonText.text = "CHƯA THỂ MỞ";
                }
                else
                {
                    upgradeButton.interactable = canAfford;
                    if (upgradeButtonText != null)
                        upgradeButtonText.text = canAfford ? "NÂNG CẤP" : "THIẾU CHÌA KHÓA";
                }
            }
        }

        private void OnUpgradeButtonClicked()
        {
            if (_currentlySelectedNode == null) return;
            if (SkillTreeManager.Instance == null) return;

            SkillNodeId nodeId = _currentlySelectedNode.nodeId;
            bool success = SkillTreeManager.Instance.UnlockNode(nodeId);

            if (success)
            {
                Game.Audio.GameSFX.PlaySkillUnlockSuccess();
                RefreshAllNodesVisual();
                SelectNode(_currentlySelectedNode);
            }
            else
            {
                Game.Audio.GameSFX.PlaySkillUnlockFail();
            }
        }

        private void OnResetButtonClicked()
        {
            if (SkillTreeManager.Instance == null) return;

            // Gọi logic Tẩy Tủy
            SkillTreeManager.Instance.ResetSkillTreeForCurrentCharacter();
            Game.Audio.GameSFX.PlaySkillRefund();

            // Cập nhật lại UI:
            // - Refresh lại toàn bộ icon
            RefreshAllNodesVisual();

            // - Update lại Detail Panel của node đang chọn
            if (_currentlySelectedNode != null)
            {
                SelectNode(_currentlySelectedNode);
            }
        }

        private void UpdateKeyCountUI(int keyCount)
        {
            if (keyCountText != null)
            {
                keyCountText.text = $"Chìa khóa: {keyCount}";
            }
        }

        private void OnNodeUnlockedCallback(SkillNodeId unlockedNodeId)
        {
            RefreshAllNodesVisual();
            if (_currentlySelectedNode != null)
            {
                UpdateDetailPanel(_currentlySelectedNode);
            }
        }

        public void RefreshAllNodesVisual()
        {
            foreach (var nodeUI in nodeUIList)
            {
                if (nodeUI != null)
                    nodeUI.UpdateVisualState();
            }

            UpdateElementalCategoryHeaders();
            RefreshAllConnectorsVisual();
        }

        private void UpdateElementalCategoryHeaders()
        {
            if (pageElemental == null || SkillTreeManager.Instance == null) return;

            string charId = SkillTreeManager.Instance.GetCurrentCharacterId();

            var elements = new (string childPrefix, ElementType el)[]
            {
                ("Element_BĂNG", ElementType.Ice),
                ("Element_LỬA", ElementType.Fire),
                ("Element_SÉT", ElementType.Lightning),
                ("Element_ĐỘC", ElementType.Poison)
            };

            foreach (var item in elements)
            {
                Transform headerT = pageElemental.transform.Find(item.childPrefix) 
                    ?? FindChildFuzzy(pageElemental.transform, item.childPrefix);
                if (headerT == null) continue;

                Transform statusT = headerT.Find("ElementStatus");
                if (statusT == null) continue;

                var tmp = statusT.GetComponent<TextMeshProUGUI>();
                if (tmp == null) continue;

                bool isAllowed = SkillTreeManager.Instance.IsElementAllowedForCharacter(item.el, charId);
                bool isLearned = SkillTreeManager.Instance.HasUnlockedElement(item.el, charId);

                if (!isAllowed)
                {
                    tmp.text = "<color=#888899>Không hợp</color>";
                }
                else if (isLearned)
                {
                    tmp.text = "<color=#00FF88>Đang luyện</color>";
                }
                else
                {
                    tmp.text = "<color=#FFCC00>Có thể chọn</color>";
                }
            }
        }

        public void RefreshAllConnectorsVisual()
        {
            if (connectorList == null || connectorList.Count == 0)
            {
                connectorList = new List<Duy.SkillTreeConnector>(GetComponentsInChildren<Duy.SkillTreeConnector>(true));
            }

            foreach (var conn in connectorList)
            {
                if (conn != null)
                    conn.UpdateVisualState();
            }
        }

        public void EnsureConnectorsCreated()
        {
            // Nếu đang dùng giao diện SkinRemaster_2026 (đã có Arrow hoặc không dùng Line tự động), bỏ qua
            Transform skinRemaster = transform.Find("SkinRemaster_2026") ?? FindChildFuzzy(transform, "SkinRemaster_2026");
            if (skinRemaster != null && skinRemaster.gameObject.activeInHierarchy)
            {
                return;
            }

            if (connectorList == null) connectorList = new List<Duy.SkillTreeConnector>();

            var existing = GetComponentsInChildren<Duy.SkillTreeConnector>(true);
            if (existing != null && existing.Length > 0)
            {
                connectorList = new List<Duy.SkillTreeConnector>(existing);
                RefreshAllConnectorsVisual();
                return;
            }

            if (nodeUIList == null || nodeUIList.Count == 0) AutoScanNodes();
            if (nodeUIList.Count == 0) return;

            var nodeDict = new Dictionary<SkillNodeId, SkillNodeUI>();
            foreach (var node in nodeUIList)
            {
                if (node != null && !nodeDict.ContainsKey(node.nodeId))
                    nodeDict.Add(node.nodeId, node);
            }

            var connections = new (SkillNodeId from, SkillNodeId to, Color glowColor)[]
            {
                // Băng
                (SkillNodeId.Ice_T1, SkillNodeId.Ice_T2, new Color(0.22f, 0.74f, 0.97f, 1f)),
                (SkillNodeId.Ice_T2, SkillNodeId.Ice_T3, new Color(0.22f, 0.74f, 0.97f, 1f)),
                (SkillNodeId.Ice_T3, SkillNodeId.Ice_Ult, new Color(0.22f, 0.74f, 0.97f, 1f)),
                // Lửa
                (SkillNodeId.Fire_T1, SkillNodeId.Fire_T2, new Color(0.98f, 0.57f, 0.24f, 1f)),
                (SkillNodeId.Fire_T2, SkillNodeId.Fire_T3, new Color(0.98f, 0.57f, 0.24f, 1f)),
                (SkillNodeId.Fire_T3, SkillNodeId.Fire_Ult, new Color(0.98f, 0.57f, 0.24f, 1f)),
                // Sấm
                (SkillNodeId.Light_T1, SkillNodeId.Light_T2, new Color(0.98f, 0.80f, 0.08f, 1f)),
                (SkillNodeId.Light_T2, SkillNodeId.Light_T3, new Color(0.98f, 0.80f, 0.08f, 1f)),
                (SkillNodeId.Light_T3, SkillNodeId.Light_Ult, new Color(0.98f, 0.80f, 0.08f, 1f)),
                // Độc
                (SkillNodeId.Poison_T1, SkillNodeId.Poison_T2, new Color(0.29f, 0.87f, 0.50f, 1f)),
                (SkillNodeId.Poison_T2, SkillNodeId.Poison_T3, new Color(0.29f, 0.87f, 0.50f, 1f)),
                (SkillNodeId.Poison_T3, SkillNodeId.Poison_Ult, new Color(0.29f, 0.87f, 0.50f, 1f)),

                // Chiến Đấu
                (SkillNodeId.Combat_Dmg1, SkillNodeId.Combat_Crit, new Color(0.97f, 0.44f, 0.44f, 1f)),
                (SkillNodeId.Combat_Crit, SkillNodeId.Combat_Pierce, new Color(0.97f, 0.44f, 0.44f, 1f)),
                (SkillNodeId.Combat_Pierce, SkillNodeId.Combat_Aim, new Color(0.97f, 0.44f, 0.44f, 1f)),
                (SkillNodeId.Combat_Aim, SkillNodeId.Combat_AtkSpeed, new Color(0.97f, 0.44f, 0.44f, 1f)),
                (SkillNodeId.Combat_AtkSpeed, SkillNodeId.Combat_Lifesteal, new Color(0.97f, 0.44f, 0.44f, 1f)),
                (SkillNodeId.Combat_Lifesteal, SkillNodeId.Combat_Bloodlust, new Color(0.97f, 0.44f, 0.44f, 1f)),
                (SkillNodeId.Combat_Bloodlust, SkillNodeId.Combat_Ult, new Color(1.0f, 0.80f, 0.20f, 1f)),

                // Sinh Tồn
                (SkillNodeId.Surv_HP1, SkillNodeId.Surv_Regen, new Color(0.20f, 0.83f, 0.60f, 1f)),
                (SkillNodeId.Surv_Regen, SkillNodeId.Surv_Dodge, new Color(0.20f, 0.83f, 0.60f, 1f)),
                (SkillNodeId.Surv_Dodge, SkillNodeId.Surv_Armor, new Color(0.20f, 0.83f, 0.60f, 1f)),
                (SkillNodeId.Surv_Armor, SkillNodeId.Surv_MoveSpeed, new Color(0.20f, 0.83f, 0.60f, 1f)),
                (SkillNodeId.Surv_MoveSpeed, SkillNodeId.Surv_Resist, new Color(0.20f, 0.83f, 0.60f, 1f)),
                (SkillNodeId.Surv_Resist, SkillNodeId.Surv_Shield, new Color(0.20f, 0.83f, 0.60f, 1f)),
                (SkillNodeId.Surv_Shield, SkillNodeId.Surv_Ult, new Color(1.0f, 0.85f, 0.25f, 1f)),
            };

            foreach (var conn in connections)
            {
                if (!nodeDict.ContainsKey(conn.from) || !nodeDict.ContainsKey(conn.to)) continue;
                SkillNodeUI fromUI = nodeDict[conn.from];
                SkillNodeUI toUI = nodeDict[conn.to];

                Transform parentBranch = fromUI.transform.parent;
                while (parentBranch != null && !parentBranch.name.ToLower().Contains("branch_") && parentBranch.parent != null && parentBranch.parent != transform)
                {
                    parentBranch = parentBranch.parent;
                }

                Transform linesContainer = parentBranch.Find("LinesContainer");
                if (linesContainer == null)
                {
                    GameObject lcGO = new GameObject("LinesContainer", typeof(RectTransform), typeof(LayoutElement));
                    lcGO.transform.SetParent(parentBranch, false);
                    linesContainer = lcGO.transform;
                }

                // CỰC KỲ QUAN TRỌNG: ignoreLayout = true để VerticalLayoutGroup/HorizontalLayoutGroup không can thiệp dời vị trí
                var le = linesContainer.GetComponent<LayoutElement>();
                if (le == null) le = linesContainer.gameObject.AddComponent<LayoutElement>();
                le.ignoreLayout = true;

                linesContainer.SetSiblingIndex(0);
                RectTransform lcRT = linesContainer.GetComponent<RectTransform>();
                lcRT.anchorMin = Vector2.zero;
                lcRT.anchorMax = Vector2.one;
                lcRT.offsetMin = Vector2.zero;
                lcRT.offsetMax = Vector2.zero;
                lcRT.pivot = new Vector2(0.5f, 0.5f);

                string lineName = $"Line_{conn.from}_to_{conn.to}";
                Transform existingLine = linesContainer.Find(lineName);
                GameObject lineGO = existingLine != null ? existingLine.gameObject : new GameObject(lineName, typeof(RectTransform), typeof(Image), typeof(Duy.SkillTreeConnector));
                lineGO.transform.SetParent(linesContainer, false);

                RectTransform lineRT = lineGO.GetComponent<RectTransform>();
                Image lineImg = lineGO.GetComponent<Image>();
                lineImg.raycastTarget = false;
                lineImg.color = new Color(0.22f, 0.26f, 0.35f, 0.45f);

                Duy.SkillTreeConnector connector = lineGO.GetComponent<Duy.SkillTreeConnector>();
                connector.fromNode = conn.from;
                connector.toNode = conn.to;
                connector.fromRT = fromUI.GetComponent<RectTransform>();
                connector.toRT = toUI.GetComponent<RectTransform>();
                connector.lineImage = lineImg;
                connector.defaultColor = new Color(0.22f, 0.26f, 0.35f, 0.45f);
                connector.glowingColor = conn.glowColor;
                connector.defaultThickness = 4.0f;
                connector.glowingThickness = 6.5f;

                connector.AlignToNodes();
                connectorList.Add(connector);
            }

            RefreshAllConnectorsVisual();
        }

        private Transform FindChildFuzzy(Transform root, string keyword)
        {
            if (root.name.ToLower().Contains(keyword.ToLower())) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform res = FindChildFuzzy(root.GetChild(i), keyword);
                if (res != null) return res;
            }
            return null;
        }

        /// <summary>
        /// Chuyển đổi một BonusEntry thành dòng text hiển thị trong Detail Panel.
        /// Ví dụ: "◆ Sát thương đòn đánh: <color=#00FF88>+15%</color>"
        /// </summary>
        private string FormatBonusLine(BonusEntry bonus)
        {
            string label;
            string valueStr;

            switch (bonus.type)
            {
                case BonusType.MaxHP:
                    label = "Máu tối đa";
                    valueStr = $"+{bonus.value:0}";
                    break;
                case BonusType.HPRegenPerSec:
                    label = "Hồi máu/giây";
                    valueStr = $"+{bonus.value:0}";
                    break;
                case BonusType.DamagePercent:
                    label = "Sát thương đòn đánh";
                    valueStr = $"+{bonus.value * 100f:0}%";
                    break;
                case BonusType.SkillDamagePercent:
                    label = "Sát thương kỹ năng";
                    valueStr = $"+{bonus.value * 100f:0}%";
                    break;
                case BonusType.MoveSpeedPercent:
                    label = "Tốc độ di chuyển";
                    valueStr = $"+{bonus.value * 100f:0}%";
                    break;
                case BonusType.AttackSpeedPercent:
                    label = "Tốc độ tấn công";
                    valueStr = $"+{bonus.value * 100f:0}%";
                    break;
                case BonusType.CritChancePercent:
                    label = "Tỷ lệ chí mạng";
                    valueStr = $"+{bonus.value * 100f:0}%";
                    break;
                case BonusType.ArmorPiercePercent:
                    label = "Xuyên giáp";
                    valueStr = $"+{bonus.value * 100f:0}%";
                    break;
                case BonusType.LifestealPercent:
                    label = "Hút máu";
                    valueStr = $"+{bonus.value * 100f:0.#}%";
                    break;
                case BonusType.DamageReductionPercent:
                    label = "Giảm sát thương";
                    valueStr = $"+{bonus.value * 100f:0}%";
                    break;
                case BonusType.DodgeChancePercent:
                    label = "Tỷ lệ né tránh";
                    valueStr = $"+{bonus.value * 100f:0}%";
                    break;
                case BonusType.AttackRangePercent:
                    label = "Tầm đánh & Tầm bay";
                    valueStr = $"+{bonus.value * 100f:0}%";
                    break;
                default:
                    label = bonus.type.ToString();
                    valueStr = $"+{bonus.value}";
                    break;
            }

            return $" <color=#FFD700>+</color> {label}:  <color=#00FF88>{valueStr}</color>";
        }
    }
}
