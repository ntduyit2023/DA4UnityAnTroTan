using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game.CharacterSystem;

namespace Nhan
{
    // Presentation only. Never changes skill costs, unlocked nodes, saves, or combat stats.
    [DisallowMultipleComponent]
    public class SkillTreeRemasterPresenter : MonoBehaviour
    {
        public SkillTreeUI skillTree;
        public Button[] tabs = new Button[3];
        public Image[] tabBackgrounds = new Image[3];
        public GameObject[] branchPages = new GameObject[3];
        public TextMeshProUGUI branchHeading;
        public TextMeshProUGUI keyLabel;
        public TextMeshProUGUI characterLabel;
        public SkillNodeUI[] nodes;
        public Button[] visualButtons;
        public Image detailIcon;
        private int activePage;
        private SkillNodeUI lastSelected;
        private CanvasGroup panelVisibility;
        private static readonly Color TextDark = Hex("#51331F");
        private static readonly Color TextMuted = Hex("#887462");
        private static readonly Color Mint = Hex("#148568");
        private static readonly Color Light = Color.white;
        private static Color Hex(string v) { ColorUtility.TryParseHtmlString(v, out var c); return c; }

        private void Awake()
        {
            panelVisibility = GetComponent<CanvasGroup>();
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                if (tabs[i] != null) tabs[i].onClick.AddListener(() => SelectPage(index));
            }
            if (nodes != null && visualButtons != null)
            {
                for (int i = 0; i < nodes.Length && i < visualButtons.Length; i++)
                {
                    var selected = nodes[i];
                    var btn = visualButtons[i];
                    if (selected == null || btn == null) continue;
                    btn.onClick.AddListener(() => { lastSelected = selected; if (skillTree != null) skillTree.SelectNode(selected); });
                }
            }
        }

        private void Start() { SelectPage(0); }

        public void SelectPage(int page)
        {
            activePage = Mathf.Clamp(page, 0, 2);
            for (int i = 0; i < 3; i++)
            {
                if (branchPages != null && i < branchPages.Length && branchPages[i] != null)
                    branchPages[i].SetActive(i == activePage);
                if (tabBackgrounds != null && i < tabBackgrounds.Length && tabBackgrounds[i] != null)
                    tabBackgrounds[i].color = i == activePage ? Color.white : new Color(.85f, .82f, .77f);
            }
            if (branchHeading != null)
                branchHeading.text = new[] { "HỆ NGUYÊN TỐ", "NHÁNH CHIẾN ĐẤU", "NHÁNH SINH TỒN" }[activePage];

            if (skillTree != null && nodes != null)
            {
                for (int i = 0; i < nodes.Length; i++)
                {
                    var n = nodes[i];
                    if (n == null || visualButtons == null || i >= visualButtons.Length || visualButtons[i] == null || !visualButtons[i].gameObject.activeInHierarchy) continue;
                    lastSelected = n;
                    skillTree.SelectNode(n);
                    break;
                }
            }
        }

        private void LateUpdate()
        {
            // A closed Skill Tree should not poll all 32 nodes every frame.
            if (panelVisibility != null && panelVisibility.alpha <= 0.01f) return;
            var manager = SkillTreeManager.Instance;
            if (manager == null) return;
            if (keyLabel != null) keyLabel.text = "CHÌA KHÓA: " + manager.KeyCount.ToString("00");
            if (characterLabel != null)
            {
                string name = "NHÂN VẬT";
                var cm = CharacterManager.Instance;
                if (cm != null && cm.ActiveSlot != null && cm.ActiveSlot.data != null)
                    name = cm.ActiveSlot.data.displayName;
                characterLabel.text = name.ToUpperInvariant() + "  •  32 KỸ NĂNG";
            }
            if (nodes == null) return;
            foreach (var node in nodes)
            {
                if (node == null) continue;
                var definition = manager.GetNodeDef(node.nodeId);
                bool learned = manager.IsNodeUnlocked(node.nodeId);
                bool sealedBranch = manager.IsNodeBlockedByElementSelection(node.nodeId);
                bool prereq = manager.ArePrerequisitesMet(node.nodeId);
                bool affordable = manager.CanUnlock(node.nodeId);
                if (node.nameText != null)
                {
                    node.nameText.text = Pretty(node.nodeId, definition.displayName);
                    node.nameText.color = sealedBranch || !prereq ? TextMuted : TextDark;
                }
                if (node.costText != null)
                {
                    node.costText.text = learned ? "ĐÃ HỌC" :
                        sealedBranch ? "KHÓA HỆ" :
                        !prereq ? "CHƯA MỞ" :
                        affordable ? "CÓ THỂ HỌC" : "THIẾU CHÌA KHÓA";
                    node.costText.color = learned ? new Color(.77f, 1f, .82f) :
                        affordable ? new Color(1f, .94f, .63f) : Light;
                }
                if (node.borderImage != null)
                {
                    node.borderImage.color = learned ? new Color(.88f, 1f, .88f) :
                        affordable ? new Color(1f, .97f, .81f) :
                        sealedBranch ? new Color(.79f, .72f, .76f) : new Color(.88f, .86f, .80f);
                }
                if (node.iconImage != null)
                    node.iconImage.color = learned || affordable ? Light : new Color(.66f, .66f, .66f, .86f);
            }

            if (lastSelected != null && skillTree != null)
            {
                if (skillTree.detailTitleText != null)
                    skillTree.detailTitleText.text = Pretty(lastSelected.nodeId, manager.GetNodeDef(lastSelected.nodeId).displayName).ToUpperInvariant();
                if (detailIcon != null && lastSelected.iconImage != null)
                    detailIcon.sprite = lastSelected.iconImage.sprite;
                if (skillTree.upgradeButtonText != null)
                {
                    var id = lastSelected.nodeId;
                    skillTree.upgradeButtonText.text =
                        manager.IsNodeUnlocked(id) ? "ĐÃ HỌC" :
                        manager.IsNodeBlockedByElementSelection(id) ? "KHÓA HỆ" :
                        !manager.ArePrerequisitesMet(id) ? "CHƯA ĐỦ ĐIỀU KIỆN" :
                        manager.CanUnlock(id) ? "HỌC KỸ NĂNG" : "THIẾU CHÌA KHÓA";
                }
            }
        }

        public static string Pretty(SkillNodeId id, string fallback)
        {
            switch (id)
            {
                case SkillNodeId.Ice_T1: return "Khai Mở Pha Lê";
                case SkillNodeId.Ice_T2: return "Mũi Tên Băng";
                case SkillNodeId.Ice_T3: return "Hàn Băng Nổ";
                case SkillNodeId.Ice_Ult: return "Băng Hà Vĩnh Cửu";
                case SkillNodeId.Fire_T1: return "Khai Mở Ngọn Lửa";
                case SkillNodeId.Fire_T2: return "Mũi Tên Lửa";
                case SkillNodeId.Fire_T3: return "Hỏa Diệm Lan";
                case SkillNodeId.Fire_Ult: return "Hỏa Diệm Bộc Phá";
                case SkillNodeId.Light_T1: return "Khai Mở Tia Sét";
                case SkillNodeId.Light_T2: return "Cầu Lôi Quá Tải";
                case SkillNodeId.Light_T3: return "Bão Sấm Chớp";
                case SkillNodeId.Light_Ult: return "Thiên Lôi Trừng Phạt";
                case SkillNodeId.Poison_T1: return "Khai Mở Xà Vương";
                case SkillNodeId.Poison_T2: return "Acid Ăn Mòn";
                case SkillNodeId.Poison_T3: return "Sương Độc Lan";
                case SkillNodeId.Poison_Ult: return "Vạn Độc Quy Tông";
                case SkillNodeId.Combat_Dmg1: return "Sát Thương I";
                case SkillNodeId.Combat_Crit: return "Chí Mạng I";
                case SkillNodeId.Combat_Pierce: return "Xuyên Giáp";
                case SkillNodeId.Combat_Aim: return "Tầm Ngắm";
                case SkillNodeId.Combat_AtkSpeed: return "Cánh Lực Tốc Đánh";
                case SkillNodeId.Combat_Lifesteal: return "Hút Máu";
                case SkillNodeId.Combat_Bloodlust: return "Sư Tử Khai Máu";
                case SkillNodeId.Combat_Ult: return "Cuồng Bạo Thần";
                case SkillNodeId.Surv_HP1: return "Máu Tối Đa I";
                case SkillNodeId.Surv_Regen: return "Bình Dược Hồi Phục";
                case SkillNodeId.Surv_Dodge: return "Thân Pháp Né Tránh";
                case SkillNodeId.Surv_Armor: return "Giáp Vàng Kiên Cố";
                case SkillNodeId.Surv_MoveSpeed: return "Giày Bay Tốc Độ";
                case SkillNodeId.Surv_Resist: return "Thánh Giá Kháng";
                case SkillNodeId.Surv_Shield: return "Khiên Năng Lượng";
                case SkillNodeId.Surv_Ult: return "Bất Tử Nghịch Cảnh";
                default: return fallback;
            }
        }
    }
}
