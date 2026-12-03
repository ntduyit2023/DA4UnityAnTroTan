using System;
using System.Collections;
using System.Collections.Generic;
using Game.CharacterSystem;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GameDHN.Story
{
    public sealed class AnTroTanStory : MonoBehaviour
    {
        private const string Prefix = "GameDHN.AnTroTan.";
        private const string Lobby = "Assets/Scenes/Nhan/SANH.unity";
        private const string Forest = "Assets/Scenes/Nhan/MAP.unity";
        private const string Lava = "Assets/Map2/Map2.unity";
        private static AnTroTanStory instance;
        private static bool resumingNewGame;
        private static bool pendingEpilogue;

        private struct Line
        {
            public string Speaker, Text, Button;
            public Sprite Face, Art;

            public Line(string speaker, string text, Sprite face = null, Sprite art = null, string button = "Tiếp tục")
            {
                Speaker = speaker;
                Text = text;
                Face = face;
                Art = art;
                Button = button;
            }
        }

        private AnTroTanAssets assets;
        private AudioSource audioSource;
        private GameObject canvasObject, backdrop, card, next;
        private CanvasGroup group;
        private Image art, incomingArt, portrait, shade;
        private Button continueButton;
        private Coroutine transition;
        private bool illustrated;
        private float openedAt;
        private Vector2 layoutSize;
        private const float DialogueHeight = 146f;
        private const float FrameMargin = 16f;
        private const float ArtAspect = 16f / 9f;
        private RectTransform artFrame;
        private TMP_Text caption, speaker, body, buttonLabel;
        private readonly List<Image> ash = new();
        private readonly Queue<(string key, Vector3 position)> notices = new();
        private Transform guardian;
        private string scenePath;
        private Coroutine noticeRoutine;
        private Action onClosed;
        private Line[] lines;
        private int lineIndex;
        private float shownAt, until;
        private float? previousTimeScale;
        private bool modal, rising, ending;
        private bool dispatchingVictory, victoryQueued;
        private Vector2 ashOrigin;

        public static bool IsMap2Ending => instance && instance.scenePath == Lava && instance.ending && Seen("ending");
        private static bool Seen(string key) => PlayerPrefs.GetInt(Prefix + key) != 0;

        private static void Mark(string key)
        {
            PlayerPrefs.SetInt(Prefix + key, 1);
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            instance = null;
            resumingNewGame = pendingEpilogue = false;
            SceneManager.sceneLoaded -= SceneLoaded;
            SceneManager.sceneLoaded += SceneLoaded;
        }

        private static void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive || scene.path != Lobby && scene.path != Forest && scene.path != Lava) return;
            var data = Resources.Load<AnTroTanAssets>("AnTroTan");
            if (!data) return;
            var go = new GameObject("Ấn Tro Tàn");
            SceneManager.MoveGameObjectToScene(go, scene);
            instance = go.AddComponent<AnTroTanStory>();
            instance.assets = data;
            instance.scenePath = scene.path;
            instance.CreateView();
            if (scene.path == Forest) instance.guardian = Array.Find(scene.GetRootGameObjects(), g => g.GetComponent<global::BossHealth>())?.transform;
            if (scene.path == Lobby && pendingEpilogue)
            {
                pendingEpilogue = false;
                instance.StartCoroutine(instance.ShowEpilogue());
            }
        }

        public static bool TryOpening(Action resume)
        {
            if (resumingNewGame || !instance || instance.scenePath != Lobby) return false;
            if (instance.modal) return true;
            var s = instance;
            s.Sound(s.assets.bell);
            s.Show("Mặt đất còn nóng", true, true, () =>
            {
                foreach (var key in new[]{"forestKill","chest","bell","guardian","seal","lavaKill","forge","ending"})
                    PlayerPrefs.DeleteKey(Prefix + key);
                PlayerPrefs.Save();
                resumingNewGame = true;
                try { resume(); } finally { resumingNewGame = false; }
            },
            new Line("Người giao nhiệm vụ", "Đêm qua tro rơi ngược lên từ dưới đất. Ta đã cử người vào rừng. Đến giờ chỉ có tiếng chuông của họ vọng về.", s.assets.elder, s.assets.lobby),
            new Line("Người giao nhiệm vụ", "Nếu thấy dấu chuông này trên đường, cháu đang lần đúng dấu đoàn đi trước.", s.assets.elder, s.assets.lobby),
            new Line("Thợ rèn", "Nếu tìm thấy Người Gác, nhìn bàn tay hắn trước. Hắn đã giữ thứ đó lâu hơn cả tuổi của khu rừng.", s.assets.smith, s.assets.lobby, button:"Tìm Người Gác Rừng"));
            return true;
        }

        public static void EnemyFell(Component enemy)
        {
            var s = instance;
            if (!s || enemy.gameObject.scene.path != s.scenePath) return;
            if (s.scenePath == Lava && enemy.GetComponent<Nhan.BossJumpMovement>())
            {
                if (!s.ending)
                {
                    s.ending = true;
                    s.StartCoroutine(s.Map2Victory());
                }
                return;
            }
            string key = s.scenePath == Forest ? "forestKill" : s.scenePath == Lava ? "lavaKill" : null;
            if (key != null) s.QueueNotice(key, enemy.transform.position);
        }

        public static void ChestOpened(Component chest)
        {
            if (instance && instance.scenePath == Forest && chest.gameObject.scene.path == Forest)
                instance.QueueNotice("chest", chest.transform.position);
        }

        public static bool TryVictory(Action resume)
        {
            var s = instance;
            if (!s || s.dispatchingVictory || s.scenePath != Forest || Seen("seal")) return false;
            if (s.victoryQueued) return true;
            s.victoryQueued = true;
            s.StartCoroutine(s.Map1Victory(resume));
            return true;
        }

        private IEnumerator Map1Victory(Action resume)
        {
            yield return null;
            yield return new WaitForSecondsRealtime(.65f);
            while (modal) yield return null;
            if (!Seen("seal"))
            {
                Mark("seal");
                Sound(assets.crack);
                Show("Cái giá của chiến thắng", true, true, resume,
                    new Line("", "Người Gác ngã xuống. Bàn tay mở ra, để lộ mảnh ấn nứt.", art:assets.seal),
                    new Line("Lời khắc trên ấn", "Nếu tay ta buông, hãy mang ấn xuống Lò Rèn Dưới Núi. Đừng để nó nguội trên đường.", art:assets.seal),
                    Hero("Ông ấy đứng chắn ở đây vì biết thứ gì đang ở bên dưới.", assets.seal, "Đến Đèo Tro Tàn"));
            }
        }

        private IEnumerator Map2Victory()
        {
            yield return new WaitForSecondsRealtime(1.2f);
            while (modal) yield return null;
            var victory = FindFirstObjectByType<Nhan.WinLoseUI>();
            Show("Lửa trở về lò", true, false, () =>
            {
                Mark("ending");
                pendingEpilogue = true;
                if (Nhan.GameManager.Instance) Nhan.GameManager.Instance.TriggerVictory();
                else if (victory) victory.ShowVictory();
            },
            new Line("", "Hộ Vệ Tro ngã xuống. Lối đến bệ lò đã mở.", art:assets.forge, button:"Đến bệ lò"),
            new Line("", "Mảnh ấn vừa khít với vết lõm trên bệ đá.", art:assets.forge, button:"Đặt mảnh ấn"),
            new Line("", "Ánh đỏ rút khỏi khe nứt. Tiếng lò lắng dần.", art:assets.forge, button:"Hoàn thành"));
        }

        private IEnumerator ShowEpilogue()
        {
            yield return null;
            Show("Hoàn thành – Ấn Tro Tàn", true, false, null,
                new Line("Người giao nhiệm vụ", "Sáng nay, tro rơi xuống đất rồi.", assets.elder, assets.lobby),
                new Line("Thợ rèn", "Vậy thì để Người Gác ngủ thêm một lát.", assets.smith, assets.lobby, button:"Tiếp tục ở sảnh"));
        }

        private void QueueNotice(string key, Vector3 position)
        {
            if (Seen(key)) return;
            Mark(key);
            notices.Enqueue((key, position));
            if (noticeRoutine == null) noticeRoutine = StartCoroutine(PlayNotices());
        }

        private IEnumerator PlayNotices()
        {
            while (notices.Count > 0)
            {
                var entry = notices.Dequeue();
                yield return new WaitForSecondsRealtime(entry.key == "chest" ? 1.15f : .48f);
                while (modal || Time.timeScale == 0) yield return null;
                if (entry.key == "forestKill")
                    Show("Tro trong khu rừng xanh", false, true, null, Hero("Tro bay lên… Ông lão nói đúng."));
                else if (entry.key == "lavaKill")
                    Show("Mảnh ấn vẫn còn tác dụng", false, false, null, Hero("Đến gần mảnh ấn thì tro rơi xuống. Có lẽ nó vẫn giữ được lửa."));
                else
                    Show("Dấu vết đoàn đi trước", false, true, null, Hero("Dấu chuông này giống hệt dấu ông lão vẽ. Đoàn đi trước đã tới đây."));
                var camera = Camera.main ?? FindFirstObjectByType<Camera>();
                var point = camera ? camera.WorldToScreenPoint(entry.position) : Vector3.zero;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    (RectTransform)canvasObject.transform, point, null, out ashOrigin);
                yield return new WaitForSecondsRealtime(4.2f);
            }
            noticeRoutine = null;
        }

        private void Update()
        {
            if (canvasObject && canvasObject.activeSelf)
            {
                AnimateView();
                if (modal && Input.GetKeyDown(KeyCode.Return)) Advance();
                if (!modal && Time.unscaledTime >= until) canvasObject.SetActive(false);
            }
            if (modal || Time.timeScale == 0 || ending) return;
            var player = CharacterManager.Instance?.ActiveCharacterTransform;
            if (!player) return;
            if (scenePath == Forest && guardian)
            {
                if (!Seen("bell") && Vector2.Distance(player.position, guardian.position) < 40f)
                {
                    Mark("bell");
                    Sound(assets.bell);
                    Show("Tiếng chuông dưới rễ cây", true, true, null,
                        new Line("", "Dưới rễ cây, một chiếc chuông mắc lại trên sợi dây đứt. Vết kéo lê hướng vào hang.", art:assets.bellScene),
                        Hero("Tiếng chuông phát ra từ đây.", assets.bellScene, "Lần theo dấu vết"));
                }
                else if (!Seen("guardian") && Vector2.Distance(player.position, guardian.position) < 30f)
                {
                    Mark("guardian");
                    Show("Người đứng chắn lối", true, true, null,
                        new Line("", "Người Gác giơ tay ra hiệu lùi lại. Bàn tay kia vẫn siết chặt mảnh ấn."),
                        new Line("Người Gác Rừng", "Đừng lại gần… ta sắp buông tay rồi."),
                        new Line("", "Ánh đỏ bò dọc cánh tay ông.", button:"Lùi lại"));
                }
            }
             if (scenePath == Lava && !Seen("forge") && player.position.x > 257)
            {
                Mark("forge");
                Show("Lò Rèn Dưới Núi", false, true, null, Hero("Hộ Vệ Tro đang chắn lối tới bệ đặt ấn."));
            }
        }

        private Line Hero(string text, Sprite art = null, string button = "Tiếp tục")
        {
            var data = CharacterManager.Instance?.ActiveSlot?.data;
            return new Line(data && !string.IsNullOrWhiteSpace(data.displayName) ? data.displayName.Trim() : "Nhân vật",
                text, data ? (data.hudPortrait ? data.hudPortrait : data.icon) : null, art, button);
        }

        private void Show(string title, bool blocking, bool rises, Action after, params Line[] content)
        {
            lines = content;
            lineIndex = 0;
            onClosed = after;
            rising = rises;
            modal = blocking;
            caption.text = title;
            illustrated = blocking && Array.Exists(content, line => line.Art != null);
            openedAt = Time.unscaledTime;
            group.alpha = 0f;
            continueButton.interactable = true;
            SetDialogueAlpha(1f);
            SetImage(incomingArt, null);
            backdrop.SetActive(blocking);
            next.SetActive(blocking);
            group.blocksRaycasts = blocking;
            if (blocking)
            {
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0;
            }
            until = Time.unscaledTime + 4.1f;
            canvasObject.SetActive(true);
            LayoutView();
            RenderLine();
        }

        private void RenderLine(bool setArt = true)
        {
            var line = lines[lineIndex];
            shownAt = Time.unscaledTime;
            if (setArt)
            {
                if (art.sprite != line.Art)
                    SetImage(art, line.Art);
                art.color = Color.white;
                artFrame.gameObject.SetActive(line.Art || illustrated);
            }
            portrait.gameObject.SetActive(line.Face);
            portrait.sprite = line.Face;
            portrait.rectTransform.sizeDelta = modal ? new Vector2(94,94) : new Vector2(60,60);
            portrait.rectTransform.anchoredPosition = new Vector2(modal ? 56 : 42,0);
            speaker.text = line.Speaker;
            body.text = line.Text;
            body.maxVisibleCharacters = int.MaxValue;
            buttonLabel.text = line.Button;
            var textRect = body.rectTransform;
            float textInset = line.Face ? (modal ? 118 : 88) : 24;
            textRect.offsetMin = new Vector2(textInset, modal ? 44 : 9);
            textRect.offsetMax = new Vector2(-24, modal ? -50 : -36);
            speaker.rectTransform.offsetMin = new Vector2(textInset, modal ? -48 : -36);
            speaker.rectTransform.offsetMax = new Vector2(-24, modal ? -23 : -18);
            shade.color = new Color(.025f, .015f, .026f, illustrated ? 1f : .52f);
        }

        private void Advance()
        {
            if (!modal || transition != null || Time.unscaledTime - shownAt < .16f) return;
            Game.Audio.GameSFX.PlayUIButtonClick();
            if (ending && scenePath == Lava && lineIndex == 1) Sound(assets.furnace);
            transition = StartCoroutine(lineIndex + 1 < lines.Length ? ChangeLine(lineIndex + 1) : CloseView());
        }

        private IEnumerator ChangeLine(int index)
        {
            continueButton.interactable = false;
            Sprite previous = art.sprite;
            Sprite target = lines[index].Art;
            bool replaceArt = previous != target;
            if (replaceArt)
                SetImage(incomingArt, target);

            const float textHalf = .08f;
            const float artDuration = .30f;
            float duration = replaceArt ? artDuration : textHalf * 2f;
            float start = Time.unscaledTime;
            bool changed = false;
            while (Time.unscaledTime - start < duration)
            {
                float elapsed = Time.unscaledTime - start;
                if (!changed && elapsed >= textHalf)
                {
                    lineIndex = index;
                    if (replaceArt)
                    {
                        // Keep the previous image behind the incoming image until the dissolve finishes.
                        RenderLine(false);
                    }
                    else
                        RenderLine();
                    changed = true;
                }
                SetDialogueAlpha(Mathf.Clamp01(Mathf.Abs(elapsed - textHalf) / textHalf));
                if (replaceArt)
                {
                    float blend = Mathf.SmoothStep(0f, 1f, elapsed / artDuration);
                    if (target)
                        incomingArt.color = new Color(1f, 1f, 1f, blend);
                    else if (previous)
                        art.color = new Color(1f, 1f, 1f, 1f - blend);
                }
                yield return null;
            }

            if (!changed)
            {
                lineIndex = index;
                RenderLine(!replaceArt);
            }
            if (replaceArt)
            {
                SetImage(art, target);
                SetImage(incomingArt, null);
                artFrame.gameObject.SetActive(target || illustrated);
            }
            SetDialogueAlpha(1f);
            continueButton.interactable = true;
            transition = null;
        }

        private IEnumerator CloseView()
        {
            continueButton.interactable = false;

            // Nếu đang ở Sảnh và chuẩn bị chuyển cảnh sang MAP khi bắt đầu chơi mới
            if (scenePath == Lobby && onClosed != null)
            {
                float fadeStart = Time.unscaledTime;
                Color startShade = shade.color;
                Color targetShade = Color.black;

                while (Time.unscaledTime - fadeStart < .25f)
                {
                    float t = Mathf.Clamp01((Time.unscaledTime - fadeStart) / .25f);
                    shade.color = Color.Lerp(startShade, targetShade, t);
                    SetDialogueAlpha(1f - t);
                    if (art != null) art.color = new Color(1f, 1f, 1f, 1f - t);
                    yield return null;
                }

                shade.color = Color.black;
                card.SetActive(false);
                artFrame.gameObject.SetActive(false);

                until = float.MaxValue; // Giữ màn đen che sảnh cho đến khi Scene MAP nạp xong
                transition = null;
                var callback = onClosed;
                onClosed = null;
                modal = false;
                RestoreTime();
                dispatchingVictory = true;
                try { callback?.Invoke(); } finally { dispatchingVictory = false; }
                yield break;
            }

            float start = Time.unscaledTime;
            float initialAlpha = group.alpha;
            while (Time.unscaledTime - start < .20f)
            {
                group.alpha = initialAlpha * (1f - Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - start) / .20f));
                yield return null;
            }
            group.alpha = 0f;
            transition = null;
            var normalCallback = onClosed;
            onClosed = null;
            canvasObject.SetActive(false);
            modal = false;
            RestoreTime();
            dispatchingVictory = true;
            try { normalCallback?.Invoke(); } finally { dispatchingVictory = false; }
        }

        private void AnimateView()
        {
            float elapsed = Time.unscaledTime - shownAt;
            var currentSize = ((RectTransform)canvasObject.transform).rect.size;
            if (layoutSize != currentSize)
                LayoutView();
            if (transition == null)
                group.alpha = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - openedAt) / .20f);
            if (transition == null && ending && scenePath == Lava && lineIndex == 2)
                art.color = Color.Lerp(Color.white, new Color(.58f, .60f, .66f), Mathf.Clamp01(elapsed / 2));
            for (int i = 0; i < ash.Count; i++)
            {
                var mote = ash[i];
                float t = Mathf.Repeat(Time.unscaledTime * (.12f + i % 4 * .03f) + i * .17f, 1);
                Vector2 origin = modal ? new Vector2(190, 10) : ashOrigin;
                float width = modal ? 510 : 110;
                float drift = modal ? 260 : 105;
                mote.rectTransform.anchoredPosition = origin + new Vector2(i * 71 % width - width / 2, rising ? t * drift : (1 - t) * drift);
                float opacity = modal ? .5f : .42f * Mathf.Clamp01(1f - elapsed / 1.8f);
                mote.color = new Color(1,.56f,.32f,Mathf.Sin(t * Mathf.PI) * opacity);
            }
        }

        private void Sound(AudioClip clip)
        {
            if (clip) audioSource.PlayOneShot(clip, .5f);
        }

        private void RestoreTime()
        {
            if (previousTimeScale.HasValue) Time.timeScale = previousTimeScale.Value;
            previousTimeScale = null;
        }

        private void OnDestroy()
        {
            RestoreTime();
            if (instance == this) instance = null;
        }

        private void CreateView()
        {
            canvasObject = new GameObject("Hội thoại Ấn Tro Tàn", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            group = canvasObject.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            var root = (RectTransform)canvasObject.transform;
            shade = Image(root, "Nền tối", new Color(0,0,0,.52f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            shade.raycastTarget = true;
            backdrop = shade.gameObject;
            artFrame = Image(root, "Vùng tranh", new Color(.025f,.015f,.026f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).rectTransform;
            art = Image(artFrame, "Tranh cận cảnh", Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            incomingArt = Image(artFrame, "Tranh tiếp theo", Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            art.preserveAspect = incomingArt.preserveAspect = true;
            for (int i=0;i<22;i++) ash.Add(Image(root,"Tro",Color.clear,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(2+i%3,2+i%3)));
            var frame = Image(root,"Khung thoại",new Color(.66f,.43f,.24f),new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-520,36),new Vector2(520,212));
            frame.rectTransform.pivot = new Vector2(.5f,0);
            frame.rectTransform.anchoredPosition = new Vector2(0,36);
            card = frame.gameObject;
            var inside = Image(frame.transform,"Nền thoại",new Color(.095f,.055f,.075f,.98f),Vector2.zero,Vector2.one,new Vector2(2,2),new Vector2(-2,-2));
            portrait = Image(inside.transform,"Chân dung",Color.white,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(14,-58),new Vector2(130,58));
            portrait.preserveAspect = true;
            caption = Label(inside.transform,"Phân cảnh",15,new Color(.94f,.68f,.40f),new Vector2(0,1),new Vector2(1,1),new Vector2(20,-25),new Vector2(-20,-5));
            caption.alignment = TextAlignmentOptions.Right;
            speaker = Label(inside.transform,"Người nói",21,new Color(1,.78f,.49f),new Vector2(0,1),new Vector2(1,1),new Vector2(165,-53),new Vector2(-24,-27));
            body = Label(inside.transform,"Lời thoại",24,new Color(.99f,.92f,.82f),Vector2.zero,Vector2.one,new Vector2(165,42),new Vector2(-26,-53));
            var button = Image(inside.transform,"Tiếp tục",new Color(.31f,.17f,.15f),new Vector2(1,0),new Vector2(1,0),new Vector2(-245,8),new Vector2(-15,38));
            button.raycastTarget = true;
            continueButton = button.gameObject.AddComponent<Button>();
            continueButton.transition = Selectable.Transition.None;
            continueButton.targetGraphic = button;
            continueButton.onClick.AddListener(Advance);
            buttonLabel = Label(button.transform,"Nhãn",17,new Color(1,.83f,.60f),Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            buttonLabel.alignment = TextAlignmentOptions.Center;
            next = button.gameObject;
            canvasObject.SetActive(false);
        }

        private void LayoutView()
        {
            layoutSize = ((RectTransform)canvasObject.transform).rect.size;
            var cardRect = (RectTransform)card.transform;
            if (modal)
            {
                float width = Mathf.Max(1f, layoutSize.x - FrameMargin * 2f);
                if (illustrated)
                    width = Mathf.Min(width, Mathf.Max(1f, layoutSize.y - DialogueHeight - FrameMargin * 2f) * ArtAspect);
                else
                    width = Mathf.Min(width, 960f);

                cardRect.sizeDelta = new Vector2(width, DialogueHeight);
                cardRect.anchoredPosition = new Vector2(0, FrameMargin);
                artFrame.anchorMin = artFrame.anchorMax = new Vector2(.5f, 0);
                artFrame.pivot = new Vector2(.5f, 0);
                artFrame.sizeDelta = new Vector2(width, width / ArtAspect);
                artFrame.anchoredPosition = new Vector2(0, FrameMargin + DialogueHeight);
            }
            else
            {
                cardRect.sizeDelta = new Vector2(660, 82);
                cardRect.anchoredPosition = new Vector2(0, 20);
                artFrame.anchorMin = artFrame.anchorMax = Vector2.one;
                artFrame.pivot = Vector2.one;
                artFrame.sizeDelta = new Vector2(304, 171);
                artFrame.anchoredPosition = new Vector2(-24, -24);
            }
        }

        private void SetDialogueAlpha(float alpha)
        {
            speaker.alpha = body.alpha = buttonLabel.alpha = alpha;
            portrait.color = new Color(1f, 1f, 1f, alpha);
        }

        private static void SetImage(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.color = Color.white;
            image.gameObject.SetActive(sprite);
        }

        private static RectTransform Rect(Transform parent,string name,Vector2 min,Vector2 max,Vector2 lower,Vector2 upper)
        {
            var r = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);
            r.anchorMin=min; r.anchorMax=max; r.offsetMin=lower; r.offsetMax=upper;
            return r;
        }

        private static Image Image(Transform parent,string name,Color color,Vector2 min,Vector2 max,Vector2 lower,Vector2 upper)
        {
            var image = Rect(parent,name,min,max,lower,upper).gameObject.AddComponent<Image>();
            image.color=color; image.raycastTarget=false;
            return image;
        }

        private TMP_Text Label(Transform parent,string name,float size,Color color,Vector2 min,Vector2 max,Vector2 lower,Vector2 upper)
        {
            var text = Rect(parent,name,min,max,lower,upper).gameObject.AddComponent<TextMeshProUGUI>();
            text.font=assets.font; text.color=color; text.fontSize=size;
            text.enableAutoSizing=true; text.fontSizeMin=size*.66f; text.fontSizeMax=size;
            text.alignment=TextAlignmentOptions.TopLeft; text.raycastTarget=false;
            return text;
        }
    }
}
