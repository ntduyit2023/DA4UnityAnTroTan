using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using Game.CharacterSystem;
using Game.InventorySystem;
using Nhan;

namespace Game.SaveSystem
{
    // ─── CẤU TRÚC DỮ LIỆU FILE SAVE ───────────────────────────────────────
    [Serializable]
    public class SavedSkillTreeEntry
    {
        public string characterId;
        public int keyCount;
        public List<string> unlockedNodeIds = new List<string>();
    }

    [Serializable]
    public class SavedCharacterState
    {
        public string characterId;
        public int currentHealth;
        public int currentMana;
    }

    [Serializable]
    public class FullGameSavePayload
    {
        public string activeCharacterId = "Archer";
        public Game.Quests.QuestSave quests;

        // Chìa khóa & Cây kỹ năng
        public int keyCount = 0;
        public List<SavedSkillTreeEntry> skillTreeEntries = new List<SavedSkillTreeEntry>();

        // Inventory & Equipment (Trang bị & Túi đồ)
        public List<SavedItemStack> inventoryItems = new List<SavedItemStack>();
        public List<SavedEquipSlot> equippedItems = new List<SavedEquipSlot>();

        // Trạng thái nhân vật
        public List<SavedCharacterState> characterStates = new List<SavedCharacterState>();

        // Danh sách Rương kho báu đã mở & Vật phẩm ngoài đường đã nhặt
        public List<string> openedChestIds = new List<string>();
        public List<string> pickedUpGroundItemIds = new List<string>();
    }

    /// <summary>
    /// ====================================================================================
    /// HỆ THỐNG QUẢN LÝ LƯU / ĐỌC / RESET GAME DÙNG CHUNG (GAME SAVE MANAGER)
    /// ====================================================================================
    /// </summary>
    public static class GameSaveManager
    {
        public static string SavePath => Path.Combine(Application.persistentDataPath, "game_save.json");

        public static bool isPendingLoadGame = false;
        public static bool isSaveLoading = false; // Cờ chặn lưu đè khi đang Load

        // BỘ NHỚ LƯU TRỮ TOÀN CỤC BỎ QUA XUNG ĐỘT SCENE
        private static HashSet<string> _openedChestIdsRuntime = new HashSet<string>();
        private static HashSet<string> _pickedUpGroundItemsRuntime = new HashSet<string>();

        // Cấu hình lưu trữ tạm cho túi đồ để tránh bị xóa rỗng
        private static List<SavedItemStack> _cachedInventoryItems = new List<SavedItemStack>();
        private static List<SavedEquipSlot> _cachedEquippedItems = new List<SavedEquipSlot>();

        static GameSaveManager()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnGameStart()
        {
            Debug.Log("[GameSaveManager] RuntimeInitializeOnLoadMethod -> Tự động nạp Save khi bấm Play trong Unity Editor.");
            EnsureSaveDataLoaded();
        }

        public static bool HasSaveData()
        {
            return File.Exists(SavePath);
        }

        private static bool _isDataAlreadyLoaded = false;

        public static void EnsureSaveDataLoaded()
        {
            if (!_isDataAlreadyLoaded && HasSaveData())
            {
                LoadGame(null);
            }
        }

        /// <summary>
        /// Tạo đường dẫn phân cấp duy nhất và ổn định 100% cho GameObject trong Scene
        /// </summary>
        public static string GetHierarchyPath(Transform t)
        {
            if (t == null) return "";
            string path = t.name;
            Transform current = t;
            while (current.parent != null)
            {
                current = current.parent;
                path = current.name + "/" + path;
            }
            int posX = Mathf.RoundToInt(t.position.x * 100f);
            int posY = Mathf.RoundToInt(t.position.y * 100f);
            return $"{path}_pos({posX},{posY})";
        }

        public static bool IsChestOpened(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            if (_openedChestIdsRuntime.Contains(path)) return true;

            EnsureSaveDataLoaded();
            return _openedChestIdsRuntime.Contains(path);
        }

        public static void RegisterOpenedChest(string path)
        {
            if (!string.IsNullOrEmpty(path))
            {
                _openedChestIdsRuntime.Add(path);
                Debug.Log($"[GameSaveManager] Đã ghi nhận RƯƠNG ĐÃ MỞ: {path}");
                SaveGame();
            }
        }

        public static bool IsGroundItemPickedUp(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            if (_pickedUpGroundItemsRuntime.Contains(path)) return true;

            EnsureSaveDataLoaded();
            return _pickedUpGroundItemsRuntime.Contains(path);
        }

        public static void RegisterPickedUpGroundItem(string path)
        {
            if (!string.IsNullOrEmpty(path))
            {
                _pickedUpGroundItemsRuntime.Add(path);
                Debug.Log($"[GameSaveManager] Đã ghi nhận ĐỒ NGOÀI ĐƯỜNG ĐÃ NHẶT: {path}");
                SaveGame();
            }
        }

        /// <summary>
        /// Tự động nạp tất cả ItemData assets trong toàn bộ dự án
        /// </summary>
        public static ItemData[] GetAllItemDataInProject()
        {
            List<ItemData> list = new List<ItemData>();

            var fromResources = Resources.LoadAll<ItemData>("");
            if (fromResources != null) list.AddRange(fromResources);

            var fromMemory = Resources.FindObjectsOfTypeAll<ItemData>();
            foreach (var item in fromMemory)
            {
                if (item != null && !list.Contains(item))
                    list.Add(item);
            }

#if UNITY_EDITOR
            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:ItemData");
            foreach (string guid in guids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                ItemData asset = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemData>(path);
                if (asset != null && !list.Contains(asset))
                {
                    list.Add(asset);
                }
            }
#endif

            return list.ToArray();
        }

        /// <summary>
        /// Ghi đè lưu dữ liệu hiện tại vào file save duy nhất.
        /// </summary>
        public static void SaveGame()
        {
            if (isSaveLoading) return; // Đang Load game thì không được Save đè

            try
            {
                var payload = new FullGameSavePayload { quests = Game.Quests.QuestLog.Data };

                // 1. Lưu nhân vật active
                if (CharacterManager.Instance != null && CharacterManager.Instance.ActiveSlot != null)
                {
                    var activeSlot = CharacterManager.Instance.ActiveSlot;
                    if (activeSlot.data != null)
                        payload.activeCharacterId = activeSlot.data.characterId;
                }
                else if (!string.IsNullOrEmpty(CharacterManager.SelectedCharacterId))
                {
                    payload.activeCharacterId = CharacterManager.SelectedCharacterId;
                }

                // 2. Lưu Skill Tree & Kho Chìa Khóa riêng cho từng nhân vật
                if (SkillTreeManager.Instance != null)
                {
                    payload.keyCount = SkillTreeManager.Instance.KeyCount;
                    var allNodes = SkillTreeManager.Instance.GetAllCharacterUnlockedNodes();
                    var allKeys = SkillTreeManager.Instance.GetAllCharacterKeyCounts();

                    HashSet<string> allCharIds = new HashSet<string>(allNodes.Keys);
                    foreach (var k in allKeys.Keys) allCharIds.Add(k);

                    if (CharacterManager.Instance != null && CharacterManager.Instance.characterSlots != null)
                    {
                        foreach (var slot in CharacterManager.Instance.characterSlots)
                        {
                            if (slot?.data != null && !string.IsNullOrEmpty(slot.data.characterId))
                                allCharIds.Add(slot.data.characterId);
                        }
                    }

                    foreach (var charId in allCharIds)
                    {
                        var entry = new SavedSkillTreeEntry 
                        { 
                            characterId = charId,
                            keyCount = SkillTreeManager.Instance.GetKeyCount(charId)
                        };

                        if (allNodes.TryGetValue(charId, out var nodeSet))
                        {
                            foreach (var nodeId in nodeSet)
                            {
                                entry.unlockedNodeIds.Add(nodeId.ToString());
                            }
                        }
                        payload.skillTreeEntries.Add(entry);
                    }
                }

                // 3. Lưu Inventory & Equipment (Trang bị & Vật phẩm trong túi)
                if (InventoryManager.Instance != null && InventoryManager.Instance.Items != null)
                {
                    var currentItems = new List<SavedItemStack>();
                    foreach (var stack in InventoryManager.Instance.Items)
                    {
                        if (!stack.IsEmpty && stack.data != null)
                        {
                            currentItems.Add(new SavedItemStack
                            {
                                itemId = stack.data.itemId,
                                quantity = stack.quantity
                            });
                        }
                    }
                    if (currentItems.Count > 0 || _cachedInventoryItems.Count == 0)
                    {
                        _cachedInventoryItems = currentItems;
                    }
                }
                payload.inventoryItems = new List<SavedItemStack>(_cachedInventoryItems);

                if (EquipmentManager.Instance != null)
                {
                    var currentEquips = EquipmentManager.Instance.GetAllSavedEquipSlots();
                    if (currentEquips.Count > 0 || _cachedEquippedItems.Count == 0)
                    {
                        _cachedEquippedItems = currentEquips;
                    }
                }
                payload.equippedItems = new List<SavedEquipSlot>(_cachedEquippedItems);

                // 4. Lưu danh sách Rương kho báu đã mở (Từ bộ nhớ HashSet toàn cục)
                var chestsInScene = UnityEngine.Object.FindObjectsByType<TreasureChest>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var c in chestsInScene)
                {
                    if (c != null && c.IsOpened)
                    {
                        _openedChestIdsRuntime.Add(GetHierarchyPath(c.transform));
                    }
                }
                foreach (var id in _openedChestIdsRuntime)
                {
                    if (!payload.openedChestIds.Contains(id))
                        payload.openedChestIds.Add(id);
                }

                // 5. Lưu danh sách đồ ngoài đường đã nhặt (Từ bộ nhớ HashSet toàn cục)
                foreach (var path in _pickedUpGroundItemsRuntime)
                {
                    if (!payload.pickedUpGroundItemIds.Contains(path))
                        payload.pickedUpGroundItemIds.Add(path);
                }

                string json = JsonUtility.ToJson(payload, true);
                File.WriteAllText(SavePath, json);
                InventorySaveData.Save();

                Debug.Log($"[GameSaveManager] ĐÃ LƯU DỮ LIỆU THÀNH CÔNG TẠI: {SavePath} (Vật phẩm: {payload.inventoryItems.Count}, Rương đã mở: {payload.openedChestIds.Count})");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GameSaveManager] Lỗi khi lưu game: {ex.Message}");
            }
        }

        /// <summary>
        /// Đọc file save và khôi phục lại trạng thái game.
        /// </summary>
        public static bool LoadGame(ItemData[] itemDatabase = null)
        {
            if (!HasSaveData())
            {
                Debug.LogWarning("[GameSaveManager] Không tìm thấy file save.");
                return false;
            }

            isSaveLoading = true;

            try
            {
                string json = File.ReadAllText(SavePath);
                var payload = JsonUtility.FromJson<FullGameSavePayload>(json);
                if (payload == null)
                {
                    isSaveLoading = false;
                    return false;
                }

                // Cập nhật Cache dữ liệu túi đồ & trang bị
                if (payload.inventoryItems != null) _cachedInventoryItems = new List<SavedItemStack>(payload.inventoryItems);
                if (payload.equippedItems != null) _cachedEquippedItems = new List<SavedEquipSlot>(payload.equippedItems);

                Game.Quests.QuestLog.Load(payload.quests);

                // Nạp HashSet rương đã mở và đồ ngoài đường đã nhặt vào bộ nhớ
                if (payload.openedChestIds != null)
                {
                    foreach (var id in payload.openedChestIds)
                        _openedChestIdsRuntime.Add(id);
                }

                if (payload.pickedUpGroundItemIds != null)
                {
                    foreach (var id in payload.pickedUpGroundItemIds)
                        _pickedUpGroundItemsRuntime.Add(id);
                }

                // 1. Khôi phục Cây Kỹ Năng & Kho Chìa Khóa dùng chung
                if (SkillTreeManager.Instance != null && payload.skillTreeEntries != null)
                {
                    var dictNodes = new Dictionary<string, List<SkillNodeId>>();

                    foreach (var entry in payload.skillTreeEntries)
                    {
                        List<SkillNodeId> list = new List<SkillNodeId>();
                        foreach (var name in entry.unlockedNodeIds)
                        {
                            if (Enum.TryParse<SkillNodeId>(name, out var id))
                                list.Add(id);
                        }
                        dictNodes[entry.characterId] = list;
                    }

                    // Nạp nodes từng nhân vật
                    SkillTreeManager.Instance.LoadDataPerCharacter(dictNodes, null);

                    // Nạp kho key dùng chung (giữ nguyên kể cả khi bằng 0, không tự ý reset về 10)
                    int restoredKeys = payload.keyCount >= 0 ? payload.keyCount : SkillTreeManager.Instance.startingKeys;
                    SkillTreeManager.Instance.SetKeyCount(restoredKeys);
                }

                // 2. Tự động tìm kiếm ItemData toàn bộ dự án nếu chưa truyền vào
                if (itemDatabase == null || itemDatabase.Length == 0)
                {
                    itemDatabase = GetAllItemDataInProject();
                }

                if (itemDatabase != null && itemDatabase.Length > 0)
                {
                    InventorySaveData.Restore(payload.inventoryItems, payload.equippedItems, itemDatabase);
                }

                // 3. Khôi phục nhân vật active (chỉ khi load game ban đầu hoặc chưa có nhân vật active)
                if (CharacterManager.Instance != null && !string.IsNullOrEmpty(payload.activeCharacterId))
                {
                    bool needSwitch = isPendingLoadGame || CharacterManager.Instance.ActiveSlot == null || CharacterManager.Instance.ActiveSlot.data == null;
                    if (needSwitch)
                    {
                        CharacterManager.SelectedCharacterId = payload.activeCharacterId;
                        CharacterManager.SelectedCharacterIndex = CharacterManager.Instance.FindIndexById(payload.activeCharacterId);
                        CharacterManager.Instance.SwitchCharacterById(payload.activeCharacterId);
                    }
                }

                // 4. Khôi phục trạng thái Rương Kho Báu đã mở
                var chests = UnityEngine.Object.FindObjectsByType<TreasureChest>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var c in chests)
                {
                    if (c != null)
                    {
                        string path = GetHierarchyPath(c.transform);
                        if (_openedChestIdsRuntime.Contains(path))
                        {
                            c.SetOpenedWithoutLoot();
                        }
                    }
                }

                // 5. Khôi phục đồ đạc ngoài đường đã nhặt (xóa bỏ khỏi scene MAP)
                var groundItems = UnityEngine.Object.FindObjectsByType<ItemPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var item in groundItems)
                {
                    if (item != null)
                    {
                        string path = GetHierarchyPath(item.transform);
                        if (_pickedUpGroundItemsRuntime.Contains(path))
                        {
                            UnityEngine.Object.Destroy(item.gameObject);
                        }
                    }
                }

                _isDataAlreadyLoaded = true;
                isSaveLoading = false;
                Debug.Log($"[GameSaveManager] ĐÃ ĐỒNG BỘ TRANG BỊ ({_cachedInventoryItems.Count} món) & RƯƠNG ĐÃ MỞ ({_openedChestIdsRuntime.Count} rương) KHI CHƠI TIẾP!");
                return true;
            }
            catch (Exception ex)
            {
                isSaveLoading = false;
                Debug.LogError($"[GameSaveManager] Lỗi khi đọc save file: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Reset toàn bộ dữ liệu: Xóa Save, Reset Inventory, Equipment, Skill Tree, Rương, Đồ ngoài đường.
        /// Giữ lại nhân vật mà người chơi đã chọn tại Sảnh.
        /// </summary>
        public static void ResetNewGame()
        {
            try
            {
                // 1. Giữ lại nhân vật đang chọn trước khi reset toàn bộ dữ liệu
                string keepCharId = null;
                int keepCharIdx = -1;
                if (CharacterManager.Instance != null && CharacterManager.Instance.ActiveSlot != null && CharacterManager.Instance.ActiveSlot.data != null)
                {
                    keepCharId = CharacterManager.Instance.ActiveSlot.data.characterId;
                    keepCharIdx = CharacterManager.Instance.ActiveIndex;
                }
                else if (!string.IsNullOrEmpty(CharacterManager.SelectedCharacterId))
                {
                    keepCharId = CharacterManager.SelectedCharacterId;
                    keepCharIdx = CharacterManager.SelectedCharacterIndex;
                }

                if (keepCharIdx >= 0)
                {
                    CharacterManager.SelectedCharacterIndex = keepCharIdx;
                }
                if (!string.IsNullOrEmpty(keepCharId))
                {
                    CharacterManager.SelectedCharacterId = keepCharId;
                }

                isPendingLoadGame = false;
                isSaveLoading = false;
                _openedChestIdsRuntime.Clear();
                Game.Quests.QuestLog.ResetRun();
                _pickedUpGroundItemsRuntime.Clear();
                _cachedInventoryItems.Clear();
                _cachedEquippedItems.Clear();

                if (File.Exists(SavePath)) File.Delete(SavePath);
                InventorySaveData.Delete();

                if (SkillTreeManager.Instance != null)
                {
                    SkillTreeManager.Instance.ResetAllSkillTrees();
                }

                if (InventoryManager.Instance != null)
                {
                    InventoryManager.Instance.ClearAll();
                }
                if (EquipmentManager.Instance != null)
                {
                    EquipmentManager.Instance.UnequipAll();
                }

                if (CharacterManager.Instance != null)
                {
                    foreach (var slot in CharacterManager.Instance.characterSlots)
                    {
                        if (slot != null && slot.health != null)
                        {
                            slot.health.SetHealth(slot.health.maxHealth);
                        }
                    }
                }

                // 2. Tạo file save mới sạch sẽ nhưng giữ đúng nhân vật đã chọn
                var payload = new FullGameSavePayload { quests = Game.Quests.QuestLog.Data };
                if (!string.IsNullOrEmpty(keepCharId))
                {
                    payload.activeCharacterId = keepCharId;
                }
                if (SkillTreeManager.Instance != null)
                {
                    payload.keyCount = SkillTreeManager.Instance.startingKeys;
                }
                string json = JsonUtility.ToJson(payload, true);
                File.WriteAllText(SavePath, json);
                _isDataAlreadyLoaded = true;

                Debug.Log($"[GameSaveManager] ĐÃ CHƠI MỚI (RESET TOÀN BỘ 100%) - Giữ đúng nhân vật: {keepCharId} (index {keepCharIdx})!");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GameSaveManager] Lỗi khi Reset New Game: {ex.Message}");
            }
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (UnityEngine.Object.FindFirstObjectByType<AutoSaveRunner>() == null)
            {
                GameObject go = new GameObject("[AutoSaveRunner]");
                go.AddComponent<AutoSaveRunner>();
                UnityEngine.Object.DontDestroyOnLoad(go);
            }

            if (HasSaveData())
            {
                var runner = UnityEngine.Object.FindFirstObjectByType<AutoSaveRunner>();
                if (runner != null)
                {
                    runner.StartCoroutine(ApplyAutoLoadRoutine());
                }
            }
        }

        private static IEnumerator ApplyAutoLoadRoutine()
        {
            yield return new WaitForEndOfFrame();
            yield return new WaitForSeconds(0.1f);
            LoadGame(null);
            Debug.Log("[GameSaveManager] ĐÃ TỰ ĐỘNG ĐỒNG BỘ TRANG BỊ & SKILL TREE & RƯƠNG!");
        }
    }

    /// <summary>
    /// Component chạy ngầm tự động quản lý phím tắt F5 (Quick Save) và tự động lưu mỗi 30s
    /// </summary>
    public class AutoSaveRunner : MonoBehaviour
    {
        private float _timer = 0f;

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F5) || Input.GetKeyDown(KeyCode.F6))
            {
                GameSaveManager.SaveGame();
                Debug.Log("[Quick Save] ĐÃ LƯU TRANG BỊ BẰNG PHÍM F5!");
            }

            _timer += Time.deltaTime;
            if (_timer >= 30f)
            {
                _timer = 0f;
                if (SceneManager.GetActiveScene().name == "MAP")
                {
                    GameSaveManager.SaveGame();
                    Debug.Log("[Auto Save] ĐÃ TỰ ĐỘNG LƯU TRANG BỊ (MỖI 30s)!");
                }
            }
        }

        void OnApplicationQuit()
        {
            if (SceneManager.GetActiveScene().name == "MAP")
            {
                GameSaveManager.SaveGame();
            }
        }

        void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && SceneManager.GetActiveScene().name == "MAP")
            {
                GameSaveManager.SaveGame();
            }
        }
    }
}
