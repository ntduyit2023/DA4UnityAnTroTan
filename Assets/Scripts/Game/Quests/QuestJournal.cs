using Game.CharacterSystem;
using Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Quests
{
    internal sealed class QuestJournal : MonoBehaviour
    {
        private GameObject panel, prompt;
        private SpriteRenderer npc;
        private Sprite[] frames;
        private RectTransform frame;
        private TextMeshProUGUI heading, objective, details, balance, feedback;
        private readonly Button[] rows = new Button[5];
        private readonly TextMeshProUGUI[] rowText = new TextMeshProUGUI[5];
        private readonly TextMeshProUGUI[] rowStatus = new TextMeshProUGUI[5];
        private Button action, swap, switchHero;
        private TextMeshProUGUI swapText;
        private QuestLog.Task pendingSwap;
        private TextMeshProUGUI actionText;
        private int selected;
        private bool lobby;
        private string previousHero;
        private int previousRevision;
        private long displayedSecond = -1;
        private TextMeshProUGUI clock, notice;
        private Image progressFill;
        private static readonly Color Rose = new Color32(239,143,157,255);
        private static readonly Color Green = new Color32(179,211,158,255);

        private static readonly Color Gold = new Color32(238,190,123,255);
        private static readonly Color Paper = new Color32(244,227,207,255);
        private static readonly Color Blue = new Color32(126,216,229,255);

        private void Start()
        {
            lobby = gameObject.scene.path == QuestLog.Lobby;
            if (lobby) CreateScout();
        }

        private void CreateScout()
        {
            var gate = FindFirstObjectByType<NPCStartGameInteraction>();
            frames = Resources.LoadAll<Sprite>("Quests/LamDau");
            if (frames.Length == 0 || !gate) return;
            System.Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            transform.position = new Vector3(-2.5f, -7.78f, gate.transform.position.z);
            var actor = new GameObject("Lâm Dấu", typeof(SpriteRenderer));
            actor.transform.SetParent(transform, false);
            npc = actor.GetComponent<SpriteRenderer>();
            npc.sprite = frames[0];
            var reference = gate.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var renderer in reference)
            {
                if (!renderer.enabled || !renderer.sprite) continue;
                npc.sortingLayerID = renderer.sortingLayerID;
                npc.sortingOrder = renderer.sortingOrder;
                npc.sharedMaterial = renderer.sharedMaterial;
                break;
            }
            var source = gate.transform.Find("Canvas");
            if (!source) return;
            var world = Instantiate(source.gameObject, transform, false);
            ((RectTransform)world.transform).anchoredPosition = new Vector2(0f, 3.4f);
            var bg = world.transform.Find("PromptBG");
            if (!bg) return;
            prompt = bg.gameObject;
            var label = bg.GetComponentInChildren<TMP_Text>(true);
            if (label) label.text = "[E] Tương tác";
            prompt.SetActive(false);
        }

        private bool InRange()
        {
            var player = CharacterManager.Instance?.ActiveCharacterTransform;
            return lobby && npc && player && Vector2.Distance(player.position, transform.position + Vector3.up * .55f) <= 2.35f;
        }

        private void Update()
        {
            if (Nhan.ReviveStonePickup.BlocksInput) return;
            long now = QuestLog.UtcNow;
            if (displayedSecond != now)
            {
                displayedSecond = now;
                QuestLog.Tick(now);
                if (panel && panel.activeSelf) Refresh();
            }
            if (npc) npc.sprite = frames[Mathf.FloorToInt(Time.unscaledTime * 8f) % frames.Length];
            bool near = InRange();
            bool showing = panel && panel.activeSelf;
            if (prompt) prompt.SetActive(near && !showing);
            if (showing && ((lobby && !near) || Input.GetKeyDown(KeyCode.Escape)))
            {
                Close();
                return;
            }
            if ((near && Input.GetKeyDown(KeyCode.E)) || (!lobby && Input.GetKeyDown(KeyCode.J)))
            {
                if (showing) Close();
                else if (Time.timeScale > 0f) Open(near);
                return;
            }
            if (showing && (previousHero != QuestLog.ActiveHero || previousRevision != QuestLog.Revision)) Refresh();
        }

        private void Open(bool fromLobbyNpc = false)
        {
            if (!panel) Build();
            pendingSwap = null;
            panel.SetActive(true);
            Refresh();

            if (fromLobbyNpc && lobby)
            {
                Game.Audio.GameSFX.PlayScoutGreeting();
            }
        }

        private void Close()
        {
            if (panel) panel.SetActive(false);
            Game.Audio.GameSFX.StopVoice();
        }

        private void Build()
        {
            var canvasObject = new GameObject("Sổ nhiệm vụ", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.GetComponent<Canvas>().sortingOrder = 180;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            panel = new GameObject("Bảng Lâm Dấu", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasObject.transform, false);
            frame = ObsidianMenuSkin.Prepare(panel, new Vector2(970, 518)).Frame;
            Ornament(27, 30, 13, Gold);
            Label("Sổ nhiệm vụ", 52, 17, 620, 43, 32, Gold);
            balance = Label("", 30, 60, 700, 29, 18, Blue);
            ButtonAt("ĐÓNG", 824, 26, 116, 42, () =>
            {
                Game.Audio.GameSFX.PlayUIButtonClick();
                Close();
            });
            ObsidianMenuSkin.Divider(frame, 98, Gold);
            Ornament(478, 92, 12, Gold);
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                rows[i] = ButtonAt("", 28, 120 + i * 63, 380, 54, () => { selected = index; pendingSwap = null; Refresh(); });
                rowText[i] = rows[i].GetComponentInChildren<TextMeshProUGUI>();
                var row = (RectTransform)rows[i].transform;
                ObsidianMenuSkin.SetText(rowText[i], row, new Vector2(34, 7), new Vector2(322, 21),
                    20, Paper, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                rowStatus[i] = ObsidianMenuSkin.NewLabel(row, "Quest status", "");
                ObsidianMenuSkin.SetText(rowStatus[i], row, new Vector2(34, 30), new Vector2(322, 16),
                    14, Paper, TextAlignmentOptions.MidlineLeft);
                FitRowLine(rowText[i]);
                FitRowLine(rowStatus[i]);
                var mark = Label(i < 3 ? "+" : "=", 40, 130 + i * 63, 20, 33, 16, i < 3 ? Gold : Blue);
                mark.transform.SetAsLastSibling();
            }

            PanelImage("Nền chi tiết", new Vector2(426, 116), new Vector2(516, 329), new Color32(24,20,30,255));
            PanelImage("Viền chi tiết", new Vector2(426, 116), new Vector2(2, 329), new Color32(117,77,53,255));
            heading = Label("", 448, 130, 462, 40, 28, Gold);
            details = Label("", 448, 174, 462, 32, 18, Blue);
            objective = Label("", 448, 216, 462, 61, 21, Paper);
            clock = Label("", 448, 285, 462, 32, 19, Gold);
            PanelImage("Thanh tiến độ", new Vector2(448, 324), new Vector2(462, 8), new Color32(11,10,17,255));
            progressFill = PanelImage("Tiến độ", new Vector2(448, 324), new Vector2(462, 8), Gold);
            feedback = Label("", 448, 346, 462, 80, 17, Paper);
            action = ButtonAt("", 448, 453, 236, 42, Act);
            swap = ButtonAt("ĐỔI NHIỆM VỤ", 700, 453, 240, 42, SwapTask);
            swapText = swap.GetComponentInChildren<TextMeshProUGUI>();
            switchHero = ButtonAt("ĐỔI NHÂN VẬT", 610, 28, 200, 39, SwitchHero);

            actionText = action.GetComponentInChildren<TextMeshProUGUI>();
            notice = Label("", 30, 455, 386, 45, 15, Green);
        }

        private static void FitRowLine(TextMeshProUGUI text)
        {
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
        }

        private Image PanelImage(string name, Vector2 position, Vector2 size, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var rect = image.rectTransform;
            rect.SetParent(frame, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(position.x, -position.y);
            rect.sizeDelta = size;
            image.raycastTarget = false;
            image.color = color;
            return image;
        }

        private void Ornament(int x, int y, int size, Color color)
        {
            var gem = PanelImage("Họa tiết đồng", new Vector2(x,y), new Vector2(size,size), color);
            gem.rectTransform.pivot = new Vector2(.5f,.5f);
            gem.rectTransform.localRotation = Quaternion.Euler(0,0,45);
        }

        private Button ButtonAt(string text, int x, int y, int w, int h, UnityEngine.Events.UnityAction click)
        {
            var button = new GameObject("Nút nhiệm vụ", typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Button>();
            ObsidianMenuSkin.StyleButton(button, frame, text, new Vector2(x,y), new Vector2(w,h), Paper, false);
            button.onClick.AddListener(click);
            return button;
        }

        private TextMeshProUGUI Label(string text, int x, int y, int w, int h, int size, Color color)
        {
            var label = ObsidianMenuSkin.NewLabel(frame, "Thông tin nhiệm vụ", text);
            ObsidianMenuSkin.SetText(label, frame, new Vector2(x,y), new Vector2(w,h), size, color, TextAlignmentOptions.MidlineLeft);
            return label;
        }

        private void Refresh()
        {
            previousHero = QuestLog.ActiveHero;
            previousRevision = QuestLog.Revision;
            balance.text = $"Lâm Dấu  ·  {QuestLog.HeroName(previousHero)}  ·  {QuestLog.Data.gold} vàng nhiệm vụ";
            for (int i = 0; i < rows.Length; i++)
            {
                var row = QuestLog.At(i);
                var p = QuestLog.Find(row);
                string status = p == null ? $"Có thể nhận · {row.Minutes} phút" :
                    QuestLog.Count(row) >= row.Goal ? "Có thể trả" :
                    $"{QuestLog.Count(row)}/{row.Goal} · {Remaining(p)}";
                rowText[i].text = row.Title;
                rowStatus[i].text = $"{QuestLog.HeroName(row.Hero)} · {status}";
                rowText[i].color = i == selected ? Gold : Paper;
                rowStatus[i].color = i == selected ? Gold : Paper;
                var colors = rows[i].colors;
                colors.normalColor = i == selected ? new Color32(255,214,167,255) : new Color32(220,209,207,255);
                rows[i].colors = colors;
            }

            var task = QuestLog.At(selected);
            var progress = QuestLog.Find(task);
            int count = QuestLog.Count(task);
            bool ready = progress != null && !progress.claimed && count >= task.Goal;
            heading.text = task.Title;
            details.text = $"{QuestLog.HeroName(task.Hero)}  ·  {task.Map}\nTiến độ  {count} / {task.Goal}";
            objective.text = task.Objective;
            notice.text = QuestLog.RefreshNotice;
            clock.text = progress == null ? $"Thời hạn sau khi nhận · {task.Minutes} phút" :
                ready ? "Đủ mục tiêu · về gặp Lâm Dấu" : $"Còn lại  {Remaining(progress)}";
            clock.color = ready ? Green : progress != null && progress.deadlineUtc - QuestLog.UtcNow <= 60 ? Rose : Gold;
            progressFill.rectTransform.sizeDelta = new Vector2(462f * count / task.Goal, 8f);
            string reward = $"{task.Gold} vàng · {task.Keys} chìa khóa";
            if (pendingSwap != task || ready) pendingSwap = null;
            if (pendingSwap != null) reward += "\nĐổi nhiệm vụ sẽ xóa tiến độ hiện tại.";
            else if (!lobby && (progress == null || ready)) reward += "\nGặp Lâm Dấu ở sảnh.";
            else if (ready && task.Hero != null) reward += "\nChìa khóa vào kho của " + QuestLog.HeroName(task.Hero) + ".";
            feedback.text = reward;
            swap.gameObject.SetActive(lobby && !ready);
            swapText.text = pendingSwap != null ? "XÁC NHẬN ĐỔI" : "ĐỔI NHIỆM VỤ";
            var target = task.Hero == null ? null : CharacterManager.Instance?.GetSlotById(task.Hero);
            switchHero.gameObject.SetActive(lobby && !ready && target != null && task.Hero != previousHero);
            switchHero.interactable = target != null && target.IsAlive && target.data != null && target.data.isUnlocked;
            action.gameObject.SetActive(lobby && (progress == null || ready));
            actionText.text = ready ? "NHẬN THƯỞNG" : "NHẬN NHIỆM VỤ";
            action.interactable = progress == null || QuestLog.CanClaim(task);
        }

        private static string Remaining(QuestProgress progress)
        {
            long seconds = System.Math.Max(0, progress.deadlineUtc - QuestLog.UtcNow);
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }

        private void SwapTask()
        {
            if (!InRange()) return;
            var task = QuestLog.At(selected);
            QuestLog.Tick(QuestLog.UtcNow);
            if (task != QuestLog.At(selected))
            {
                Refresh();
                return;
            }

            var progress = QuestLog.Find(task);
            if (progress != null && QuestLog.Count(task) < task.Goal && pendingSwap != task)
                pendingSwap = task;
            else
            {
                QuestLog.Swap(selected, task);
                pendingSwap = null;
            }
            Refresh();
        }

        private void SwitchHero()
        {
            if (!InRange()) return;
            var manager = CharacterManager.Instance;
            var task = QuestLog.At(selected);
            if (manager && task.Hero != null)
            {
                int index = manager.FindIndexById(task.Hero);
                if (index >= 0) manager.SwitchCharacter(index);
            }
            pendingSwap = null;
            Refresh();
        }

        private void Act()
        {
            if (!InRange()) return;
            var task = QuestLog.At(selected);
            int revision = QuestLog.Revision;
            QuestLog.Tick(QuestLog.UtcNow);
            if (QuestLog.Revision != revision)
            {
                Refresh();
                return;
            }
            if (QuestLog.Find(task) == null) QuestLog.Accept(task);
            else QuestLog.Claim(task);
            Refresh();
        }
    }
}
