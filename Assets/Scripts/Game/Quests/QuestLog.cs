using System;
using System.Collections.Generic;
using Game.CharacterSystem;
using Game.SaveSystem;
using Nhan;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Quests
{
    public enum QuestHit { None, Arrow, Sword, Fire }

    [Serializable]
    public sealed class QuestSave
    {
        public List<QuestProgress> progress = new List<QuestProgress>();
        public List<string> openedForestChests = new List<string>();
        public bool ashGuardianDefeated;
        public int gold;
        public int[] rotations = new int[5];
    }

    [Serializable]
    public sealed class QuestProgress
    {
        public string id;
        public int count;
        public bool claimed;
        public long deadlineUtc;
    }

    internal static class QuestLog
    {
        internal const string Lobby = "Assets/Scenes/Nhan/SANH.unity";
        internal const string Forest = "Assets/Scenes/Nhan/MAP.unity";
        internal const string Lava = "Assets/Map2/Map2.unity";
        internal const string Archer = "Archer";
        internal const string Sword = "Swordsman";
        internal const string Mage = "Enchantress";

        internal sealed class Task
        {
            internal readonly string Id, Hero, Title, Map, Objective;
            internal readonly int Goal, Gold, Keys, Minutes;
            internal readonly string Scene;
            internal readonly QuestHit Hit;
            internal readonly bool AnyKill;
            internal Task(string id, string hero, string title, string scene, string objective, int goal, int gold, int keys, int minutes, QuestHit hit = QuestHit.None, bool anyKill = false)
            {
                Id = id; Hero = hero; Title = title; Map = scene == Forest ? "Màn 1 · Rừng" : "Màn 2 · Núi lửa"; Objective = objective;
                Goal = goal; Gold = gold; Keys = keys; Minutes = minutes;
                Scene = scene;
                Hit = hit; AnyKill = anyKill;
            }
        }

        private static readonly Task[] FirstTasks = {
            new Task("scout", Archer, "Mắt canh rừng", Forest, "Dùng Cung Thủ bắn hạ 3 quái.", 3, 90, 1, 20, QuestHit.Arrow),
            new Task("blade", Sword, "Mở lối bằng kiếm", Forest, "Dùng Kiếm Sĩ chém hạ 3 quái.", 3, 90, 1, 20, QuestHit.Sword),
            new Task("ashes", Mage, "Hỏa ấn giữa tro", Lava, "Dùng kỹ năng lửa của Pháp Sư hạ 2 quái.", 2, 110, 1, 25, QuestHit.Fire),
            new Task("chests", null, "Dấu vết đoàn đi trước", Forest, "Mở 2 rương khác nhau bằng bất kỳ nhân vật nào.", 2, 120, 1, 25),
            new Task("boss", null, "Hộ Vệ Tro", Lava, "Hạ Hộ Vệ Tro bằng bất kỳ nhân vật nào.", 1, 180, 2, 35)
        };

        private static readonly Task[][] Rotations = {
            new[] { FirstTasks[0], new Task("scout_lava", Archer, "Mũi tên xuyên tro", Lava, "Dùng Cung Thủ bắn hạ 3 quái.", 3, 105, 1, 25, QuestHit.Arrow),
                new Task("scout_deep_forest", Archer, "Quét đường rừng", Forest, "Dùng Cung Thủ bắn hạ 5 quái.", 5, 145, 1, 25, QuestHit.Arrow), new Task("scout_deep_lava", Archer, "Tên qua khe lửa", Lava, "Dùng Cung Thủ bắn hạ 6 quái.", 6, 175, 2, 30, QuestHit.Arrow) },
            new[] { FirstTasks[1], new Task("blade_lava", Sword, "Kiếm qua đèo tro", Lava, "Dùng Kiếm Sĩ chém hạ 3 quái.", 3, 105, 1, 25, QuestHit.Sword),
                new Task("blade_deep_forest", Sword, "Phá vòng vây", Forest, "Dùng Kiếm Sĩ chém hạ 5 quái.", 5, 145, 1, 25, QuestHit.Sword), new Task("blade_deep_lava", Sword, "Lưỡi kiếm trong lò", Lava, "Dùng Kiếm Sĩ chém hạ 6 quái.", 6, 175, 2, 30, QuestHit.Sword) },
            new[] { FirstTasks[2], new Task("ashes_forest", Mage, "Hỏa quang dưới tán rừng", Forest, "Dùng kỹ năng lửa của Pháp Sư hạ 3 quái.", 3, 100, 1, 20, QuestHit.Fire),
                new Task("ashes_deep_lava", Mage, "Dập tàn tro", Lava, "Dùng kỹ năng lửa của Pháp Sư hạ 4 quái.", 4, 160, 1, 30, QuestHit.Fire), new Task("ashes_deep_forest", Mage, "Đuốc dẫn đường", Forest, "Dùng kỹ năng lửa của Pháp Sư hạ 5 quái.", 5, 165, 2, 30, QuestHit.Fire) },
            new[] { FirstTasks[3],
                new Task("trail_forest", null, "Canh đường rừng", Forest, "Hạ 4 quái thường bằng bất kỳ nhân vật nào.", 4, 110, 1, 20, anyKill: true),
                new Task("trail_lava", null, "Tuần tra đường tro", Lava, "Hạ 4 quái thường bằng bất kỳ nhân vật nào.", 4, 120, 1, 25, anyKill: true),
                new Task("trail_lava_deep", null, "Thăm dò lòng núi", Lava, "Hạ 7 quái thường bằng bất kỳ nhân vật nào.", 7, 170, 2, 30, anyKill: true) },
            new[] { FirstTasks[4],
                new Task("guard_lava", null, "Dọn lối tới lò", Lava, "Hạ 6 quái thường bằng bất kỳ nhân vật nào.", 6, 150, 1, 30, anyKill: true),
                new Task("guard_forest", null, "Dọn lối qua hang", Forest, "Hạ 6 quái thường bằng bất kỳ nhân vật nào.", 6, 140, 1, 25, anyKill: true),
                new Task("guard_forest_deep", null, "Mở đường cho đoàn", Forest, "Hạ 8 quái thường bằng bất kỳ nhân vật nào.", 8, 175, 2, 35, anyKill: true) }
        };
        internal static int SlotCount => Rotations.Length;
        internal static Task At(int slot) => Rotations[slot][Data.rotations[slot]];
        internal static long UtcNow => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        internal static string RefreshNotice { get; private set; }

        private static readonly HashSet<string> lobbyAccepts = new HashSet<string>();
        internal static int Revision { get; private set; }
        internal static QuestSave Data { get; private set; } = new QuestSave();
        internal static string ActiveHero => CharacterManager.Instance?.ActiveSlot?.data?.characterId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize()
        {
            RefreshNotice = null;
            Load(null);
            lobbyAccepts.Clear();
            SceneManager.sceneLoaded -= SceneLoaded;
            SceneManager.sceneLoaded += SceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartCurrentScene() => SceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);

        private static void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            if (scene.path != Lobby) lobbyAccepts.Clear();
            if (scene.path != Lobby && scene.path != Forest && scene.path != Lava) return;
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponent<QuestJournal>()) return;
            var journal = new GameObject("Quest Journal");
            SceneManager.MoveGameObjectToScene(journal, scene);
            journal.AddComponent<QuestJournal>();
        }

        internal static void Load(QuestSave save)
        {
            Revision++;
            Data = save ?? new QuestSave();
            Data.progress ??= new List<QuestProgress>();
            Data.openedForestChests ??= new List<string>();
            if (Data.rotations == null || Data.rotations.Length != SlotCount)
                Data.rotations = new int[SlotCount];
            for (int i = 0; i < SlotCount; i++)
            {
                Data.rotations[i] = Mathf.Clamp(Data.rotations[i], 0, Rotations[i].Length - 1);
                var task = At(i);
                var progress = Find(task);
                if (progress != null && progress.deadlineUtc <= 0 && !progress.claimed && Count(task) < task.Goal)
                    progress.deadlineUtc = UtcNow + task.Minutes * 60;
            }
        }

        internal static void ResetRun()
        {
            var pending = new List<Task>();
            for (int i = 0; i < SlotCount; i++)
                if (lobbyAccepts.Contains(At(i).Id))
                    pending.Add(At(i));
            Load(null);
            RefreshNotice = null;
            for (int i = 0; i < SlotCount; i++)
            {
                int choice = Array.FindIndex(Rotations[i], pending.Contains);
                if (choice < 0) continue;
                Data.rotations[i] = choice;
                Data.progress.Add(NewProgress(At(i)));
            }
            lobbyAccepts.Clear();
        }

        private static QuestProgress NewProgress(Task task) =>
            new QuestProgress { id = task.Id, deadlineUtc = UtcNow + task.Minutes * 60 };

        private static bool Expired(Task task, QuestProgress progress, long now) =>
            !progress.claimed && Count(task) < task.Goal && progress.deadlineUtc > 0 && now >= progress.deadlineUtc;

        internal static void Tick(long now)
        {
            bool changed = false;
            for (int i = 0; i < SlotCount; i++)
            {
                var task = At(i);
                var progress = Find(task);
                if (progress == null || (!progress.claimed && !Expired(task, progress, now))) continue;
                Rotate(i, progress, !progress.claimed);
                changed = true;
            }
            if (changed && GameSaveManager.HasSaveData()) GameSaveManager.SaveGame();
        }

        private static void Rotate(int slot, QuestProgress progress, bool expired)
        {
            if (progress != null)
            {
                Data.progress.Remove(progress);
                lobbyAccepts.Remove(progress.id);
            }
            int next = Data.rotations[slot] + 1;
            if (next >= Rotations[slot].Length)
                next = slot >= 3 && CountOneOffAlreadyDone(slot) ? 1 : 0;
            Data.rotations[slot] = next;
            if (expired) RefreshNotice = "Đã hết hạn · Đề nghị mới: " + At(slot).Title;
            Revision++;
        }

        private static bool CountOneOffAlreadyDone(int slot) =>
            slot == 3 ? Data.openedForestChests.Count >= FirstTasks[3].Goal : Data.ashGuardianDefeated;

        internal static bool Swap(int slot, Task expected)
        {
            if (SceneManager.GetActiveScene().path != Lobby || At(slot) != expected) return false;
            var progress = Find(expected);
            if (progress != null && (progress.claimed || Count(expected) >= expected.Goal)) return false;
            Rotate(slot, progress, false);
            RefreshNotice = "Đề nghị mới · " + At(slot).Title;
            if (GameSaveManager.HasSaveData()) GameSaveManager.SaveGame();
            return true;
        }

        internal static QuestProgress Find(Task task) => Data.progress.Find(p => p != null && p.id == task.Id);

        internal static int Count(Task task)
        {
            var progress = Find(task);
            if (progress == null) return 0;
            if (task.Id == "chests") return Mathf.Min(task.Goal, Data.openedForestChests.Count);
            if (task.Id == "boss") return Data.ashGuardianDefeated ? 1 : 0;
            return Mathf.Clamp(progress.count, 0, task.Goal);
        }

        internal static void Accept(Task task)
        {
            if (Find(task) != null) return;
            Data.progress.Add(NewProgress(task));
            Revision++;
            if (SceneManager.GetActiveScene().path == Lobby) lobbyAccepts.Add(task.Id);
            // A first-time player must still see Chơi tiếp disabled until a run exists.
            if (GameSaveManager.HasSaveData()) GameSaveManager.SaveGame();
        }

        internal static bool CanClaim(Task task)
        {
            var progress = Find(task);
            return progress != null && !progress.claimed && Count(task) >= task.Goal &&
                !string.IsNullOrEmpty(ActiveHero) &&
                SkillTreeManager.Instance != null;
        }

        internal static void Claim(Task task)
        {
            if (!CanClaim(task)) return;
            Find(task).claimed = true;
            Data.gold += task.Gold;
            SkillTreeManager.Instance.AddKeys(task.Keys, task.Hero ?? ActiveHero);
            RefreshNotice = $"Đã nhận {task.Gold} vàng và {task.Keys} chìa khóa.";
            for (int i = 0; i < SlotCount; i++)
            {
                if (At(i) != task) continue;
                Rotate(i, Find(task), false);
                break;
            }
            GameSaveManager.SaveGame();
        }

        internal static void ChestOpened(Component chest, string id)
        {
            Tick(UtcNow);
            if (chest.gameObject.scene.path == Forest && !Data.openedForestChests.Contains(id))
            {
                Data.openedForestChests.Add(id);
                Revision++;
            }
        }

        internal static void EnemyFell(Component enemy, QuestHit hit)
        {
            string scene = enemy.gameObject.scene.path;
            if (scene != Forest && scene != Lava) return;
            Tick(UtcNow);
            if (scene == Lava && enemy.GetComponent<BossJumpMovement>())
            {
                if (Data.ashGuardianDefeated) return;
                Data.ashGuardianDefeated = true;
                Revision++;
                GameSaveManager.SaveGame();
                return;
            }

            bool changed = false;
            for (int i = 0; i < SlotCount; i++)
            {
                var task = At(i);
                if (task.Scene != scene || (!task.AnyKill && (task.Hit == QuestHit.None || task.Hit != hit))) continue;
                var progress = Find(task);
                if (progress == null || progress.claimed || progress.count >= task.Goal) continue;
                progress.count++;
                changed = true;
            }
            if (!changed) return;
            Revision++;
            GameSaveManager.SaveGame();
        }

        internal static string HeroName(string id)
        {
            switch (id)
            {
                case Archer: return "Cung Thủ";
                case Sword: return "Kiếm Sĩ";
                case Mage: return "Pháp Sư";
                default: return "Nhiệm vụ chung";
            }
        }
    }
}
