using System;
using Game.CharacterSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nhan
{
    public sealed class PartyHUD : MonoBehaviour
    {
        [Serializable]
        public sealed class MemberView
        {
            public string heroId;
            public Image portrait;
            public Image activeMarker;
            public Image health;
            public Image mana;
            public TMP_Text title;
            public TMP_Text state;
            public TMP_Text healthValue;
            public TMP_Text manaValue;
        }

        [SerializeField] private MemberView[] members;

        private static readonly Color Paper = new Color32(242, 226, 213, 255);
        private static readonly Color Gray = new Color32(163, 150, 166, 255);

        private void LateUpdate()
        {
            var manager = CharacterManager.Instance;
            if (!manager || manager.gameObject.scene != gameObject.scene || manager.ActiveSlot == null || members == null)
                return;

            foreach (var row in members)
            {
                if (row == null) continue;
                var slot = manager.GetSlotById(row.heroId);
                bool visible = slot?.data != null && slot != manager.ActiveSlot;
                var card = row.title ? row.title.transform.parent.gameObject : null;
                if (card && card.activeSelf != visible) card.SetActive(visible);
                if (!visible) continue;
                var live = slot.health;
                var saved = slot.runtimeState;
                bool useLive = saved == null && live;
                bool dead = useLive ? live.isDead : saved?.isDead == true;
                int maxHealth = Mathf.Max(1, live && live.maxHealth > 0 ? live.maxHealth : slot.data.maxHealth);
                int maxMana = Mathf.Max(1, live && live.maxMana > 0 ? live.maxMana : slot.data.maxMana);
                int health = dead ? 0 : Mathf.Clamp(useLive ? live.CurrentHealth : saved?.currentHealth ?? maxHealth, 0, maxHealth);
                int mana = Mathf.Clamp(useLive ? live.CurrentMana : saved?.currentMana ?? maxMana, 0, maxMana);

                if (row.portrait)
                {
                    var portrait = slot.data.hudPortrait ? slot.data.hudPortrait : slot.data.icon;
                    if (row.portrait.sprite != portrait) row.portrait.sprite = portrait;
                    row.portrait.color = dead ? new Color32(116, 106, 120, 255) : Color.white;
                }

                if (row.activeMarker) row.activeMarker.enabled = false;
                if (row.title) row.title.color = dead ? Gray : Paper;
                SetText(row.state, dead ? "Đã gục" : "");
                UpdateBar(row.health, row.healthValue, health, maxHealth);
                UpdateBar(row.mana, row.manaValue, mana, maxMana);
            }
        }

        private static void UpdateBar(Image fill, TMP_Text label, int value, int max)
        {
            if (fill) fill.fillAmount = (float)value / max;
            if (label) label.SetText("{0}/{1}", value, max);
        }

        private static void SetText(TMP_Text label, string value)
        {
            if (label && label.text != value) label.text = value;
        }
    }
}