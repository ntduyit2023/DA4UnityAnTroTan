using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Nhan
{
    /// <summary>
    /// ====================================================================================
    /// KEY GUIDE HUD (HƯỚNG DẪN PHÍM TẮT PUBG STYLE - OBSIDIAN DARK FANTASY)
    /// ====================================================================================
    /// - Hiển thị danh sách phím tắt hữu ích ở cạnh trái (dưới PartyHUD, tách rời và rõ ràng).
    /// - Phong cách Obsidian bán trong suốt (mờ mờ, tinh tế), ăn khớp với PartyHUD & SkillHUD.
    /// - Nhấn F1 để Bật/Tắt (lưu tùy chọn vào PlayerPrefs).
    /// - Tự động mờ bớt khi người chơi đang di chuyển hoặc tấn công để không che màn hình.
    /// - Tự động duy trì và định vị qua TẤT CẢ các Scene (SANH -> MAP -> Map2) thông qua SceneManager listener.
    /// ====================================================================================
    /// </summary>
    [DisallowMultipleComponent]
    public class UI_KeyGuideHUD : MonoBehaviour
    {
        public static UI_KeyGuideHUD Instance { get; private set; }

        [Header("=== CÀI ĐẶT PHÍM TẮT ===")]
        [SerializeField] private KeyCode toggleKey = KeyCode.F1;

        [Header("=== ĐỘ TRONG SUỐT (ALPHA) ===")]
        [Range(0.1f, 1f)] [SerializeField] private float idleAlpha = 0.58f;     // Mờ nhẹ thanh lịch khi đứng yên
        [Range(0.05f, 1f)] [SerializeField] private float combatAlpha = 0.22f;  // Mờ nhiều hơn khi đang chạy/đánh
        [SerializeField] private float fadeSpeed = 8f;

        [Header("=== VỊ TRÍ & KÍCH THƯỚC ===")]
        [SerializeField] private Vector2 defaultAnchoredPos = new Vector2(16f, -325f);
        [SerializeField] private float spacingBelowPartyHUD = 36f; // Tách rời rõ ràng khỏi thẻ tướng phía trên
        [SerializeField] private float uiScale = 1.0f;             // Phóng to rõ ràng, dễ nhìn hơn

        private CanvasGroup canvasGroup;
        private RectTransform rectTransform;
        private GameObject fullPanelObj;
        private GameObject miniPillObj;
        private bool isVisible = true;
        private float currentAlpha = 0.58f;
        private float lastCombatActionTime = -99f;
        private PartyHUD cachedPartyHUD;
        private TMP_FontAsset cachedFont;

        private const string PREF_KEY_VISIBLE = "KEY_GUIDE_VISIBLE";

        // ====================================================================================
        // LIFECYCLE TOÀN CỤC: TỰ ĐỘNG LẮNG NGHE SỰ KIỆN CHUYỂN SCENE (SANH -> MAP -> Map2)
        // ====================================================================================
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitGlobalLifecycle()
        {
            var runnerGO = new GameObject("[KeyGuideHUD_GlobalRunner]");
            DontDestroyOnLoad(runnerGO);
            runnerGO.hideFlags = HideFlags.HideAndDontSave;
            runnerGO.AddComponent<KeyGuideSceneHook>();
        }

        private class KeyGuideSceneHook : MonoBehaviour
        {
            private void OnEnable()
            {
                UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            }

            private void OnDisable()
            {
                UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            }

            private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
            {
                StartCoroutine(EnsureInNewSceneRoutine());
            }

            private IEnumerator EnsureInNewSceneRoutine()
            {
                // Chờ 1 frame để scene mới hoàn tất nạp các GameObject UI (PlayerHUD, PartyHUD, Canvas)
                yield return null;
                var hud = EnsureInstanceInScene();
                if (hud != null)
                {
                    // Chờ thêm 1 frame nữa để LayoutGroup hoàn thành tính toán vị trí thực tế
                    yield return null;
                    hud.RefreshPosition();
                }
            }
        }

        public static UI_KeyGuideHUD EnsureInstanceInScene()
        {
            var existing = FindFirstObjectByType<UI_KeyGuideHUD>();
            if (existing != null)
            {
                existing.RefreshPosition();
                return existing;
            }

            Transform targetParent = null;

            // 1. Ưu tiên gắn trực tiếp cùng cấp với PartyHUD (cùng bên trong PlayerHUD)
            var partyHUD = FindFirstObjectByType<PartyHUD>();
            if (partyHUD != null && partyHUD.transform.parent != null)
            {
                targetParent = partyHUD.transform.parent;
            }

            // 2. Tìm PlayerHUD
            if (targetParent == null)
            {
                var playerHUD = GameObject.Find("PlayerHUD");
                if (playerHUD != null) targetParent = playerHUD.transform;
            }

            // 3. Fallback sang Canvas overlay
            if (targetParent == null)
            {
                var allCanvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
                foreach (var c in allCanvases)
                {
                    if (c.renderMode == RenderMode.ScreenSpaceOverlay || c.name.Contains("Canvas") || c.name.Contains("HUD"))
                    {
                        targetParent = c.transform;
                        break;
                    }
                }
            }

            if (targetParent == null) return null;

            var guideGO = new GameObject("KeyGuideHUD", typeof(RectTransform), typeof(CanvasGroup), typeof(UI_KeyGuideHUD));
            guideGO.transform.SetParent(targetParent, false);

            var comp = guideGO.GetComponent<UI_KeyGuideHUD>();
            comp.BuildUI();
            comp.RefreshPosition();
            return comp;
        }

        private void Awake()
        {
            Instance = this;
            rectTransform = GetComponent<RectTransform>();
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

            isVisible = PlayerPrefs.GetInt(PREF_KEY_VISIBLE, 1) == 1;
            currentAlpha = isVisible ? idleAlpha : 0f;
            canvasGroup.alpha = currentAlpha;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            if (fullPanelObj == null || miniPillObj == null)
            {
                BuildUI();
            }
            RefreshPosition();
            UpdatePanelStates(immediate: true);
        }

        private void Update()
        {
            // Nhấn F1 để Bật / Tắt bảng hướng dẫn
            if (Input.GetKeyDown(toggleKey))
            {
                ToggleGuide();
            }

            // Nhận diện trạng thái di chuyển / chiến đấu để tự động làm mờ nhẹ bảng
            bool isActionPressed = Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.05f ||
                                  Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow) ||
                                  Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.UpArrow) ||
                                  Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.X);

            if (isActionPressed)
            {
                lastCombatActionTime = Time.unscaledTime;
            }

            // Tính toán alpha mục tiêu
            float targetAlpha;
            if (!isVisible)
            {
                targetAlpha = 0.40f; // Mini pill mờ nhẹ khi ẩn
            }
            else
            {
                bool inCombat = (Time.unscaledTime - lastCombatActionTime) < 0.8f;
                targetAlpha = inCombat ? combatAlpha : idleAlpha;
            }

            // Lerp mờ mượt mà
            if (canvasGroup != null)
            {
                currentAlpha = Mathf.MoveTowards(currentAlpha, targetAlpha, Time.unscaledDeltaTime * fadeSpeed);
                canvasGroup.alpha = currentAlpha;
            }
        }

        private void LateUpdate()
        {
            // Định kỳ căn chỉnh lại vị trí nếu PartyHUD thay đổi hoặc resize
            if (Time.frameCount % 30 == 0)
            {
                RefreshPosition();
            }
        }

        public void ToggleGuide()
        {
            isVisible = !isVisible;
            PlayerPrefs.SetInt(PREF_KEY_VISIBLE, isVisible ? 1 : 0);
            PlayerPrefs.Save();

            // Âm thanh phản hồi UI click
            Game.Audio.GameSFX.PlayUIButtonClick();

            UpdatePanelStates(immediate: false);
        }

        private void UpdatePanelStates(bool immediate)
        {
            if (fullPanelObj != null) fullPanelObj.SetActive(isVisible);
            if (miniPillObj != null) miniPillObj.SetActive(!isVisible);

            if (immediate && canvasGroup != null)
            {
                currentAlpha = isVisible ? idleAlpha : 0.40f;
                canvasGroup.alpha = currentAlpha;
            }
        }

        public void RefreshPosition()
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            if (rectTransform == null) return;

            // Neo ở góc trên - bên trái (Top-Left)
            rectTransform.anchorMin = new Vector2(0f, 1f);
            rectTransform.anchorMax = new Vector2(0f, 1f);
            rectTransform.pivot = new Vector2(0f, 1f);
            rectTransform.localScale = new Vector3(uiScale, uiScale, 1f);

            // Kiểm tra vị trí PartyHUD để đặt cách một khoảng rộng rãi bên dưới
            if (cachedPartyHUD == null) cachedPartyHUD = FindFirstObjectByType<PartyHUD>();

            if (cachedPartyHUD != null && cachedPartyHUD.gameObject.activeInHierarchy)
            {
                var partyRect = cachedPartyHUD.GetComponent<RectTransform>();
                if (partyRect != null)
                {
                    // Lấy vị trí Y thực tế của PartyHUD
                    float partyY = partyRect.anchoredPosition.y;
                    float partyHeight = partyRect.rect.height * partyRect.localScale.y;
                    if (partyHeight <= 1f) partyHeight = 126f; // Tiêu chuẩn 2 thẻ tướng

                    float targetY = partyY - partyHeight - spacingBelowPartyHUD;
                    rectTransform.anchoredPosition = new Vector2(partyRect.anchoredPosition.x, targetY);
                    return;
                }
            }

            rectTransform.anchoredPosition = defaultAnchoredPos;
        }

        // ====================================================================================
        // KHỞI TẠO VÀ DỰNG GIAO DIỆN PRO BẰNG CODE (KÍCH THƯỚC LỚN RÕ RÀNG, CHUẨN OBSIDIAN)
        // ====================================================================================
        private void BuildUI()
        {
            // Dọn các GameObject con cũ nếu có
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(transform.GetChild(i).gameObject);
            }

            cachedFont = GetBestFont();
            var plateSprite = Resources.Load<Sprite>("Obsidian beveled plate");

            // ----------------------------------------------------
            // 1. FULL PANEL (BẢNG ĐẦY ĐỦ CÁC PHÍM - RỘNG RÃI & RÕ NÉT)
            // ----------------------------------------------------
            fullPanelObj = new GameObject("FullPanel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            fullPanelObj.transform.SetParent(transform, false);

            var fullRect = fullPanelObj.GetComponent<RectTransform>();
            fullRect.anchorMin = new Vector2(0f, 1f);
            fullRect.anchorMax = new Vector2(0f, 1f);
            fullRect.pivot = new Vector2(0f, 1f);
            fullRect.anchoredPosition = Vector2.zero;
            fullRect.sizeDelta = new Vector2(285f, 250f);

            var fullImg = fullPanelObj.GetComponent<Image>();
            if (plateSprite != null)
            {
                fullImg.sprite = plateSprite;
                fullImg.type = Image.Type.Sliced;
                fullImg.color = new Color(0.10f, 0.10f, 0.14f, 0.78f);
            }
            else
            {
                fullImg.color = new Color(0.08f, 0.08f, 0.12f, 0.85f);
            }

            var fullVLayout = fullPanelObj.GetComponent<VerticalLayoutGroup>();
            fullVLayout.padding = new RectOffset(12, 12, 10, 10);
            fullVLayout.spacing = 5f;
            fullVLayout.childAlignment = TextAnchor.UpperLeft;
            fullVLayout.childControlWidth = true;
            fullVLayout.childControlHeight = false;
            fullVLayout.childForceExpandWidth = true;
            fullVLayout.childForceExpandHeight = false;

            var fullFitter = fullPanelObj.GetComponent<ContentSizeFitter>();
            fullFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fullFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // --- HEADER ---
            CreateHeader(fullPanelObj.transform);

            // --- DIVIDER LINE ---
            CreateDivider(fullPanelObj.transform);

            // --- DANH SÁCH CÁC HÀNG PHÍM ---
            CreateKeyRow(fullPanelObj.transform, new[] { "Tab", "I" }, "Túi Đồ & Trang Bị");
            CreateKeyRow(fullPanelObj.transform, new[] { "T" }, "Bảng Kỹ Năng");
            CreateKeyRow(fullPanelObj.transform, new[] { "J" }, "Nhật Ký Nhiệm Vụ");
            CreateKeyRow(fullPanelObj.transform, new[] { "E" }, "Tương Tác / Rương");
            CreateKeyRow(fullPanelObj.transform, new[] { "1", "2", "3" }, "Đổi Nhân Vật");
            CreateKeyRow(fullPanelObj.transform, new[] { "Esc" }, "Menu / Đóng Bảng");

            // ----------------------------------------------------
            // 2. MINI PILL (THANH THU GỌN KHI ẨN - NHẤN F1 HOẶC CLICK ĐỂ MỞ)
            // ----------------------------------------------------
            miniPillObj = new GameObject("MiniPill", typeof(RectTransform), typeof(Image), typeof(Button), typeof(HorizontalLayoutGroup));
            miniPillObj.transform.SetParent(transform, false);

            var miniRect = miniPillObj.GetComponent<RectTransform>();
            miniRect.anchorMin = new Vector2(0f, 1f);
            miniRect.anchorMax = new Vector2(0f, 1f);
            miniRect.pivot = new Vector2(0f, 1f);
            miniRect.anchoredPosition = Vector2.zero;
            miniRect.sizeDelta = new Vector2(160f, 28f);

            var miniImg = miniPillObj.GetComponent<Image>();
            if (plateSprite != null)
            {
                miniImg.sprite = plateSprite;
                miniImg.type = Image.Type.Sliced;
                miniImg.color = new Color(0.10f, 0.10f, 0.14f, 0.85f);
            }
            else
            {
                miniImg.color = new Color(0.1f, 0.1f, 0.15f, 0.9f);
            }

            var miniBtn = miniPillObj.GetComponent<Button>();
            miniBtn.onClick.AddListener(ToggleGuide);

            var miniHLayout = miniPillObj.GetComponent<HorizontalLayoutGroup>();
            miniHLayout.padding = new RectOffset(8, 8, 3, 3);
            miniHLayout.spacing = 8f;
            miniHLayout.childAlignment = TextAnchor.MiddleCenter;
            miniHLayout.childControlWidth = false;
            miniHLayout.childControlHeight = true;

            // Badge [F1]
            CreateBadge(miniPillObj.transform, "F1", 28f);

            // Label "Phím Tắt"
            var miniTextGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            miniTextGO.transform.SetParent(miniPillObj.transform, false);
            var miniTMP = miniTextGO.GetComponent<TextMeshProUGUI>();
            if (cachedFont != null) miniTMP.font = cachedFont;
            miniTMP.text = "Phím Tắt [F1]";
            miniTMP.fontSize = 13f;
            miniTMP.color = new Color(0.88f, 0.88f, 0.92f, 0.9f);
            miniTMP.alignment = TextAlignmentOptions.MidlineLeft;
            miniTMP.enableWordWrapping = false;
            var miniTextRect = miniTextGO.GetComponent<RectTransform>();
            miniTextRect.sizeDelta = new Vector2(100f, 22f);
        }

        private void CreateHeader(Transform parent)
        {
            var headerGO = new GameObject("Header", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            headerGO.transform.SetParent(parent, false);

            var headerRect = headerGO.GetComponent<RectTransform>();
            headerRect.sizeDelta = new Vector2(260f, 24f);

            var layout = headerGO.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;

            // Tiêu đề
            var titleGO = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGO.transform.SetParent(headerGO.transform, false);
            var titleTMP = titleGO.GetComponent<TextMeshProUGUI>();
            if (cachedFont != null) titleTMP.font = cachedFont;
            titleTMP.text = "PHÍM TẮT";
            titleTMP.fontSize = 13.5f;
            titleTMP.fontStyle = FontStyles.Bold;
            titleTMP.color = new Color(0.94f, 0.80f, 0.54f, 1f); // Vàng đồng Obsidian sáng
            titleTMP.alignment = TextAlignmentOptions.MidlineLeft;
            titleTMP.enableWordWrapping = false;
            titleGO.GetComponent<RectTransform>().sizeDelta = new Vector2(120f, 22f);

            // Gợi ý bấm F1 để ẩn
            var hintGO = new GameObject("HintF1", typeof(RectTransform), typeof(TextMeshProUGUI));
            hintGO.transform.SetParent(headerGO.transform, false);
            var hintTMP = hintGO.GetComponent<TextMeshProUGUI>();
            if (cachedFont != null) hintTMP.font = cachedFont;
            hintTMP.text = "[F1] Ẩn";
            hintTMP.fontSize = 11.5f;
            hintTMP.color = new Color(0.70f, 0.68f, 0.65f, 0.85f);
            hintTMP.alignment = TextAlignmentOptions.MidlineRight;
            hintTMP.enableWordWrapping = false;
            hintGO.GetComponent<RectTransform>().sizeDelta = new Vector2(80f, 22f);
        }

        private void CreateDivider(Transform parent)
        {
            var lineGO = new GameObject("Divider", typeof(RectTransform), typeof(Image));
            lineGO.transform.SetParent(parent, false);
            var rect = lineGO.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(260f, 1.5f);
            var img = lineGO.GetComponent<Image>();
            img.color = new Color(0.65f, 0.52f, 0.35f, 0.40f); // Chỉ vàng mờ sang trọng
        }

        private void CreateKeyRow(Transform parent, string[] keys, string actionLabel)
        {
            var rowGO = new GameObject("Row_" + actionLabel, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rowGO.transform.SetParent(parent, false);

            var rowRect = rowGO.GetComponent<RectTransform>();
            rowRect.sizeDelta = new Vector2(260f, 25f);

            var hLayout = rowGO.GetComponent<HorizontalLayoutGroup>();
            hLayout.spacing = 10f;
            hLayout.childAlignment = TextAnchor.MiddleLeft;
            hLayout.childControlWidth = false;
            hLayout.childControlHeight = true;

            // Nhóm Badge phím bấm (rộng rãi để các phím không bị đè nhau)
            var badgeGroupGO = new GameObject("BadgeGroup", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            badgeGroupGO.transform.SetParent(rowGO.transform, false);

            var badgeGroupRect = badgeGroupGO.GetComponent<RectTransform>();
            badgeGroupRect.sizeDelta = new Vector2(82f, 22f);

            var bgLayout = badgeGroupGO.GetComponent<HorizontalLayoutGroup>();
            bgLayout.spacing = 4f;
            bgLayout.childAlignment = TextAnchor.MiddleLeft;
            bgLayout.childControlWidth = false;
            bgLayout.childControlHeight = true;

            foreach (var k in keys)
            {
                float width = k.Length > 2 ? 36f : 23f;
                CreateBadge(badgeGroupGO.transform, k, width);
            }

            // Nhãn hành động (chữ to rõ, dễ đọc hơn hẳn)
            var actionGO = new GameObject("ActionText", typeof(RectTransform), typeof(TextMeshProUGUI));
            actionGO.transform.SetParent(rowGO.transform, false);

            var actionRect = actionGO.GetComponent<RectTransform>();
            actionRect.sizeDelta = new Vector2(165f, 22f);

            var actionTMP = actionGO.GetComponent<TextMeshProUGUI>();
            if (cachedFont != null) actionTMP.font = cachedFont;
            actionTMP.text = actionLabel;
            actionTMP.fontSize = 13.5f;
            actionTMP.color = new Color(0.88f, 0.88f, 0.92f, 0.92f);
            actionTMP.alignment = TextAlignmentOptions.MidlineLeft;
            actionTMP.enableWordWrapping = false;
            actionTMP.overflowMode = TextOverflowModes.Overflow;
        }

        private void CreateBadge(Transform parent, string keyText, float width)
        {
            var badgeGO = new GameObject("Key_" + keyText, typeof(RectTransform), typeof(Image), typeof(Outline));
            badgeGO.transform.SetParent(parent, false);

            var badgeRect = badgeGO.GetComponent<RectTransform>();
            badgeRect.sizeDelta = new Vector2(width, 21f);

            var img = badgeGO.GetComponent<Image>();
            img.color = new Color(0.18f, 0.16f, 0.22f, 0.92f); // Nền phím cơ đen tím

            var outline = badgeGO.GetComponent<Outline>();
            outline.effectColor = new Color(0.76f, 0.62f, 0.38f, 0.75f); // Viền vàng đồng rõ hơn
            outline.effectDistance = new Vector2(1f, -1f);

            var textGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGO.transform.SetParent(badgeGO.transform, false);

            var textRect = textGO.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;
            textRect.anchoredPosition = Vector2.zero;

            var tmp = textGO.GetComponent<TextMeshProUGUI>();
            if (cachedFont != null) tmp.font = cachedFont;
            tmp.text = keyText;
            tmp.fontSize = 11.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = new Color(0.96f, 0.90f, 0.74f, 1f); // Chữ vàng sáng rõ
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableWordWrapping = false;
        }

        private static TMP_FontAsset GetBestFont()
        {
            try
            {
                var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
                if (fonts != null)
                {
                    foreach (var f in fonts)
                    {
                        if (f != null && (f.name.Contains("Vietnamese") || f.name.Contains("Arial")))
                            return f;
                    }
                    foreach (var f in fonts)
                    {
                        if (f != null && f.name.Contains("ThaleahFat"))
                            return f;
                    }
                }
            }
            catch { }

            return TMP_Settings.defaultFontAsset;
        }
    }
}
