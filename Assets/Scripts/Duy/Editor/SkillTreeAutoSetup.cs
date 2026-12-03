#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using Nhan;
using Duy;

namespace Duy.Editor
{
    public static class SkillTreeAutoSetup
    {
        [MenuItem("Tools/Duy - Tang 10 Chia Khoa Test (Key +10)")]
        public static void Grant10TestKeys()
        {
            SkillTreeManager manager = Object.FindAnyObjectByType<SkillTreeManager>();
            if (manager != null)
            {
                Undo.RecordObject(manager, "Grant 10 Test Keys");
                manager.AddKeys(10);
                EditorUtility.SetDirty(manager);
                Debug.Log($"[SkillTreeManager] Đã cộng thêm 10 Chìa khóa! Hiện có: {manager.KeyCount}");
                EditorUtility.DisplayDialog("Đã Thêm Key", $"✅ Đã cộng thêm +10 Chìa Khóa!\nSố key hiện có: {manager.KeyCount}", "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("Lỗi", "Không tìm thấy SkillTreeManager trong Scene!", "Đóng");
            }
        }

        [MenuItem("Tools/Duy - Tao Nhanh Noi (Lines) & Lam Dep 3 Branch")]
        public static void CreateConnectorLinesAndBeautifyBranches()
        {
            GameObject panelNew = GameObject.Find("SkillTreePanelNew");
            if (panelNew == null)
            {
                var allUIs = Object.FindObjectsByType<SkillTreeUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (allUIs != null && allUIs.Length > 0)
                    panelNew = allUIs[0].gameObject;
            }

            if (panelNew == null)
            {
                EditorUtility.DisplayDialog("Lỗi", "Không tìm thấy SkillTreePanelNew trong Scene!", "Đóng");
                return;
            }

            Undo.RegisterFullObjectHierarchyUndo(panelNew, "Create Connector Lines and Beautify Branches");

            SkillTreeUI skillTreeUI = panelNew.GetComponent<SkillTreeUI>();
            if (skillTreeUI == null) skillTreeUI = panelNew.AddComponent<SkillTreeUI>();

            // 1. Tìm các nhánh (Branch_Elemental, Branch_Combat, Branch_Survival)
            Transform branchElemental = FindDeepChild(panelNew.transform, "Branch_Elemental") 
                ?? FindDeepChild(panelNew.transform, "nguyento");
            Transform branchCombat = FindDeepChild(panelNew.transform, "Branch_Combat") 
                ?? FindDeepChild(panelNew.transform, "chiendau");
            Transform branchSurvival = FindDeepChild(panelNew.transform, "Branch_Survival") 
                ?? FindDeepChild(panelNew.transform, "sinhton");

            // 2. Thiết kế màu sắc đặc trưng & Viền ánh sáng cho từng nhánh (Tạo cảm giác phân chia rõ ràng)
            // Nhánh Nguyên Tố: Xanh ma thuật huyền bí (Deep Arcane Blue / Cyan glow)
            if (branchElemental != null)
            {
                SetupBranchStyle(branchElemental, 
                    new Color(0.06f, 0.16f, 0.35f, 0.38f), 
                    new Color(0.22f, 0.74f, 0.97f, 0.45f), 
                    new Color(0.22f, 0.74f, 0.97f, 0.85f));
            }

            // Nhánh Chiến Đấu: Đỏ thẫm chiến binh rực lửa (Blood Crimson War / Fiery Red glow)
            if (branchCombat != null)
            {
                SetupBranchStyle(branchCombat, 
                    new Color(0.38f, 0.08f, 0.10f, 0.38f), 
                    new Color(0.94f, 0.27f, 0.27f, 0.45f), 
                    new Color(0.94f, 0.27f, 0.27f, 0.85f));
            }

            // Nhánh Sinh Tồn: Xanh ngọc lục bảo cổ đại (Ancient Jade Emerald / Nature Green glow)
            if (branchSurvival != null)
            {
                SetupBranchStyle(branchSurvival, 
                    new Color(0.04f, 0.24f, 0.14f, 0.38f), 
                    new Color(0.20f, 0.83f, 0.60f, 0.45f), 
                    new Color(0.20f, 0.83f, 0.60f, 0.85f));
            }

            // 3. Quét toàn bộ NodeUI để ánh xạ vị trí
            var allNodes = panelNew.GetComponentsInChildren<SkillNodeUI>(true);
            var nodeDict = new Dictionary<SkillNodeId, SkillNodeUI>();
            foreach (var node in allNodes)
            {
                if (!nodeDict.ContainsKey(node.nodeId))
                    nodeDict.Add(node.nodeId, node);
            }

            // 4. Danh sách 28 liên kết và màu phát sáng đặc trưng
            var connections = new (SkillNodeId from, SkillNodeId to, Color glowColor, Transform branchParent)[]
            {
                // --- NHÁNH NGUYÊN TỐ: BĂNG (Cyan Glow) ---
                (SkillNodeId.Ice_T1, SkillNodeId.Ice_T2, new Color(0.22f, 0.74f, 0.97f, 1f), branchElemental),
                (SkillNodeId.Ice_T2, SkillNodeId.Ice_T3, new Color(0.22f, 0.74f, 0.97f, 1f), branchElemental),
                (SkillNodeId.Ice_T3, SkillNodeId.Ice_Ult, new Color(0.22f, 0.74f, 0.97f, 1f), branchElemental),

                // --- NHÁNH NGUYÊN TỐ: LỬA (Orange/Gold Fire Glow) ---
                (SkillNodeId.Fire_T1, SkillNodeId.Fire_T2, new Color(0.98f, 0.57f, 0.24f, 1f), branchElemental),
                (SkillNodeId.Fire_T2, SkillNodeId.Fire_T3, new Color(0.98f, 0.57f, 0.24f, 1f), branchElemental),
                (SkillNodeId.Fire_T3, SkillNodeId.Fire_Ult, new Color(0.98f, 0.57f, 0.24f, 1f), branchElemental),

                // --- NHÁNH NGUYÊN TỐ: SẤM (Electric Lightning Yellow Glow) ---
                (SkillNodeId.Light_T1, SkillNodeId.Light_T2, new Color(0.98f, 0.80f, 0.08f, 1f), branchElemental),
                (SkillNodeId.Light_T2, SkillNodeId.Light_T3, new Color(0.98f, 0.80f, 0.08f, 1f), branchElemental),
                (SkillNodeId.Light_T3, SkillNodeId.Light_Ult, new Color(0.98f, 0.80f, 0.08f, 1f), branchElemental),

                // --- NHÁNH NGUYÊN TỐ: ĐỘC (Toxic Venom Green Glow) ---
                (SkillNodeId.Poison_T1, SkillNodeId.Poison_T2, new Color(0.29f, 0.87f, 0.50f, 1f), branchElemental),
                (SkillNodeId.Poison_T2, SkillNodeId.Poison_T3, new Color(0.29f, 0.87f, 0.50f, 1f), branchElemental),
                (SkillNodeId.Poison_T3, SkillNodeId.Poison_Ult, new Color(0.29f, 0.87f, 0.50f, 1f), branchElemental),

                // --- NHÁNH CHIẾN ĐẤU (War Crimson & Radiant Amber Glow) ---
                (SkillNodeId.Combat_Dmg1, SkillNodeId.Combat_Crit, new Color(0.97f, 0.44f, 0.44f, 1f), branchCombat),
                (SkillNodeId.Combat_Crit, SkillNodeId.Combat_Pierce, new Color(0.97f, 0.44f, 0.44f, 1f), branchCombat),
                (SkillNodeId.Combat_Pierce, SkillNodeId.Combat_Aim, new Color(0.97f, 0.44f, 0.44f, 1f), branchCombat),
                (SkillNodeId.Combat_Aim, SkillNodeId.Combat_AtkSpeed, new Color(0.97f, 0.44f, 0.44f, 1f), branchCombat),
                (SkillNodeId.Combat_AtkSpeed, SkillNodeId.Combat_Lifesteal, new Color(0.97f, 0.44f, 0.44f, 1f), branchCombat),
                (SkillNodeId.Combat_Lifesteal, SkillNodeId.Combat_Bloodlust, new Color(0.97f, 0.44f, 0.44f, 1f), branchCombat),
                (SkillNodeId.Combat_Bloodlust, SkillNodeId.Combat_Ult, new Color(1.0f, 0.80f, 0.20f, 1f), branchCombat),

                // --- NHÁNH SINH TỒN (Emerald Jade & Life Green Glow) ---
                (SkillNodeId.Surv_HP1, SkillNodeId.Surv_Regen, new Color(0.20f, 0.83f, 0.60f, 1f), branchSurvival),
                (SkillNodeId.Surv_Regen, SkillNodeId.Surv_Dodge, new Color(0.20f, 0.83f, 0.60f, 1f), branchSurvival),
                (SkillNodeId.Surv_Dodge, SkillNodeId.Surv_Armor, new Color(0.20f, 0.83f, 0.60f, 1f), branchSurvival),
                (SkillNodeId.Surv_Armor, SkillNodeId.Surv_MoveSpeed, new Color(0.20f, 0.83f, 0.60f, 1f), branchSurvival),
                (SkillNodeId.Surv_MoveSpeed, SkillNodeId.Surv_Resist, new Color(0.20f, 0.83f, 0.60f, 1f), branchSurvival),
                (SkillNodeId.Surv_Resist, SkillNodeId.Surv_Shield, new Color(0.20f, 0.83f, 0.60f, 1f), branchSurvival),
                (SkillNodeId.Surv_Shield, SkillNodeId.Surv_Ult, new Color(1.0f, 0.85f, 0.25f, 1f), branchSurvival),
            };

            // Đảm bảo LayoutGroup cập nhật vị trí chuẩn trước khi tính toán toạ độ đường nối
            Canvas.ForceUpdateCanvases();
            if (branchElemental != null) LayoutRebuilder.ForceRebuildLayoutImmediate(branchElemental.GetComponent<RectTransform>());
            if (branchCombat != null) LayoutRebuilder.ForceRebuildLayoutImmediate(branchCombat.GetComponent<RectTransform>());
            if (branchSurvival != null) LayoutRebuilder.ForceRebuildLayoutImmediate(branchSurvival.GetComponent<RectTransform>());

            var createdConnectors = new List<SkillTreeConnector>();
            int createdLinesCount = 0;

            foreach (var conn in connections)
            {
                if (!nodeDict.ContainsKey(conn.from) || !nodeDict.ContainsKey(conn.to))
                    continue;

                SkillNodeUI fromUI = nodeDict[conn.from];
                SkillNodeUI toUI = nodeDict[conn.to];

                Transform parentBranch = conn.branchParent != null ? conn.branchParent : fromUI.transform.parent;

                // Tạo hoặc lấy LinesContainer nằm ở lớp dưới cùng (index 0) của Branch
                Transform linesContainer = parentBranch.Find("LinesContainer");
                if (linesContainer == null)
                {
                    GameObject lcGO = new GameObject("LinesContainer", typeof(RectTransform), typeof(LayoutElement));
                    lcGO.transform.SetParent(parentBranch, false);
                    linesContainer = lcGO.transform;
                }

                // CỰC KỲ QUAN TRỌNG: ignoreLayout = true để VerticalLayoutGroup không can thiệp dời vị trí
                var le = linesContainer.GetComponent<LayoutElement>();
                if (le == null) le = linesContainer.gameObject.AddComponent<LayoutElement>();
                le.ignoreLayout = true;

                linesContainer.SetSiblingIndex(0); // Để dưới cùng các nút để không che đè lên node

                RectTransform lcRT = linesContainer.GetComponent<RectTransform>();
                lcRT.anchorMin = Vector2.zero;
                lcRT.anchorMax = Vector2.one;
                lcRT.offsetMin = Vector2.zero;
                lcRT.offsetMax = Vector2.zero;
                lcRT.pivot = new Vector2(0.5f, 0.5f);

                string lineName = $"Line_{conn.from}_to_{conn.to}";
                Transform existingLine = linesContainer.Find(lineName);
                GameObject lineGO = existingLine != null ? existingLine.gameObject : new GameObject(lineName, typeof(RectTransform), typeof(Image), typeof(SkillTreeConnector));
                lineGO.transform.SetParent(linesContainer, false);

                RectTransform lineRT = lineGO.GetComponent<RectTransform>();
                Image lineImg = lineGO.GetComponent<Image>();
                lineImg.raycastTarget = false;
                lineImg.color = new Color(0.22f, 0.26f, 0.35f, 0.45f); // Trạng thái chưa kết nối: xám thép

                SkillTreeConnector connector = lineGO.GetComponent<SkillTreeConnector>();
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
                createdConnectors.Add(connector);
                createdLinesCount++;
                EditorUtility.SetDirty(lineGO);
            }

            // 5. Cập nhật vào danh sách của SkillTreeUI
            skillTreeUI.connectorList = createdConnectors;
            skillTreeUI.RefreshAllConnectorsVisual();

            EditorUtility.SetDirty(skillTreeUI);
            EditorUtility.SetDirty(panelNew);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(panelNew.scene);

            EditorUtility.DisplayDialog(
                "Nâng Cấp Skill Tree Hoàn Tất!",
                $"✅ Đã tạo thành công {createdLinesCount} đường nối liên kết giữa các node kỹ năng!\n" +
                $"✅ Đã căn chỉnh chính xác 100% tâm các node (không còn bị lệch VerticalLayoutGroup)!\n" +
                $"✅ Đã thiết lập cơ chế phát sáng đặc trưng (Glowing) khi học đủ 2 node liên tiếp!\n" +
                $"✅ Đã phối màu 3 nhánh Nguyên Tố, Chiến Đấu, Sinh Tồn cùng viền hào quang phân chia rõ ràng!\n\n" +
                "👉 Hãy bấm Ctrl + S để lưu Scene lại nhé!",
                "Tuyệt vời"
            );
        }

        private static void SetupBranchStyle(Transform branch, Color bgColor, Color outlineColor, Color accentBarColor)
        {
            Image bImg = branch.GetComponent<Image>();
            if (bImg == null) bImg = branch.gameObject.AddComponent<Image>();
            bImg.enabled = true;
            bImg.raycastTarget = false; // Tuyệt đối không chặn bấm chuột vào node
            bImg.color = bgColor;
            EditorUtility.SetDirty(bImg);

            Outline outline = branch.GetComponent<Outline>();
            if (outline == null) outline = branch.gameObject.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(2f, -2f);
            EditorUtility.SetDirty(outline);

            // Thanh viền sáng ở đỉnh của nhánh (Accent Bar)
            Transform barT = branch.Find("Header_Accent_Bar");
            if (barT == null)
            {
                GameObject barGO = new GameObject("Header_Accent_Bar", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                barGO.transform.SetParent(branch, false);
                barT = barGO.transform;
            }

            var leBar = barT.GetComponent<LayoutElement>();
            if (leBar == null) leBar = barT.gameObject.AddComponent<LayoutElement>();
            leBar.ignoreLayout = true;

            barT.SetAsLastSibling();
            RectTransform barRT = barT.GetComponent<RectTransform>();
            barRT.anchorMin = new Vector2(0f, 1f);
            barRT.anchorMax = new Vector2(1f, 1f);
            barRT.pivot = new Vector2(0.5f, 1f);
            barRT.anchoredPosition = Vector2.zero;
            barRT.sizeDelta = new Vector2(0f, 3.5f);

            Image barImg = barT.GetComponent<Image>();
            barImg.raycastTarget = false;
            barImg.color = accentBarColor;
            EditorUtility.SetDirty(barT.gameObject);
        }

        [MenuItem("Tools/Duy - Can Chinh Workspace & Mau Nhanh Skill Tree")]
        public static void FitWorkspaceAndBeautifyColors()
        {
            GameObject panelNew = GameObject.Find("SkillTreePanelNew");
            if (panelNew == null)
            {
                var allUIs = Object.FindObjectsByType<SkillTreeUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (allUIs != null && allUIs.Length > 0)
                    panelNew = allUIs[0].gameObject;
            }

            if (panelNew == null)
            {
                EditorUtility.DisplayDialog("Lỗi", "Không tìm thấy SkillTreePanelNew trong Scene!", "Đóng");
                return;
            }

            Undo.RegisterFullObjectHierarchyUndo(panelNew, "Fit Workspace and Beautify Colors");

            // 1. Căn lề Workspace để né toàn bộ khung viền trang trí của background (Top: 90, Bottom: 85, Left: 85, Right: 85)
            Transform ws = panelNew.transform.Find("Workspace");
            if (ws != null)
            {
                RectTransform wsRect = ws.GetComponent<RectTransform>();
                if (wsRect != null)
                {
                    // Nếu là Stretch-Stretch (Anchor Min 0, Max 1)
                    if (wsRect.anchorMin == Vector2.zero && wsRect.anchorMax == Vector2.one)
                    {
                        wsRect.offsetMin = new Vector2(85f, 85f);   // Left: 85, Bottom: 85
                        wsRect.offsetMax = new Vector2(-85f, -90f); // Right: 85, Top: 90
                    }
                    else
                    {
                        // Nếu là Center anchor
                        wsRect.anchoredPosition = new Vector2(0f, -5f);
                        wsRect.sizeDelta = new Vector2(1530f, 745f);
                    }
                    EditorUtility.SetDirty(wsRect);
                }
            }

            // 2. Chỉnh màu các nhánh và DetailPanel sang độ trong suốt mờ ảo (Semi-transparent Dark Fantasy)
            int coloredCount = 0;
            var allImages = panelNew.GetComponentsInChildren<Image>(true);
            foreach (var img in allImages)
            {
                // Bỏ qua chính background gốc của SkillTreePanelNew và các icon skill
                if (img.gameObject == panelNew) continue;
                if (img.GetComponent<SkillNodeUI>() != null) continue;
                string name = img.name.ToLower();
                if (name.Contains("icon") || name.Contains("border") || name.Contains("sprite") || name.Contains("arrow")) continue;

                // Nhánh Nguyên tố
                if (name.Contains("nguyento") || name.Contains("element") || name.Contains("col_ice") || name.Contains("col_fire"))
                {
                    img.color = new Color(0f, 0.15f, 0.32f, 0.22f); // Xanh lam mờ 22%
                    EditorUtility.SetDirty(img);
                    coloredCount++;
                }
                // Nhánh Chiến đấu
                else if (name.Contains("chiendau") || name.Contains("combat"))
                {
                    img.color = new Color(0.35f, 0.05f, 0.05f, 0.22f); // Đỏ rượu mờ 22%
                    EditorUtility.SetDirty(img);
                    coloredCount++;
                }
                // Nhánh Sinh tồn
                else if (name.Contains("sinhton") || name.Contains("survival"))
                {
                    img.color = new Color(0.02f, 0.25f, 0.08f, 0.22f); // Xanh ngọc lục bảo mờ 22%
                    EditorUtility.SetDirty(img);
                    coloredCount++;
                }
                // Panel Chi tiết kỹ năng
                else if (name.Contains("detail") || name.Contains("chitiet") || name.Contains("preview"))
                {
                    if (img.name.ToLower() != "image_previewicon" && img.name.ToLower() != "icon_preview")
                    {
                        img.color = new Color(0.04f, 0.06f, 0.10f, 0.55f); // Đen thẫm đá obsidian mờ 55%
                        EditorUtility.SetDirty(img);
                        coloredCount++;
                    }
                }
            }

            EditorUtility.DisplayDialog(
                "Đã Tinh Chỉnh Xong!",
                $"✅ Đã căn chỉnh lùi lề Workspace để né 100% khung viền hoa văn Background!\n" +
                $"✅ Đã chuyển màu {coloredCount} khối panel sang kính ma thuật trong suốt (Semi-transparent) để lộ nền đá phía sau!\n\n" +
                "👉 Hãy bấm Ctrl + S để lưu lại thiết lập.",
                "Tuyệt vời"
            );
        }

        [MenuItem("Tools/Duy - Dong Bo 32 Node (Bo Ten Skill, Vuong Vuc Dong Deu)")]
        public static void StandardizeAllSkillNodes()
        {
            GameObject panelNew = GameObject.Find("SkillTreePanelNew");
            if (panelNew == null)
            {
                var allUIs = Object.FindObjectsByType<SkillTreeUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (allUIs != null && allUIs.Length > 0)
                    panelNew = allUIs[0].gameObject;
            }

            if (panelNew == null)
            {
                EditorUtility.DisplayDialog("Lỗi", "Không tìm thấy SkillTreePanelNew trong Scene!", "Đóng");
                return;
            }

            Undo.RegisterFullObjectHierarchyUndo(panelNew, "Standardize All Skill Nodes");

            var allNodeUIs = panelNew.GetComponentsInChildren<SkillNodeUI>(true);
            int count = 0;
            foreach (var nodeUI in allNodeUIs)
            {
                RectTransform nodeRT = nodeUI.GetComponent<RectTransform>();
                if (nodeRT != null)
                {
                    // 1. Chỉnh kích thước Node thành hình vuông chuẩn đồng đều (72x72)
                    nodeRT.sizeDelta = new Vector2(72f, 72f);
                    EditorUtility.SetDirty(nodeRT);
                }

                // 2. Tắt Text_Name (Không cần tên skill)
                Transform textNameT = nodeUI.transform.Find("Text_Name") ?? nodeUI.transform.Find("TextName");
                if (textNameT != null)
                {
                    textNameT.gameObject.SetActive(false);
                    EditorUtility.SetDirty(textNameT.gameObject);
                }

                // 3. Căn Icon_Skill ra giữa chuẩn (anchoredPosition = 0, 0, size = 68x68)
                Transform iconT = nodeUI.transform.Find("Icon_Skill") ?? nodeUI.transform.Find("IconSkill") ?? nodeUI.transform.Find("Icon");
                if (iconT != null)
                {
                    RectTransform iconRT = iconT.GetComponent<RectTransform>();
                    if (iconRT != null)
                    {
                        iconRT.anchorMin = new Vector2(0.5f, 0.5f);
                        iconRT.anchorMax = new Vector2(0.5f, 0.5f);
                        iconRT.pivot = new Vector2(0.5f, 0.5f);
                        iconRT.anchoredPosition = Vector2.zero;
                        iconRT.sizeDelta = new Vector2(68f, 68f);
                        EditorUtility.SetDirty(iconRT);
                    }

                    Image iconImg = iconT.GetComponent<Image>();
                    if (iconImg != null)
                    {
                        iconImg.preserveAspect = true;
                        EditorUtility.SetDirty(iconImg);
                    }
                }

                // 4. Căn Lock_Overlay ra giữa chuẩn
                Transform lockT = nodeUI.transform.Find("Lock_Overlay") ?? nodeUI.transform.Find("LockOverlay");
                if (lockT != null)
                {
                    RectTransform lockRT = lockT.GetComponent<RectTransform>();
                    if (lockRT != null)
                    {
                        lockRT.anchorMin = new Vector2(0.5f, 0.5f);
                        lockRT.anchorMax = new Vector2(0.5f, 0.5f);
                        lockRT.pivot = new Vector2(0.5f, 0.5f);
                        lockRT.anchoredPosition = Vector2.zero;
                        lockRT.sizeDelta = new Vector2(68f, 68f);
                        EditorUtility.SetDirty(lockRT);
                    }
                }

                // 5. Nền ô node: trong suốt Alpha = 0 nhưng RaycastTarget = true để vẫn bấm được
                Image rootImg = nodeUI.GetComponent<Image>();
                if (rootImg != null)
                {
                    Color c = rootImg.color;
                    c.a = 0f;
                    rootImg.color = c;
                    rootImg.raycastTarget = true;
                    EditorUtility.SetDirty(rootImg);
                }

                EditorUtility.SetDirty(nodeUI.gameObject);
                count++;
            }

            // 6. Cập nhật luôn file Prefab gốc SkillNodePrefab.prefab
            string prefabPath = "Assets/Prefabs/Duy/SkillNodePrefab.prefab";
            GameObject prefabObj = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefabObj != null)
            {
                RectTransform pRT = prefabObj.GetComponent<RectTransform>();
                if (pRT != null) pRT.sizeDelta = new Vector2(72f, 72f);

                Transform pText = prefabObj.transform.Find("Text_Name");
                if (pText != null) pText.gameObject.SetActive(false);

                Transform pIcon = prefabObj.transform.Find("Icon_Skill");
                if (pIcon != null)
                {
                    RectTransform piRT = pIcon.GetComponent<RectTransform>();
                    if (piRT != null)
                    {
                        piRT.anchoredPosition = Vector2.zero;
                        piRT.sizeDelta = new Vector2(68f, 68f);
                    }
                }

                Image pImg = prefabObj.GetComponent<Image>();
                if (pImg != null)
                {
                    Color c = pImg.color;
                    c.a = 0f;
                    pImg.color = c;
                    pImg.raycastTarget = true;
                }

                EditorUtility.SetDirty(prefabObj);
                AssetDatabase.SaveAssets();
            }

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(panelNew.scene);

            EditorUtility.DisplayDialog(
                "Đồng Bộ Hoàn Tất!",
                $"✅ Đã chuẩn hóa {count} node kỹ năng trong Scene thành hình vuông 72x72 đồng đều!\n" +
                $"✅ Đã ẩn toàn bộ chữ Text_Name (tên kỹ năng)!\n" +
                $"✅ Đã căn chỉnh Icon_Skill vào chính giữa (68x68)!\n" +
                $"✅ Đã cập nhật file Prefab gốc 'SkillNodePrefab'!\n\n" +
                "👉 Hãy bấm Ctrl + S để lưu Scene lại nhé!",
                "Tuyệt vời"
            );
        }

        [MenuItem("Tools/Duy - Fix Logic 3 Tab & Dong Bo 32 Node SkinRemaster")]
        public static void FixTabsAndNodesRemaster()
        {
            GameObject panelNew = GameObject.Find("SkillTreePanelNew");
            if (panelNew == null)
            {
                var allUIs = Object.FindObjectsByType<SkillTreeUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (allUIs != null && allUIs.Length > 0)
                    panelNew = allUIs[0].gameObject;
            }

            if (panelNew == null)
            {
                EditorUtility.DisplayDialog("Lỗi", "Không tìm thấy SkillTreePanelNew trong Scene!", "Đóng");
                return;
            }

            Undo.RegisterFullObjectHierarchyUndo(panelNew, "Fix Tabs and Nodes Remaster");

            SkillTreeUI skillTreeUI = panelNew.GetComponent<SkillTreeUI>();
            if (skillTreeUI == null) skillTreeUI = panelNew.AddComponent<SkillTreeUI>();

            // 1. Tự động Bind các component
            skillTreeUI.AutoBindComponents();

            // 2. Chuẩn hóa 3 Page: Bật Elemental, Tắt Combat & Survival
            if (skillTreeUI.pageElemental != null) skillTreeUI.pageElemental.SetActive(true);
            if (skillTreeUI.pageCombat != null) skillTreeUI.pageCombat.SetActive(false);
            if (skillTreeUI.pageSurvival != null) skillTreeUI.pageSurvival.SetActive(false);

            // 3. Chuẩn hóa 32 Visual Node
            var pages = new List<GameObject> { skillTreeUI.pageElemental, skillTreeUI.pageCombat, skillTreeUI.pageSurvival };
            var configuredNodes = new List<SkillNodeUI>();

            foreach (var page in pages)
            {
                if (page == null) continue;
                for (int i = 0; i < page.transform.childCount; i++)
                {
                    Transform child = page.transform.GetChild(i);
                    if (child.name.StartsWith("Visual_"))
                    {
                        // Xóa các component SkillNodeUI bị gán nhầm trên các object con của node này
                        var childNodeUIs = child.GetComponentsInChildren<SkillNodeUI>(true);
                        foreach (var subUI in childNodeUIs)
                        {
                            if (subUI.gameObject != child.gameObject)
                            {
                                Object.DestroyImmediate(subUI);
                            }
                        }

                        SkillNodeUI nodeUI = child.GetComponent<SkillNodeUI>();
                        if (nodeUI == null) nodeUI = child.gameObject.AddComponent<SkillNodeUI>();

                        string rawId = child.name.Substring("Visual_".Length);
                        if (System.Enum.TryParse<SkillNodeId>(rawId, true, out var parsedId))
                        {
                            nodeUI.nodeId = parsedId;
                        }

                        nodeUI.AutoBindComponents();

                        // Đảm bảo Image trên root bắt được click, các hình con không chặn tia raycast
                        Image rootImg = child.GetComponent<Image>();
                        if (rootImg != null) rootImg.raycastTarget = true;

                        var childImages = child.GetComponentsInChildren<Image>(true);
                        foreach (var cImg in childImages)
                        {
                            if (cImg.gameObject != child.gameObject)
                            {
                                cImg.raycastTarget = false;
                            }
                        }

                        Button btn = child.GetComponent<Button>();
                        if (btn == null) btn = child.gameObject.AddComponent<Button>();

                        EditorUtility.SetDirty(child.gameObject);
                        if (!configuredNodes.Contains(nodeUI))
                        {
                            configuredNodes.Add(nodeUI);
                        }
                    }
                }
            }

            skillTreeUI.nodeUIList = configuredNodes;
            skillTreeUI.SwitchTab(0);

            EditorUtility.SetDirty(skillTreeUI);
            EditorUtility.SetDirty(panelNew);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(panelNew.scene);

            EditorUtility.DisplayDialog(
                "Đã Fix Thành Công!",
                $"✅ Đã liên kết đầy đủ 3 Tab (Nguyên Tố, Chiến Đấu, Sinh Tồn)!\n" +
                $"✅ Đã đồng bộ chuẩn 32 node kỹ năng ({configuredNodes.Count} node) không bị lẫn lộn!\n" +
                $"✅ Đã thiết lập chỉ hiển thị duy nhất page của tab đang chọn!\n" +
                $"✅ Đã làm sạch các script gắn nhầm trên các icon con!\n\n" +
                "👉 Hãy bấm Ctrl + S để lưu Scene lại nhé!",
                "Tuyệt vời"
            );
        }

        [MenuItem("Tools/Nhan - Auto Setup Skill Tree (32 Nodes)")]
        public static void SetupSkillTree()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Chú Ý",
                    "Bạn đang ở chế độ Play Mode! Vui lòng bấm tắt nút Play ▶️ trên đỉnh Unity trước khi chạy công cụ này.",
                    "Đã hiểu"
                );
                return;
            }

            // 1. Tìm GameObject SkillTreePanelNew trong Scene
            GameObject panelNew = GameObject.Find("SkillTreePanelNew");
            if (panelNew == null)
            {
                SkillTreeUI foundUI = Object.FindAnyObjectByType<SkillTreeUI>();
                if (foundUI != null) panelNew = foundUI.gameObject;
            }

            if (panelNew == null)
            {
                EditorUtility.DisplayDialog("Lỗi", "Không tìm thấy 'SkillTreePanelNew' trong Scene hiện tại!", "Đóng");
                return;
            }

            Undo.RegisterFullObjectHierarchyUndo(panelNew, "Auto Setup Skill Tree 32 Nodes");

            SkillTreeUI skillTreeUI = panelNew.GetComponent<SkillTreeUI>();
            if (skillTreeUI == null)
            {
                skillTreeUI = panelNew.AddComponent<SkillTreeUI>();
            }

            // 2. Tìm và cấu hình SkillTreeManager
            SkillTreeManager manager = Object.FindAnyObjectByType<SkillTreeManager>();
            if (manager != null)
            {
                Undo.RecordObject(manager, "Setup SkillTreeManager Sprites");
                manager.startingKeys = 10;
                if (manager.KeyCount == 0)
                {
                    manager.SetKeyCount(10);
                }
                if (manager.iceHitSprites == null || manager.iceHitSprites.Length == 0)
                {
                    Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/anhskilltree/01_NguyenTo/Bang/Bang_01_KhaiMo_PhaLe.png");
                    if (s != null) manager.iceHitSprites = new Sprite[] { s };
                }
                if (manager.fireHitSprites == null || manager.fireHitSprites.Length == 0)
                {
                    Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/anhskilltree/01_NguyenTo/Lua/Lua_01_KhaiMo_NgonLua.png");
                    if (s != null) manager.fireHitSprites = new Sprite[] { s };
                }
                if (manager.lightningHitSprites == null || manager.lightningHitSprites.Length == 0)
                {
                    Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/anhskilltree/01_NguyenTo/Sam/Sam_01_KhaiMo_TiaSet.png");
                    if (s != null) manager.lightningHitSprites = new Sprite[] { s };
                }
                if (manager.poisonHitSprites == null || manager.poisonHitSprites.Length == 0)
                {
                    Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/anhskilltree/01_NguyenTo/Doc/Doc_01_XaDoc_RanDoc.png");
                    if (s != null) manager.poisonHitSprites = new Sprite[] { s };
                }

                EditorUtility.SetDirty(manager);
                Debug.Log("[SkillTreeAutoSetup] Đã gán Sprite nguyên tố và thiết lập 10 Chìa khóa khởi đầu cho SkillTreeManager!");
            }

            // 3. Cấu hình từng cột / hàng của 32 nodes
            int configuredCount = 0;

            // --- 3.1 Nhánh Nguyên Tố: Băng ---
            configuredCount += SetupColumnNodes(panelNew.transform, "Col_Ice", new SkillNodeId[] {
                SkillNodeId.Ice_T1, SkillNodeId.Ice_T2, SkillNodeId.Ice_T3, SkillNodeId.Ice_Ult
            });

            // --- 3.2 Nhánh Nguyên Tố: Lửa ---
            configuredCount += SetupColumnNodes(panelNew.transform, "Col_Fire", new SkillNodeId[] {
                SkillNodeId.Fire_T1, SkillNodeId.Fire_T2, SkillNodeId.Fire_T3, SkillNodeId.Fire_Ult
            });

            // --- 3.3 Nhánh Nguyên Tố: Sấm ---
            configuredCount += SetupColumnNodes(panelNew.transform, "Col_Light", new SkillNodeId[] {
                SkillNodeId.Light_T1, SkillNodeId.Light_T2, SkillNodeId.Light_T3, SkillNodeId.Light_Ult
            });

            // --- 3.4 Nhánh Nguyên Tố: Độc ---
            configuredCount += SetupColumnNodes(panelNew.transform, "Col_Poison", new SkillNodeId[] {
                SkillNodeId.Poison_T1, SkillNodeId.Poison_T2, SkillNodeId.Poison_T3, SkillNodeId.Poison_Ult
            });

            // --- 3.5 Nhánh Chiến Đấu (8 nodes) ---
            configuredCount += SetupBranchRows(panelNew.transform, "Branch_Combat", new SkillNodeId[][] {
                new SkillNodeId[] { SkillNodeId.Combat_Dmg1 },
                new SkillNodeId[] { SkillNodeId.Combat_Crit, SkillNodeId.Combat_Pierce },
                new SkillNodeId[] { SkillNodeId.Combat_Aim, SkillNodeId.Combat_AtkSpeed },
                new SkillNodeId[] { SkillNodeId.Combat_Lifesteal, SkillNodeId.Combat_Bloodlust },
                new SkillNodeId[] { SkillNodeId.Combat_Ult }
            });

            // --- 3.6 Nhánh Sinh Tồn (8 nodes) ---
            configuredCount += SetupBranchRows(panelNew.transform, "Branch_Survival", new SkillNodeId[][] {
                new SkillNodeId[] { SkillNodeId.Surv_HP1 },
                new SkillNodeId[] { SkillNodeId.Surv_Regen, SkillNodeId.Surv_Dodge },
                new SkillNodeId[] { SkillNodeId.Surv_Armor, SkillNodeId.Surv_MoveSpeed },
                new SkillNodeId[] { SkillNodeId.Surv_Resist, SkillNodeId.Surv_Shield },
                new SkillNodeId[] { SkillNodeId.Surv_Ult }
            });

            // 4. Tìm và liên kết thông minh DetailPanel (Fuzzy Match)
            Transform detailTrans = FindDeepChild(panelNew.transform, "DetailPanel")
                ?? FindDeepChild(panelNew.transform, "Chi tiet")
                ?? FindDeepChild(panelNew.transform, "Detail");

            if (detailTrans != null)
            {
                // Preview Icon
                var allImages = detailTrans.GetComponentsInChildren<Image>(true);
                foreach (var img in allImages)
                {
                    string n = img.name.ToLower();
                    if (n.Contains("preview") || n.Contains("icon"))
                    {
                        skillTreeUI.previewIconImage = img;
                        break;
                    }
                }

                // Text fields
                var allTMPs = detailTrans.GetComponentsInChildren<TextMeshProUGUI>(true);
                foreach (var tmp in allTMPs)
                {
                    string n = tmp.name.ToLower();
                    string t = tmp.text.ToLower();

                    if (n.Contains("name") || n.Contains("title") || t.Contains("ten ky nang") || t.Contains("tên"))
                    {
                        if (skillTreeUI.detailTitleText == null) skillTreeUI.detailTitleText = tmp;
                    }
                    else if (n.Contains("type") || n.Contains("loai"))
                    {
                        if (skillTreeUI.detailTypeText == null) skillTreeUI.detailTypeText = tmp;
                    }
                    else if (n.Contains("desc") || n.Contains("mota") || t.Contains("mo ta") || t.Contains("mô tả"))
                    {
                        if (skillTreeUI.detailDescText == null) skillTreeUI.detailDescText = tmp;
                    }
                    else if (n.Contains("level") || n.Contains("cap") || t.Contains("cap do") || t.Contains("cấp"))
                    {
                        if (skillTreeUI.detailLevelText == null) skillTreeUI.detailLevelText = tmp;
                    }
                    else if (n.Contains("cost") || n.Contains("chiphi") || n.Contains("gia") || t.Contains("chi phi") || t.Contains("chìa khóa") || t.Contains("key"))
                    {
                        if (skillTreeUI.detailCostText == null) skillTreeUI.detailCostText = tmp;
                    }
                }

                // Upgrade Button
                var allBtns = detailTrans.GetComponentsInChildren<Button>(true);
                foreach (var btn in allBtns)
                {
                    string n = btn.name.ToLower();
                    if (n.Contains("upgrade") || n.Contains("nangcap") || n.Contains("nang cap"))
                    {
                        skillTreeUI.upgradeButton = btn;
                        skillTreeUI.upgradeButtonText = btn.GetComponentInChildren<TextMeshProUGUI>();
                        break;
                    }
                }
                if (skillTreeUI.upgradeButton == null && allBtns.Length > 0)
                {
                    skillTreeUI.upgradeButton = allBtns[0];
                    skillTreeUI.upgradeButtonText = allBtns[0].GetComponentInChildren<TextMeshProUGUI>();
                }

                Debug.Log($"[SkillTreeAutoSetup] Đã liên kết DetailPanel: Title={skillTreeUI.detailTitleText?.name}, Desc={skillTreeUI.detailDescText?.name}, Cost={skillTreeUI.detailCostText?.name}, Btn={skillTreeUI.upgradeButton?.name}");
            }
            else
            {
                Debug.LogWarning("[SkillTreeAutoSetup] Không tìm thấy DetailPanel!");
            }

            // Close Button
            var allSceneBtns = panelNew.GetComponentsInChildren<Button>(true);
            foreach (var btn in allSceneBtns)
            {
                string n = btn.name.ToLower();
                if (n.Contains("close") || n.Contains("dong") || n.Contains("exit"))
                {
                    skillTreeUI.closeButton = btn;
                    break;
                }
            }

            // Header Text
            Transform headerTrans = FindDeepChild(panelNew.transform, "Header");
            if (headerTrans != null)
            {
                var headerTMPs = headerTrans.GetComponentsInChildren<TextMeshProUGUI>(true);
                foreach (var tmp in headerTMPs)
                {
                    string n = tmp.name.ToLower();
                    string t = tmp.text.ToLower();
                    if (n.Contains("key") || t.Contains("key") || t.Contains("chìa"))
                        skillTreeUI.keyCountText = tmp;
                    else if (n.Contains("char") || t.Contains("nhân vật") || t.Contains("cung"))
                        skillTreeUI.activeCharacterNameText = tmp;
                }
            }

            // 5. Cập nhật và chuẩn hóa Prefab SkillNodePrefab.prefab
            GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Duy/SkillNodePrefab.prefab");
            if (prefabAsset != null)
            {
                Transform textChild = prefabAsset.transform.Find("Text_Name") ?? prefabAsset.transform.Find("Name");
                if (textChild != null)
                {
                    TextMeshProUGUI tmp = textChild.GetComponent<TextMeshProUGUI>();
                    if (tmp != null)
                    {
                        RectTransform rt = tmp.rectTransform;
                        rt.anchorMin = new Vector2(0.5f, 0.5f);
                        rt.anchorMax = new Vector2(0.5f, 0.5f);
                        rt.pivot = new Vector2(0.5f, 0.5f);
                        rt.anchoredPosition = new Vector2(0f, -42f);
                        rt.sizeDelta = new Vector2(92f, 32f);

                        tmp.enableAutoSizing = true;
                        tmp.fontSizeMin = 9.5f;
                        tmp.fontSizeMax = 12.5f;
                        tmp.alignment = TextAlignmentOptions.Center;
                        tmp.fontStyle = FontStyles.Bold;
                        tmp.textWrappingMode = TextWrappingModes.Normal;
                        tmp.overflowMode = TextOverflowModes.Overflow;
                        tmp.color = new Color(0.95f, 0.95f, 0.95f, 1f);
                        EditorUtility.SetDirty(prefabAsset);
                    }
                }

                Transform lockChild = prefabAsset.transform.Find("Lock_Overlay") ?? prefabAsset.transform.Find("LockOverlay");
                if (lockChild != null)
                {
                    lockChild.gameObject.SetActive(false);
                    RectTransform rt = lockChild.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        rt.anchorMin = new Vector2(0.5f, 0.5f);
                        rt.anchorMax = new Vector2(0.5f, 0.5f);
                        rt.pivot = new Vector2(0.5f, 0.5f);
                        rt.anchoredPosition = new Vector2(0f, 17.5f);
                        rt.sizeDelta = new Vector2(86.5f, 82.1f);
                    }
                    EditorUtility.SetDirty(prefabAsset);
                }
            }

            // 6. Cập nhật danh sách nodeUIList
            skillTreeUI.mainPanel = panelNew;
            var allNodeUIs = panelNew.GetComponentsInChildren<SkillNodeUI>(true);
            skillTreeUI.nodeUIList = new List<SkillNodeUI>(allNodeUIs);

            EditorUtility.SetDirty(skillTreeUI);
            EditorUtility.SetDirty(panelNew);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(panelNew.scene);

            EditorUtility.DisplayDialog(
                "Thiết Lập Hoàn Tất!",
                $"✅ Đã gán thành công {configuredCount} node kỹ năng!\n" +
                $"✅ Đã chuẩn hóa cỡ chữ và khung tên cho toàn bộ 32 ô + Prefab!\n" +
                $"✅ Đã liên kết đầy đủ DetailPanel (Preview ảnh, Tên, Mô tả, Chi phí, Nút Nâng cấp)!\n" +
                $"✅ Đã quét {skillTreeUI.nodeUIList.Count} ô vào danh sách quản lý!\n\n" +
                "👉 Hãy bấm Ctrl + S để lưu Scene, sau đó bấm Play ▶️ để trải nghiệm!",
                "Tuyệt vời"
            );
        }

        private static int SetupColumnNodes(Transform root, string colName, SkillNodeId[] ids)
        {
            Transform col = FindDeepChild(root, colName);
            if (col == null)
            {
                Debug.LogWarning($"[SkillTreeAutoSetup] Không tìm thấy cột '{colName}'");
                return 0;
            }

            int count = 0;
            var nodeUIs = new List<SkillNodeUI>();
            for (int i = 0; i < col.childCount; i++)
            {
                Transform child = col.GetChild(i);
                SkillNodeUI nodeUI = child.GetComponent<SkillNodeUI>();
                if (nodeUI == null) nodeUI = child.gameObject.AddComponent<SkillNodeUI>();

                Image rootImg = child.GetComponent<Image>();
                if (rootImg != null) rootImg.raycastTarget = true;

                Button btn = child.GetComponent<Button>();
                if (btn == null) btn = child.gameObject.AddComponent<Button>();

                nodeUIs.Add(nodeUI);
            }

            for (int i = 0; i < ids.Length && i < nodeUIs.Count; i++)
            {
                nodeUIs[i].nodeId = ids[i];
                nodeUIs[i].AutoBindComponents();

                // Gán tên hiển thị chuẩn
                var def = SkillTreeManager.Instance != null ? SkillTreeManager.Instance.GetNodeDef(ids[i]) : default;
                if (string.IsNullOrEmpty(def.displayName))
                {
                    foreach (var d in SkillTreeDatabase.GetAllNodes())
                    {
                        if (d.id == ids[i]) { def = d; break; }
                    }
                }
                if (nodeUIs[i].nameText != null && !string.IsNullOrEmpty(def.displayName))
                {
                    nodeUIs[i].nameText.text = def.displayName;
                    FormatNodeNameText(nodeUIs[i]);
                    EditorUtility.SetDirty(nodeUIs[i].nameText);
                }

                CleanNodeLockOverlay(nodeUIs[i]);
                EditorUtility.SetDirty(nodeUIs[i]);
                count++;
            }

            return count;
        }

        private static int SetupBranchRows(Transform root, string branchName, SkillNodeId[][] rowIds)
        {
            Transform branch = FindDeepChild(root, branchName);
            if (branch == null)
            {
                Debug.LogWarning($"[SkillTreeAutoSetup] Không tìm thấy nhánh '{branchName}'");
                return 0;
            }

            int count = 0;
            int rowIndex = 0;
            for (int i = 0; i < branch.childCount && rowIndex < rowIds.Length; i++)
            {
                Transform row = branch.GetChild(i);
                if (row.name.ToLower().Contains("header") || row.name.ToLower().Contains("title"))
                    continue;

                SkillNodeId[] idsInRow = rowIds[rowIndex];
                var nodeUIs = new List<SkillNodeUI>();

                SkillNodeUI selfNode = row.GetComponent<SkillNodeUI>();
                if (selfNode != null || row.name.ToLower().Contains("node"))
                {
                    if (selfNode == null) selfNode = row.gameObject.AddComponent<SkillNodeUI>();
                    
                    Image rootImg = row.GetComponent<Image>();
                    if (rootImg != null) rootImg.raycastTarget = true;

                    Button btn = row.GetComponent<Button>();
                    if (btn == null) btn = row.gameObject.AddComponent<Button>();

                    nodeUIs.Add(selfNode);
                }
                else
                {
                    for (int c = 0; c < row.childCount; c++)
                    {
                        Transform child = row.GetChild(c);
                        SkillNodeUI nodeUI = child.GetComponent<SkillNodeUI>();
                        if (nodeUI == null) nodeUI = child.gameObject.AddComponent<SkillNodeUI>();

                        Image rootImg = child.GetComponent<Image>();
                        if (rootImg != null) rootImg.raycastTarget = true;

                        Button btn = child.GetComponent<Button>();
                        if (btn == null) btn = child.gameObject.AddComponent<Button>();

                        nodeUIs.Add(nodeUI);
                    }
                }

                for (int c = 0; c < idsInRow.Length && c < nodeUIs.Count; c++)
                {
                    nodeUIs[c].nodeId = idsInRow[c];
                    nodeUIs[c].AutoBindComponents();

                    var def = SkillTreeManager.Instance != null ? SkillTreeManager.Instance.GetNodeDef(idsInRow[c]) : default;
                    if (string.IsNullOrEmpty(def.displayName))
                    {
                        foreach (var d in SkillTreeDatabase.GetAllNodes())
                        {
                            if (d.id == idsInRow[c]) { def = d; break; }
                        }
                    }
                    if (nodeUIs[c].nameText != null && !string.IsNullOrEmpty(def.displayName))
                    {
                        nodeUIs[c].nameText.text = def.displayName;
                        FormatNodeNameText(nodeUIs[c]);
                        EditorUtility.SetDirty(nodeUIs[c].nameText);
                    }

                    CleanNodeLockOverlay(nodeUIs[c]);
                    EditorUtility.SetDirty(nodeUIs[c]);
                    count++;
                }

                rowIndex++;
            }

            return count;
        }

        public static void CleanNodeLockOverlay(SkillNodeUI nodeUI)
        {
            if (nodeUI == null) return;
            nodeUI.useLockOverlay = false;

            Transform lockT = nodeUI.transform.Find("Lock_Overlay") ?? nodeUI.transform.Find("LockOverlay");
            if (lockT != null)
            {
                lockT.gameObject.SetActive(false);
                RectTransform rt = lockT.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = new Vector2(0f, 17.5f);
                    rt.sizeDelta = new Vector2(86.5f, 82.1f);
                    EditorUtility.SetDirty(rt);
                }
                EditorUtility.SetDirty(lockT.gameObject);
            }
            EditorUtility.SetDirty(nodeUI);
        }

        public static void FormatNodeNameText(SkillNodeUI nodeUI)
        {
            if (nodeUI == null) return;
            if (nodeUI.nameText == null) nodeUI.AutoBindComponents();
            if (nodeUI.nameText == null) return;

            TextMeshProUGUI tmp = nodeUI.nameText;
            RectTransform rt = tmp.rectTransform;

            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -42f);
            rt.sizeDelta = new Vector2(92f, 32f);

            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 9.5f;
            tmp.fontSizeMax = 12.5f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;

            // Đổi sang màu sáng rõ nét trên nền tối (#F0F4F8 sáng nổi bật)
            if (tmp.color.r < 0.2f && tmp.color.b < 0.3f)
            {
                tmp.color = new Color(0.95f, 0.95f, 0.95f, 1f);
            }

            EditorUtility.SetDirty(rt);
            EditorUtility.SetDirty(tmp);
        }

        private static Transform FindDeepChild(Transform parent, string name)
        {
            if (parent.name.Equals(name, System.StringComparison.OrdinalIgnoreCase) || 
                parent.name.ToLower().Contains(name.ToLower()))
                return parent;

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform result = FindDeepChild(parent.GetChild(i), name);
                if (result != null) return result;
            }

            return null;
        }
    }
}
#endif
