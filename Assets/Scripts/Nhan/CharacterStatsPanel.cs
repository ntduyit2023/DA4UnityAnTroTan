using Game.CharacterSystem;
using Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nhan
{
    internal sealed class CharacterStatsPanel : MonoBehaviour
    {
        private static readonly Color Gold = new Color32(238,190,123,255);
        private static readonly Color Paper = new Color32(244,227,207,255);
        private static readonly Color Blue = new Color32(126,216,229,255);

        private PlayerHUDController hud;
        private GameObject panel, canvasObject;
        private Image portrait;
        private TextMeshProUGUI title, demoLabel;
        private readonly TextMeshProUGUI[] values = new TextMeshProUGUI[12];
        private float nextRefresh;

        internal static void Attach(PlayerHUDController hud)
        {
            var image = hud.avatarImage;
            if (!image) return;
            var canvas = image.GetComponentInParent<Canvas>();
            if (!canvas) return;
            if (!canvas.TryGetComponent<GraphicRaycaster>(out _))
                canvas.gameObject.AddComponent<GraphicRaycaster>();
            image.raycastTarget = true;

            var view = hud.gameObject.AddComponent<CharacterStatsPanel>();
            view.hud = hud;
            if (!image.TryGetComponent<Button>(out var button))
            {
                button = image.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
            }
            button.onClick.AddListener(view.Toggle);
        }

        private void Toggle()
        {
            if (panel && panel.activeSelf)
            {
                panel.SetActive(false);
                return;
            }
            if (!hud.StatsHealth && !hud.StatsCombat) return;
            if (!panel) Build();
            panel.SetActive(true);
            Refresh();
        }

        private void OnDisable()
        {
            if (panel) panel.SetActive(false);
        }

        private void Update()
        {
            if (!panel || !panel.activeSelf) return;
            if (!hud.isActiveAndEnabled || !hud.avatarImage.gameObject.activeInHierarchy || Input.GetKeyDown(KeyCode.Escape))
            {
                panel.SetActive(false);
                return;
            }
            if (Time.unscaledTime >= nextRefresh) Refresh();
        }

        private void OnDestroy()
        {
            if (canvasObject) Destroy(canvasObject);
        }

        private void Build()
        {
            canvasObject = new GameObject("Character stats canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(canvasObject, gameObject.scene);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 175;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            panel = new GameObject("Bảng chỉ số nhân vật", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasObject.transform, false);
            var frame = ObsidianMenuSkin.Prepare(panel, new Vector2(970, 518)).Frame;
            portrait = new GameObject("Chân dung", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            portrait.rectTransform.SetParent(frame, false);
            portrait.rectTransform.anchorMin = portrait.rectTransform.anchorMax = portrait.rectTransform.pivot = new Vector2(0, 1);
            portrait.rectTransform.anchoredPosition = new Vector2(32, -25);
            portrait.rectTransform.sizeDelta = new Vector2(84, 84);
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            Label(frame, "CHỈ SỐ NHÂN VẬT", 138, 25, 560, 30, 21, Gold);
            title = Label(frame, "", 138, 55, 590, 48, 36, Paper);
            var close = new GameObject("Đóng chỉ số", typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Button>();
            ObsidianMenuSkin.StyleButton(close, frame, "ĐÓNG", new Vector2(824, 30), new Vector2(116, 42), Gold, false);
            close.onClick.AddListener(() => panel.SetActive(false));
            ObsidianMenuSkin.Divider(frame, 124, Gold);
            Label(frame, "SINH TỒN", 36, 143, 400, 31, 22, Gold);
            Label(frame, "CHIẾN ĐẤU", 504, 143, 420, 31, 22, Gold);

            string[] names = { "Máu", "Năng lượng", "Giáp", "Giảm sát thương", "Né đòn", "Tốc độ di chuyển",
                "Sát thương đòn thường", "Kỹ năng 1 · Z", "Kỹ năng 2 · X", "Chí mạng", "Xuyên giáp", "Hút máu" };
            for (int i = 0; i < names.Length; i++)
            {
                int x = i < 6 ? 36 : 504;
                int y = 180 + (i % 6) * 43;
                Label(frame, names[i], x, y, 235, 37, 21, Paper);
                values[i] = Label(frame, "", x + 237, y, 193, 37, 22, Blue, TextAlignmentOptions.MidlineRight);
            }
            ObsidianMenuSkin.Divider(frame, 450, Gold);
            demoLabel = Label(frame, "", 36, 462, 896, 34, 18, Gold);
        }

        private void Refresh()
        {
            nextRefresh = Time.unscaledTime + .15f;
            var health = hud.StatsHealth;
            var combat = hud.StatsCombat;
            var movement = health ? health.GetComponent<PlayerController>() : null;
            bool demo = PlayerCombat.DemoPowerEnabled;
            title.text = hud.nameText && !string.IsNullOrWhiteSpace(hud.nameText.text) ? hud.nameText.text : "Nhân vật";
            portrait.sprite = hud.avatarImage.sprite;
            values[0].text = health ? $"{health.CurrentHealth} / {health.maxHealth}" : "—";
            values[1].text = health ? $"{health.CurrentMana} / {health.maxMana}" : "—";
            values[2].text = health ? health.armor.ToString() : "—";
            values[3].text = health ? (demo ? "100%" : Percent(health.DamageReduction)) : "—";
            values[4].text = health ? Percent(health.DodgeChance) : "—";
            values[5].text = movement ? $"{movement.moveSpeed:0.##}" : "—";
            values[6].text = combat ? combat.EffectiveAttackDamage.ToString("N0") : "—";
            values[7].text = combat ? Skill(combat.skill1Damage, demo ? .35f : combat.skill1Cooldown) : "—";
            values[8].text = combat ? Skill(combat.skill2Damage, demo ? .35f : combat.skill2Cooldown) : "—";
            values[9].text = combat ? Percent(combat.CritChance) : "—";
            values[10].text = combat ? Percent(combat.ArmorPierce) : "—";
            values[11].text = combat ? Percent(combat.Lifesteal) : "—";
            demoLabel.text = demo ? "Chế độ trình diễn · miễn sát thương và không tốn năng lượng" : "Kỹ năng · sát thương cơ bản / thời gian hồi";
        }

        private static string Skill(int damage, float cooldown) => $"{damage:N0} / {cooldown:0.##} s";
        private static string Percent(float value) => $"{value * 100f:0.#}%";

        private static TextMeshProUGUI Label(RectTransform frame, string text, int x, int y, int width, int height, int size,
            Color color, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
        {
            var label = ObsidianMenuSkin.NewLabel(frame, "Chỉ số", text);
            ObsidianMenuSkin.SetText(label, frame, new Vector2(x, y), new Vector2(width, height), size, color, alignment);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }
    }
}
