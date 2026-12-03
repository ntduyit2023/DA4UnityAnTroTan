using System.Collections.Generic;
using Game.CharacterSystem;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Nhan
{
    [DisallowMultipleComponent, DefaultExecutionOrder(-200)]
    public sealed class ReviveStonePickup : MonoBehaviour
    {
        [SerializeField, Range(.01f, 1f), Tooltip("Tỉ lệ máu tối đa hồi lại khi đứng dậy.")]
        private float restoredHealth = .5f;

        [SerializeField, Range(0f, 1f), Tooltip("Tỉ lệ mana tối đa hồi lại khi đứng dậy.")]
        private float restoredMana = .25f;

        [SerializeField, Min(.1f), Tooltip("Khoảng cách cho phép tương tác với đá.")]
        private float interactDistance = 1.65f;

        [SerializeField] private GameObject interactionPrompt;

        private static readonly List<ReviveStonePickup> Stones = new List<ReviveStonePickup>();
        private static ReviveStonePickup openStone;
        private static int blockedFrame = -1;
        internal static bool BlocksInput => openStone || blockedFrame == Time.frameCount;

        private ReviveStonePanel panel;
        private PlayerHealth collector;
        private float previousTimeScale;
        private bool consumed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            Stones.Clear();
            openStone = null;
            blockedFrame = -1;
        }

        private void OnEnable() => Stones.Add(this);

        private void LateUpdate()
        {
            if (!interactionPrompt || !interactionPrompt.activeSelf) return;

            // Nhãn dùng kích thước theo thế giới như rương, kể cả khi phóng to sprite đá.
            var canvas = interactionPrompt.transform.parent;
            var scale = canvas.parent.lossyScale;
            if (Mathf.Abs(scale.x) < .0001f || Mathf.Abs(scale.y) < .0001f) return;

            canvas.localScale = new Vector3(.01f / scale.x, .01f / scale.y, 1f);
            canvas.position = transform.position + Vector3.up * 1.2f;
        }

        private void OnDisable()
        {
            Stones.Remove(this);
            Close();
            SetPromptVisible(false);
        }

        private void OnDestroy()
        {
            if (panel) Destroy(panel.gameObject);
        }

        private void Update()
        {
            var characters = CharacterManager.Instance;
            if (openStone == this)
            {
                if (GetNearbyCollector(characters) != collector || Input.GetKeyDown(KeyCode.Escape))
                    Close();
                return;
            }

            bool nearby = !BlocksInput && Time.timeScale > 0f && GetNearbyCollector(characters);
            SetPromptVisible(nearby);
            if (nearby && Input.GetKeyDown(KeyCode.E))
                TryOpen(characters);
        }

        private PlayerHealth GetNearbyCollector(CharacterManager characters)
        {
            if (consumed || !characters || characters.gameObject.scene != gameObject.scene)
                return null;

            var active = characters.ActiveSlot?.health;
            return active && active.isActiveAndEnabled && !active.isDead && active.CurrentHealth > 0 &&
                   ((Vector2)(active.transform.position - transform.position)).sqrMagnitude <= interactDistance * interactDistance
                ? active
                : null;
        }

        private bool IsNearestAvailableStone(CharacterManager characters)
        {
            var active = GetNearbyCollector(characters);
            if (!active)
                return false;

            float bestDistance = float.PositiveInfinity;
            ReviveStonePickup nearest = null;
            foreach (var stone in Stones)
            {
                if (!stone.GetNearbyCollector(characters)) continue;
                float distance = ((Vector2)(stone.transform.position - active.transform.position)).sqrMagnitude;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                nearest = stone;
            }
            return nearest == this;
        }

        private void TryOpen(CharacterManager characters)
        {
            if (BlocksInput || Time.timeScale <= 0f || !IsNearestAvailableStone(characters))
                return;

            var selected = EventSystem.current?.currentSelectedGameObject;
            if (selected && selected.TryGetComponent<TMPro.TMP_InputField>(out var input) && input.isFocused)
                return;

            if (!characters.characterSlots.Exists(CharacterManager.CanRevivePartyMember))
            {
                Duy.DamagePopup.CreateReaction(transform.position, "Chưa có đồng đội nào gục");
                return;
            }

            collector = GetNearbyCollector(characters);
            if (!panel) panel = ReviveStonePanel.Create(transform, Confirm, Close);
            panel.Show(characters.characterSlots, restoredHealth, restoredMana);
            Game.Audio.GameSFX.PlayReviveStonePickup();
            SetPromptVisible(false);
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            openStone = this;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        private void Confirm(CharacterSlot target)
        {
            var characters = CharacterManager.Instance;
            if (openStone != this || GetNearbyCollector(characters) != collector)
            {
                Close();
                return;
            }

            if (!characters.TryRevivePartyMember(collector, target, restoredHealth, restoredMana))
                return;

            Game.Audio.GameSFX.PlayReviveHeroSpell();
            consumed = true;
            Close();
            Destroy(gameObject);
            Duy.DamagePopup.CreateReaction(transform.position, $"Đã hồi sinh {target.Name}");
        }

        private void Close()
        {
            if (openStone != this) return;
            openStone = null;
            blockedFrame = Time.frameCount;
            collector = null;
            if (panel) panel.gameObject.SetActive(false);
            if (Time.timeScale == 0f) Time.timeScale = previousTimeScale;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        private void SetPromptVisible(bool visible)
        {
            if (interactionPrompt && interactionPrompt.activeSelf != visible)
                interactionPrompt.SetActive(visible);
        }
    }
}
