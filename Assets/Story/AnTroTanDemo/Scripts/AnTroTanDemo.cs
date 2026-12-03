using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GameDHN.Story
{
    public sealed class AnTroTanDemo : MonoBehaviour
    {
        [SerializeField] private Sprite lobby, seal, forge, elder, smith;
        [SerializeField] private Sprite[] heroes;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private AudioClip bell, crack, furnace;
        private static readonly string[] HeroNames = { "Kiếm sĩ", "Cung thủ", "Phù thủy" };
        private static readonly Color Ink = new(0.06f, 0.043f, 0.047f);
        private static readonly Color Copper = new(0.56f, 0.36f, 0.23f);
        private static readonly Color Gold = new(0.98f, 0.78f, 0.54f);
        private static readonly Color Paper = new(0.99f, 0.93f, 0.83f);

        private RectTransform screen, ashLayer, dialogue;
        private Image artwork, portrait;
        private TMP_Text title, speaker, words, nextLabel;
        private Button nextButton;
        private AudioSource sound;
        private readonly RectTransform[] motes = new RectTransform[30];
        private int chapter, beat, hero;
        private float beatTime, portraitOffset;
        private bool playing, cinematic, typing, ashRises, showAsh;
        private string line;

        private void Start()
        {
            var canvasObject = new GameObject("Story Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            screen = (RectTransform)canvas.transform;
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("Story Event System", typeof(EventSystem), typeof(StandaloneInputModule));
                events.transform.SetParent(transform, false);
            }

            artwork = Panel(screen, "Artwork", Vector2.zero, Vector2.zero, Paper);
            Stretch(artwork.rectTransform);
            artwork.preserveAspect = true;
            ashLayer = Rect(screen, "Ash", Vector2.zero, Vector2.zero);
            for (int i = 0; i < motes.Length; i++)
            {
                var mote = Panel(ashLayer, "Ash particle", Vector2.zero, new Vector2(3 + i % 3, 3 + i % 3), Paper);
                motes[i] = mote.rectTransform;
            }

            Panel(screen, "Navigation background", new Vector2(0, 313), new Vector2(1160, 54), Ink);
            MakeButton(screen, "Mở đầu", new Vector2(-442, 313), new Vector2(240, 42), () => Begin(0));
            MakeButton(screen, "Thắng Map 1", new Vector2(-190, 313), new Vector2(240, 42), () => Begin(1));
            MakeButton(screen, "Thắng Map 2", new Vector2(62, 313), new Vector2(240, 42), () => Begin(2));
            MakeButton(screen, "Bỏ qua", new Vector2(468, 313), new Vector2(174, 42), Finish);
            title = Label(screen, "Chapter", new Vector2(0, 250), new Vector2(1060, 65), 35, Gold);

            dialogue = Rect(screen, "Dialogue", new Vector2(0, -222), new Vector2(1100, 190));
            Panel(dialogue, "Copper border", Vector2.zero, dialogue.sizeDelta, Copper);
            Panel(dialogue, "Dialogue background", Vector2.zero, new Vector2(1094, 184), Ink);
            portrait = Panel(dialogue, "Portrait", new Vector2(-446, 0), new Vector2(156, 156), Paper);
            portrait.preserveAspect = true;
            speaker = Label(dialogue, "Speaker", new Vector2(-31, 58), new Vector2(646, 34), 23, Gold);
            speaker.alignment = TextAlignmentOptions.Left;
            words = Label(dialogue, "Dialogue text", new Vector2(80, -5), new Vector2(868, 86), 25, Paper);
            words.alignment = TextAlignmentOptions.MidlineLeft;
            nextButton = MakeButton(dialogue, "Tiếp tục", new Vector2(415, -61), new Vector2(215, 36), Advance);
            nextLabel = nextButton.GetComponentInChildren<TMP_Text>();

            var chooser = MakeButton(screen, HeroNames[hero], new Vector2(326, 313), new Vector2(126, 42), () => CycleHero());
            heroLabel = chooser.GetComponentInChildren<TMP_Text>();
            Begin(0);
        }

        private TMP_Text heroLabel;

        private void CycleHero()
        {
            hero = (hero + 1) % HeroNames.Length;
            heroLabel.text = HeroNames[hero];
            if (playing && chapter == 1 && beat == 2)
                ShowLine(HeroNames[hero], HeroPortrait(), "Ông ấy đứng chắn ở đây vì biết thứ gì đang ở bên dưới.");
        }

        private Sprite HeroPortrait() => heroes[hero];

        public void Begin(int index)
        {
            StopAllCoroutines();
            sound.Stop();
            chapter = index;
            beat = 0;
            playing = true;
            Present();
        }

        public void Advance()
        {
            if (!playing) { Begin((chapter + 1) % 3); return; }
            if (typing)
            {
                typing = false;
                words.maxVisibleCharacters = int.MaxValue;
                return;
            }
            StopAllCoroutines();
            beat++;
            Present();
        }

        public void Finish()
        {
            if (!playing) return;
            StopAllCoroutines();
            sound.Stop();
            if (chapter == 2) Backdrop(lobby, true, false);
            cinematic = false;
            playing = false;
            ShowLine("", null, chapter switch
            {
                0 => "Mục tiêu • Tìm Người Gác Rừng",
                1 => "Mục tiêu • Mang Ấn xuống Đèo Tro Tàn",
                _ => "Hoàn thành – Ấn Tro Tàn"
            });
            typing = false;
            words.maxVisibleCharacters = int.MaxValue;
            nextLabel.text = chapter switch { 0 => "Thắng Map 1", 1 => "Thắng Map 2", _ => "Về mở đầu" };
        }

        private void Present()
        {
            beatTime = 0;
            nextLabel.text = "Tiếp tục";
            if (chapter == 0)
            {
                title.text = "Mặt đất còn nóng";
                Backdrop(lobby, true, true);
                if (beat == 0)
                {
                    PlaySound(bell);
                    ShowLine("Người giao nhiệm vụ", elder, "Đêm qua tro rơi ngược lên từ dưới đất. Ta đã cử người vào rừng. Đến giờ chỉ có tiếng chuông của họ vọng về.");
                }
                else if (beat == 1)
                    ShowLine("Thợ rèn", smith, "Nếu tìm thấy Người Gác, nhìn bàn tay hắn trước. Hắn đã giữ thứ đó lâu hơn cả tuổi của khu rừng.");
                else Finish();
            }
            else if (chapter == 1)
            {
                title.text = "Cái giá của chiến thắng";
                Backdrop(seal, false, false);
                if (beat == 0) ShowCinematic(crack);
                else if (beat == 1)
                    ShowLine("Lời khắc trên ấn", null, "Nếu tay ta buông, hãy mang ấn xuống Lò Rèn Dưới Núi. Đừng để nó nguội trên đường.");
                else if (beat == 2)
                    ShowLine(HeroNames[hero], HeroPortrait(), "Ông ấy đứng chắn ở đây vì biết thứ gì đang ở bên dưới.");
                else Finish();
            }
            else
            {
                title.text = "Lửa trở về lò";
                if (beat == 0)
                {
                    Backdrop(forge, true, true);
                    ShowCinematic(furnace);
                }
                else
                {
                    Backdrop(lobby, true, false);
                    if (beat == 1) ShowLine("Người giao nhiệm vụ", elder, "Sáng nay, tro rơi xuống đất rồi.");
                    else if (beat == 2) ShowLine("Thợ rèn", smith, "Vậy thì để Người Gác ngủ thêm một lát.");
                    else Finish();
                }
            }
        }

        private void Backdrop(Sprite sprite, bool ash, bool rises)
        {
            artwork.sprite = sprite;
            showAsh = ash;
            ashRises = rises;
            ashLayer.gameObject.SetActive(ash);
        }

        private void ShowLine(string who, Sprite face, string text)
        {
            cinematic = false;
            dialogue.gameObject.SetActive(true);
            speaker.text = who;
            portrait.gameObject.SetActive(face != null);
            portrait.sprite = face;
            portraitOffset = 22f;
            words.rectTransform.anchoredPosition = new Vector2(face != null ? 80 : 0, who.Length == 0 ? 10 : -5);
            speaker.rectTransform.anchoredPosition = new Vector2(face != null ? -31 : -108, 58);
            words.rectTransform.sizeDelta = new Vector2(face != null ? 868 : 1022, 86);
            words.text = text;
            line = text;
            words.maxVisibleCharacters = 0;
            typing = true;
            beatTime = 0;
        }

        private void ShowCinematic(AudioClip clip)
        {
            cinematic = true;
            typing = false;
            dialogue.gameObject.SetActive(false);
            PlaySound(clip);
            StartCoroutine(RevealAfterPause());
        }

        private IEnumerator RevealAfterPause()
        {
            yield return new WaitForSecondsRealtime(chapter == 2 ? 2.5f : 1.75f);
            beat++;
            Present();
        }

        private void PlaySound(AudioClip clip)
        {
            if (clip != null) sound.PlayOneShot(clip, 0.55f);
        }

        private void Update()
        {
            if (artwork == null) return;
            if (Input.GetKeyDown(KeyCode.Escape)) Finish();
            if (Input.GetKeyDown(KeyCode.Space)) Advance();
            beatTime += Time.unscaledDeltaTime;
            if (typing)
            {
                words.maxVisibleCharacters = Mathf.Min(line.Length, Mathf.FloorToInt(beatTime * 45f));
                if (words.maxVisibleCharacters >= line.Length) typing = false;
            }
            portraitOffset = Mathf.MoveTowards(portraitOffset, 0, Time.unscaledDeltaTime * 100);
            portrait.rectTransform.anchoredPosition = new Vector2(-446 - portraitOffset, 0);

            float push = cinematic ? Mathf.SmoothStep(1f, 1.08f, beatTime / 2.5f) : 1f;
            artwork.rectTransform.localScale = Vector3.Lerp(artwork.rectTransform.localScale, Vector3.one * push, Time.unscaledDeltaTime * 6);
            Color tint = Paper;
            if (cinematic && chapter == 2)
                tint = Color.Lerp(new Color(1f, 0.87f, 0.78f), new Color(0.63f, 0.65f, 0.71f), Mathf.SmoothStep(0f, 1f, beatTime / 2.4f));
            if (cinematic && chapter == 1)
                tint = Color.Lerp(Paper, new Color(1f, 0.73f, 0.64f), 0.38f * Mathf.Sin(Mathf.Clamp01(beatTime / 1.75f) * Mathf.PI));
            artwork.color = tint;

            if (!showAsh) return;
            for (int i = 0; i < motes.Length; i++)
            {
                float t = Mathf.Repeat(Time.unscaledTime * (0.12f + (i % 5) * 0.021f) + i * 0.163f, 1);
                float x = (ashRises && chapter == 0 ? 207f : 0f) + (i * 73 % 620 - 310) + Mathf.Sin(t * 6 + i) * 23;
                float y = ashRises ? Mathf.Lerp(-60, 240, t) : Mathf.Lerp(238, -86, t);
                motes[i].anchoredPosition = new Vector2(x, y);
                motes[i].GetComponent<Image>().color = new Color(1f, ashRises ? 0.56f : 0.82f, ashRises ? 0.29f : 0.7f, Mathf.Sin(t * Mathf.PI) * 0.55f);
            }
        }

        private static RectTransform Rect(Transform parent, string objectName, Vector2 position, Vector2 size)
        {
            var result = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
            result.SetParent(parent, false);
            result.anchorMin = result.anchorMax = new Vector2(0.5f, 0.5f);
            result.anchoredPosition = position;
            result.sizeDelta = size;
            return result;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static Image Panel(Transform parent, string objectName, Vector2 position, Vector2 size, Color color)
        {
            var panel = Rect(parent, objectName, position, size).gameObject.AddComponent<Image>();
            panel.color = color;
            panel.raycastTarget = false;
            return panel;
        }

        private TMP_Text Label(Transform parent, string objectName, Vector2 position, Vector2 size, float points, Color color)
        {
            var label = Rect(parent, objectName, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.color = color;
            label.fontSize = points;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        private Button MakeButton(Transform parent, string caption, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            var border = Panel(parent, caption, position, size, Copper);
            var surface = Panel(border.transform, "Surface", Vector2.zero, size - new Vector2(4, 4), new Color(0.19f, 0.11f, 0.095f));
            surface.raycastTarget = true;
            var button = border.gameObject.AddComponent<Button>();
            button.targetGraphic = surface;
            button.onClick.AddListener(action);
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            var label = Label(border.transform, "Label", Vector2.zero, size, 19, Gold);
            label.text = caption;
            return button;
        }
    }
}
