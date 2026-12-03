using System.Collections;
using System.Collections.Generic;
using Game.Quests;
using Nhan;
using UnityEngine;

namespace Duy
{
    public partial class StatusEffectReceiver
    {
        internal enum Reaction { None, Melt, Overload, Fracture, ToxicFire, ToxicLightning, FrostMist, TripleSeal }

        private const float MarkDuration = 4f;
        private ElementType mark;
        private PlayerCombat markHero;
        private PlayerCombat pairFirstHero;
        private PlayerCombat pairSecondHero;
        private ElementType pairFirstElement;
        private ElementType pairSecondElement;
        private float pairUntil;
        private static readonly Dictionary<Reaction, Sprite[]> ReactionFrames = new Dictionary<Reaction, Sprite[]>();
        private float markUntil;
        private SkillEffectOnHit markVisual;
        private Coroutine fractureCoroutine;
        private Coroutine reactionStunCoroutine;
        private Coroutine mistCoroutine;

        internal static StatusEffectReceiver For(Transform target)
        {
            return target.GetComponent<StatusEffectReceiver>() ?? target.gameObject.AddComponent<StatusEffectReceiver>();
        }

        internal Reaction PrepareHit(ElementType incoming, PlayerCombat hero = null)
        {
            if (incoming == ElementType.None || SkillEffectOnHit.IsTargetDead(transform)) return Reaction.None;
            if (Time.time >= pairUntil) ClearPair();
            if (pairFirstHero && pairSecondHero && hero && hero != pairFirstHero && hero != pairSecondHero &&
                incoming != pairFirstElement && incoming != pairSecondElement)
            {
                ClearPair();
                if (mark != ElementType.None) ConsumeMark(mark);
                return Reaction.TripleSeal;
            }

            var previous = Time.time < markUntil ? mark : ElementType.None;
            var reaction = Match(previous, incoming);
            if (reaction == Reaction.None)
            {
                SetMark(incoming, hero);
                return reaction;
            }

            ClearPair();
            if (markHero && hero && markHero != hero)
            {
                pairFirstHero = markHero;
                pairSecondHero = hero;
                pairFirstElement = previous;
                pairSecondElement = incoming;
                pairUntil = Time.time + MarkDuration;
            }
            ConsumeMark(previous);
            return reaction;
        }

        private void ClearPair()
        {
            pairFirstHero = pairSecondHero = null;
            pairFirstElement = pairSecondElement = ElementType.None;
            pairUntil = 0f;
        }

        private void ConsumeMark(ElementType previous)
        {
            ClearMark();
            switch (previous)
            {
                case ElementType.Ice: StopEffect(ref freezeCoroutine); break;
                case ElementType.Fire: StopEffect(ref burnCoroutine); break;
                case ElementType.Lightning: StopEffect(ref paralyzeCoroutine); break;
                case ElementType.Poison: StopEffect(ref poisonCoroutine); break;
            }
            RemoveElementVisual(previous);
            RefreshModifiers();
        }

        internal void FinishHit(Reaction reaction, int damage, QuestHit questHit = QuestHit.None)
        {
            if (reaction == Reaction.None) return;
            Vector3 center = transform.position;
            switch (reaction)
            {
                case Reaction.TripleSeal:
                    Feedback("Tam Ấn", Reaction.TripleSeal);
                    break;
                case Reaction.Melt:
                    Feedback("Tan Chảy", Reaction.Melt);
                    break;
                case Reaction.Overload:
                    Feedback("Quá Tải", Reaction.Overload);
                    Stagger();
                    TakeDamageSilent(Scaled(damage, .4f), questHit);
                    foreach (var enemy in Nearby(center, 2.15f))
                    {
                        if (enemy == this) continue;
                        enemy.Stagger();
                        enemy.ShowReaction(Reaction.Overload, .58f, .85f, "ReactionSplash");
                        enemy.TakeDamageSilent(Scaled(damage, .4f), questHit);
                    }
                    break;
                case Reaction.Fracture:
                    Feedback("Rạn Giáp", Reaction.Fracture);
                    if (!SkillEffectOnHit.IsTargetDead(transform))
                    {
                        StopEffect(ref fractureCoroutine);
                        fractureCoroutine = StartCoroutine(Fracture());
                        ShowReaction(Reaction.Fracture, 3f, .8f, "ReactionFracture");
                        RefreshModifiers();
                    }
                    break;
                case Reaction.ToxicFire:
                    Feedback("Độc Hỏa", Reaction.ToxicFire);
                    SpawnZone(center, damage, false, questHit);
                    break;
                case Reaction.ToxicLightning:
                    Feedback("Lôi Độc", Reaction.ToxicLightning);
                    TakeDamageSilent(Scaled(damage, .25f), questHit);
                    var nearby = Nearby(center, 3f);
                    nearby.Remove(this);
                    nearby.Sort((a, b) => ((a.transform.position - center).sqrMagnitude)
                        .CompareTo((b.transform.position - center).sqrMagnitude));
                    for (int i = 0; i < Mathf.Min(2, nearby.Count); i++)
                    {
                        var enemy = nearby[i];
                        enemy.ShowReaction(Reaction.ToxicLightning, .62f, .9f, "ReactionSpark");
                        if (enemy.mark == ElementType.None || enemy.markUntil <= Time.time)
                            enemy.SetMark(ElementType.Poison);
                        enemy.TakeDamageSilent(Scaled(damage, .35f), questHit);
                    }
                    break;
                case Reaction.FrostMist:
                    Feedback("Độc Sương", Reaction.FrostMist);
                    SpawnZone(center, damage, true, questHit);
                    break;
            }
        }

        internal static int DirectDamage(int damage, Reaction reaction)
        {
            return reaction switch
            {
                Reaction.Melt => Scaled(damage, 1.35f),
                Reaction.TripleSeal => Scaled(damage, 1.55f),
                _ => damage
            };
        }

        private static Reaction Match(ElementType a, ElementType b)
        {
            if (a == b || a == ElementType.None) return Reaction.None;
            if (a == ElementType.Ice || b == ElementType.Ice)
            {
                var other = a == ElementType.Ice ? b : a;
                switch (other)
                {
                    case ElementType.Fire: return Reaction.Melt;
                    case ElementType.Lightning: return Reaction.Fracture;
                    case ElementType.Poison: return Reaction.FrostMist;
                }
            }
            if (a == ElementType.Fire || b == ElementType.Fire)
            {
                var other = a == ElementType.Fire ? b : a;
                if (other == ElementType.Lightning) return Reaction.Overload;
                if (other == ElementType.Poison) return Reaction.ToxicFire;
            }
            return (a == ElementType.Lightning && b == ElementType.Poison) ||
                   (b == ElementType.Lightning && a == ElementType.Poison)
                ? Reaction.ToxicLightning : Reaction.None;
        }

        private void SetMark(ElementType element, PlayerCombat hero = null)
        {
            ClearMark();
            mark = element;
            markHero = hero;
            markUntil = Time.time + MarkDuration;
            markVisual = ShowOnBody(element, MarkDuration, "ElementMark");
        }

        private void ClearMark()
        {
            mark = ElementType.None;
            markHero = null;
            markUntil = 0f;
            if (markVisual)
            {
                markVisual.gameObject.SetActive(false);
                Destroy(markVisual.gameObject);
            }
            markVisual = null;
        }

        private void RemoveElementVisual(ElementType element)
        {
            var frames = SkillTreeManager.Instance?.GetElementalEffectSprites(element);
            if (frames == null || frames.Length == 0 || !frames[0]) return;
            var current = transform.Find("SkillEffect_" + frames[0].name);
            if (current)
            {
                current.gameObject.SetActive(false);
                Destroy(current.gameObject);
            }
        }

        internal void ShowElementStatus(ElementType element, float duration, Sprite[] frames = null)
        {
            if (element == mark && Time.time < markUntil)
            {
                if (markVisual) return;
                markVisual = ShowOnBody(element, Mathf.Max(duration, markUntil - Time.time), "ElementMark", frames);
                return;
            }
            ShowOnBody(element, duration, null, frames);
        }

        private SkillEffectOnHit ShowOnBody(ElementType element, float duration, string channel, Sprite[] frames = null)
        {
            frames ??= SkillTreeManager.Instance?.GetElementalEffectSprites(element);
            float scale = element switch
            {
                ElementType.Ice => .50f,
                ElementType.Poison => .64f,
                _ => .75f
            };
            return SkillEffectOnHit.SpawnEffect(transform, frames, duration, scale, 0f, 12f, channel, centerOnBody: true);
        }

        private static Sprite[] GetReactionFrames(Reaction reaction)
        {
            if (ReactionFrames.TryGetValue(reaction, out var frames)) return frames;
            string name = reaction switch
            {
                Reaction.Melt => "TanChay",
                Reaction.Overload => "QuaTai",
                Reaction.Fracture => "RanGiap",
                Reaction.ToxicFire => "DocHoa",
                Reaction.ToxicLightning => "LoiDoc",
                Reaction.FrostMist => "DocSuong",
                Reaction.TripleSeal => "TamAn",
                _ => null
            };
            if (name == null) return null;
            frames = Resources.LoadAll<Sprite>("PhanUngNguyenTo/" + name);
            System.Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            ReactionFrames.Add(reaction, frames);
            return frames;
        }

        private void ShowReaction(Reaction reaction, float duration, float scale, string channel, bool finishingBlow = false)
        {
            SkillEffectOnHit.SpawnEffect(transform, GetReactionFrames(reaction), duration, scale, 0f, 12f,
                channel, centerOnBody: true, allowDeathImpact: finishingBlow);
        }

        private void Feedback(string name, Reaction reaction)
        {
            bool dead = SkillEffectOnHit.IsTargetDead(transform);
            if (reaction != Reaction.Fracture || dead)
                ShowReaction(reaction, .85f, 1.12f, "ReactionImpact", dead);
            DamagePopup.CreateReaction(transform.position, name);

            // PHÁT ÂM THANH PHẢN ỨNG NGUYÊN TỐ KHỚP FRAME HIỆU ỨNG HÌNH ẢNH
            switch (reaction)
            {
                case Reaction.Overload:
                    Game.Audio.GameSFX.PlayOverload();
                    break;
                case Reaction.ToxicLightning:
                    Game.Audio.GameSFX.PlayToxicLightning();
                    break;
                case Reaction.ToxicFire:
                    Game.Audio.GameSFX.PlayToxicFire();
                    break;
                case Reaction.Melt:
                    Game.Audio.GameSFX.PlayMelt();
                    break;
                case Reaction.Fracture:
                    Game.Audio.GameSFX.PlayFracture();
                    break;
                case Reaction.FrostMist:
                    Game.Audio.GameSFX.PlayFrostMist();
                    break;
                case Reaction.TripleSeal:
                    Game.Audio.GameSFX.PlayTripleSeal();
                    break;
            }
        }

        private void Stagger()
        {
            if (IsBoss || SkillEffectOnHit.IsTargetDead(transform)) return;
            StopEffect(ref reactionStunCoroutine);
            reactionStunCoroutine = StartCoroutine(ReactionStun());
            RefreshModifiers();
        }

        private IEnumerator ReactionStun()
        {
            yield return new WaitForSeconds(.3f);
            reactionStunCoroutine = null;
            RefreshModifiers();
        }

        private IEnumerator Fracture()
        {
            yield return new WaitForSeconds(3f);
            fractureCoroutine = null;
            RefreshModifiers();
        }

        private void ApplyMist()
        {
            if (IsBoss || SkillEffectOnHit.IsTargetDead(transform)) return;
            StopEffect(ref mistCoroutine);
            mistCoroutine = StartCoroutine(MistSlow());
            RefreshModifiers();
        }

        private IEnumerator MistSlow()
        {
            yield return new WaitForSeconds(1.15f);
            mistCoroutine = null;
            RefreshModifiers();
        }

        private static void SpawnZone(Vector3 center, int damage, bool mist, QuestHit questHit)
        {
            var frames = GetReactionFrames(mist ? Reaction.FrostMist : Reaction.ToxicFire);
            SkillEffectOnHit.SpawnCastEffect(center + Vector3.down * .28f, frames, 2.4f, 1.65f);
            var zone = new GameObject("ElementalReactionZone");
            zone.transform.position = center;
            var host = zone.AddComponent<SkillEffectOnHit>();
            host.StartCoroutine(ZoneTicks(center, Scaled(damage, mist ? .12f : .2f), mist, questHit));
            Destroy(host.gameObject, 2.4f);
        }

        private static IEnumerator ZoneTicks(Vector3 center, int damage, bool mist, QuestHit questHit)
        {
            for (int i = 0; i < 3; i++)
            {
                yield return new WaitForSeconds(.65f);
                foreach (var enemy in Nearby(center, 1.7f))
                {
                    if (mist) enemy.ApplyMist();
                    enemy.ShowReaction(mist ? Reaction.FrostMist : Reaction.ToxicFire,
                        mist && !enemy.IsBoss ? 1.15f : .62f, .8f, "ReactionZoneHit");
                    enemy.TakeDamageSilent(damage, questHit);
                }
            }
        }

        private static List<StatusEffectReceiver> Nearby(Vector2 center, float radius)
        {
            var result = new List<StatusEffectReceiver>();
            var seen = new HashSet<Transform>();
            foreach (var collider in Physics2D.OverlapCircleAll(center, radius))
            {
                var target = EnemyRoot(collider);
                if (!target || !seen.Add(target) || SkillEffectOnHit.IsTargetDead(target)) continue;
                result.Add(For(target));
            }
            return result;
        }

        internal static Transform EnemyRoot(Component collider)
        {
            var nhan = collider.GetComponentInParent<Nhan.EnemyHealth>();
            if (nhan) return nhan.transform;
            var dat = collider.GetComponentInParent<Dat.EnemyHealth>();
            if (dat) return dat.transform;
            var boss = collider.GetComponentInParent<global::BossHealth>();
            if (boss) return boss.transform;
            var datBoss = collider.GetComponentInParent<Dat.BossHealth>();
            return datBoss ? datBoss.transform : null;
        }

        private static int Scaled(int damage, float scale) => Mathf.Max(1, Mathf.RoundToInt(damage * scale));
        private bool IsBoss => globalBossHealth || datBossHealth;
    }
}