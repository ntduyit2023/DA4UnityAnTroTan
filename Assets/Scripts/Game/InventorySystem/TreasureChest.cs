using System.Collections.Generic;
using UnityEngine;
using Nhan;

namespace Game.InventorySystem
{
    /// <summary>
    /// ====================================================================================
    /// SCRIPT QUẢN LÝ RƯƠNG KHO BÁU TRÊN MAP (TREASURE CHEST SYSTEM)
    /// ====================================================================================
    /// Tác dụng: Gắn vào GameObject Rương kho báu trên bản đồ.
    /// Khi nhân vật active lại gần:
    /// 1. Tự động hiển thị bong bóng thông báo "[E] Mở Rương" phía trên rương.
    /// 2. Khi nhấn phím E: Kích hoạt Animation mở rương, phát âm thanh.
    /// 3. Tính toán trọng số ngẫu nhiên rớt 3 vật phẩm ra 2 BÊN RƯƠNG (Trái & Phải).
    /// 4. Người chơi đi qua vật phẩm rơi ra sẽ tự động nhặt vào Túi đồ (InventoryManager).
    /// ====================================================================================
    /// </summary>
    [AddComponentMenu("Game/Treasure Chest")]
    public class TreasureChest : MonoBehaviour
    {
        /// <summary>
        /// Struct lưu trữ thông tin vật phẩm trong bảng Loot (Loot Table).
        /// </summary>
        [System.Serializable]
        public struct LootEntry
        {
            [Tooltip("Dữ liệu vật phẩm (ItemData)")]
            public ItemData itemData;

            [Tooltip("Số lượng vật phẩm khi rơi (mặc định = 1)")]
            public int quantity;

            [Tooltip("Trọng số tỉ lệ xuất hiện. Càng lớn càng dễ rơi. Vd: Cấp 1 & Máu = 70, Cấp 2 = 25, Cấp 3 = 5")]
            public int weight;
        }

        [Header("=== CẤU HÌNH RƯƠNG KHO BÁU ===")]
        [Tooltip("Danh sách các vật phẩm có thể rớt và trọng số tỉ lệ")]
        public List<LootEntry> lootTable = new List<LootEntry>();

        [Tooltip("Số lượng vật phẩm rơi ra khi mở rương (Mặc định = 3)")]
        public int dropCount = 3;

        [Tooltip("(Tùy chọn) Prefab ItemPickup dùng để sinh ra item trên map. Nếu để trống script sẽ tự tạo tự động")]
        public GameObject itemPickupPrefab;

        [Header("=== CẤU HÌNH RƠI CHÌA KHÓA (KEY) ===")]
        [Tooltip("Tỉ lệ rơi Chìa Khóa (0-1). 0.5 = 50% cơ hội rơi key")]
        [Range(0f, 1f)]
        public float keyDropChance = 0.5f;

        [Tooltip("Số lượng Chìa Khóa rơi tối thiểu")]
        public int keyDropMin = 1;

        [Tooltip("Số lượng Chìa Khóa rơi tối đa")]
        public int keyDropMax = 2;

        [Tooltip("Sprite của Chìa Khóa (kéo key.png vào đây)")]
        public Sprite keySprite;

        [Header("=== GIAO DIỆN BONG BÓNG THÔNG BÁO ===")]
        [Tooltip("GameObject hiển thị thông báo 'Nhấn E để mở rương' phía trên rương (Nếu để trống sẽ tự tạo tự động)")]
        public GameObject interactionPromptGO;

        [Tooltip("Phím tương tác mở rương (Mặc định: Phím E)")]
        public KeyCode interactKey = KeyCode.E;

        [Tooltip("Khoảng cách tối đa để nhân vật tương tác mở rương")]
        public float interactDistance = 2.0f;

        [Tooltip("Độ cao của bong bóng thông báo phía trên rương")]
        public float promptOffsetY = 1.2f;

        [Header("=== ANIMATION & ÁNH SÁNG / ÂM THANH ===")]
        [Tooltip("Component Animator của rương")]
        public Animator animator;

        [Tooltip("(Tùy chọn) Sprite hiển thị sau khi rương đã mở (nếu không dùng Animator)")]
        public Sprite openedSprite;

        [Tooltip("(Tùy chọn) Âm thanh khi mở rương")]
        public AudioClip openSound;

        // ─── Biến Trạng Thái Runtime ───────────────────────────────────────
        private bool _isOpened = false;       // Đánh dấu rương đã mở chưa
        public bool IsOpened => _isOpened;
        private bool _playerInRange = false;  // Đánh dấu người chơi có đang ở gần rương không
        private AudioSource _audioSource;     // Component phát âm thanh

        public void SetOpenedWithoutLoot()
        {
            _isOpened = true;
            _playerInRange = false;
            SetPromptVisible(false);

            if (interactionPromptGO != null)
            {
                interactionPromptGO.SetActive(false);
            }

            if (animator == null)
                animator = GetComponent<Animator>();

            if (animator != null)
            {
                animator.SetBool("isOpened", true);
                animator.Play("Opened", 0, 1f);
                animator.enabled = false;
            }
            if (openedSprite != null)
            {
                SpriteRenderer sr = GetComponent<SpriteRenderer>();
                if (sr != null) sr.sprite = openedSprite;
            }
        }

        private void Start()
        {
            // Tự động lấy Component Animator nếu chưa gán trên Inspector
            if (animator == null)
                animator = GetComponent<Animator>();

            _audioSource = GetComponent<AudioSource>();

            // Tự động khởi tạo bong bóng thông báo nếu chưa kéo thả UI
            CreateDefaultPromptBubble();

            // Kiểm tra trực tiếp file save xem rương này đã được mở chưa
            string path = Game.SaveSystem.GameSaveManager.GetHierarchyPath(transform);
            if (Game.SaveSystem.GameSaveManager.IsChestOpened(path))
            {
                SetOpenedWithoutLoot();
            }
            else
            {
                SetPromptVisible(false);
            }
        }

        private void Update()
        {
            // Nếu rương đã mở thì không xử lý tương tác nữa
            if (_isOpened)
            {
                _playerInRange = false;
                SetPromptVisible(false);
                return;
            }

            // Kiểm tra khoảng cách thực tế đến nhân vật active
            CheckDistanceToPlayer();

            // Khi người chơi ở gần và nhấn phím E -> Mở rương
            if (_playerInRange && !ReviveStonePickup.BlocksInput && Input.GetKeyDown(interactKey))
            {
                OpenChest();
            }
        }

        /// <summary>
        /// Kiểm tra khoảng cách giữa rương và nhân vật đang điều khiển (ActiveCharacter).
        /// </summary>
        private void CheckDistanceToPlayer()
        {
            if (_isOpened)
            {
                _playerInRange = false;
                SetPromptVisible(false);
                return;
            }

            if (CharacterSystem.CharacterManager.Instance == null) return;
            Transform activeTransform = CharacterSystem.CharacterManager.Instance.ActiveCharacterTransform;
            if (activeTransform == null) return;

            float dist = Vector2.Distance(transform.position, activeTransform.position);
            bool inDist = dist <= interactDistance;

            if (inDist != _playerInRange)
            {
                _playerInRange = inDist;
                SetPromptVisible(inDist);
            }
        }

        /// <summary>
        /// Bật/tắt hiển thị bong bóng thông báo "[E] Mở Rương".
        /// </summary>
        private void SetPromptVisible(bool visible)
        {
            if (interactionPromptGO != null)
                interactionPromptGO.SetActive(visible);
        }

        /// <summary>
        /// Tự động tạo bong bóng thông báo World-Space hiển thị phía trên rương nếu người dùng chưa kéo UI sẵn vào Inspector.
        /// </summary>
        private void CreateDefaultPromptBubble()
        {
            if (interactionPromptGO != null) return;

            Transform existing = transform.Find("InteractionPrompt");
            if (existing != null)
            {
                interactionPromptGO = existing.gameObject;
                return;
            }

            // Tạo GameObject Bong bóng thông báo
            interactionPromptGO = new GameObject("InteractionPrompt");
            interactionPromptGO.transform.SetParent(transform);
            interactionPromptGO.transform.localPosition = new Vector3(0, promptOffsetY, 0);

            // Tạo Canvas World Space
            Canvas canvas = interactionPromptGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 50;

            RectTransform rect = interactionPromptGO.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(2.4f, 0.7f);

            // Tạo Nền (Background)
            GameObject bgObj = new GameObject("Background");
            bgObj.transform.SetParent(interactionPromptGO.transform, false);
            UnityEngine.UI.Image bgImg = bgObj.AddComponent<UnityEngine.UI.Image>();
            bgImg.color = new Color(0.12f, 0.12f, 0.12f, 0.88f);

            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;

            // Tạo Chữ (Text)
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(bgObj.transform, false);
            TMPro.TextMeshProUGUI tmp = textObj.AddComponent<TMPro.TextMeshProUGUI>();
            tmp.text = "[E] Mở Rương";
            tmp.fontSize = 0.45f;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = new Color(1.0f, 0.85f, 0.2f); // Màu vàng sáng kim loại

            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;

            interactionPromptGO.SetActive(false);
        }

        /// <summary>
        /// ====================================================================================
        /// HÀM XỬ LÝ MỞ RƯƠNG:
        /// 1. Phát animation mở rương.
        /// 2. Đổi Sprite hình rương mở.
        /// 3. Phát âm thanh mở rương.
        /// 4. Sinh các vật phẩm rớt ra 2 bên rương (Trái & Phải).
        /// 5. LƯU THÀNH PHẦN RƯƠNG ĐÃ MỞ VÀO FILE SAVE NGAY LẬP TỨC!
        /// ====================================================================================
        /// </summary>
        public void OpenChest()
        {
            if (_isOpened) return;
            _isOpened = true;
            _playerInRange = false;

            // 1. ĐĂNG KÝ VÀ LƯU TRẠNG THÁI RƯƠNG ĐÃ MỞ VÀO FILE SAVE TRƯỚC KHI SPAWN ĐỒ
            string path = Game.SaveSystem.GameSaveManager.GetHierarchyPath(transform);
            Game.Quests.QuestLog.ChestOpened(this, path);
            Game.SaveSystem.GameSaveManager.RegisterOpenedChest(path);

            // Ẩn thông báo tương tác
            SetPromptVisible(false);

            // 2. Kích hoạt Animation mở rương
            if (animator != null)
            {
                animator.SetTrigger("open");
                animator.SetBool("isOpened", true);
            }

            // 3. Đổi Sprite rương đã mở (nếu có cấu hình)
            if (openedSprite != null)
            {
                SpriteRenderer sr = GetComponent<SpriteRenderer>();
                if (sr != null) sr.sprite = openedSprite;
            }

            // 4. Phát âm thanh mở rương
            if (openSound != null && _audioSource != null)
            {
                _audioSource.PlayOneShot(openSound);
            }

            // 5. Sinh các vật phẩm rớt ra 2 BÊN RƯƠNG
            SpawnLoot();

            // 6. Rơi Chìa Khóa (Key) với tỉ lệ ngẫu nhiên
            SpawnKeys();
            GameDHN.Story.AnTroTanStory.ChestOpened(this);

            Debug.Log($"[TreasureChest] Đã mở rương kho báu {path} và LƯU TRẠNG THÁI RỖNG!");
        }

        /// <summary>
        /// Sinh các vật phẩm ngẫu nhiên dựa theo bảng LootTable và phân bổ vị trí rơi ra 2 bên rương.
        /// </summary>
        private void SpawnLoot()
        {
            if (lootTable == null || lootTable.Count == 0)
            {
                Debug.LogWarning($"[TreasureChest] Bảng LootTable của {gameObject.name} đang bị TRỐNG!");
                return;
            }

            float baseSideDistance = 1.3f; // Khoảng cách văng ra 2 bên rương
            float sideSpacing = 0.8f;      // Khoảng cách nếu rớt nhiều món cùng 1 bên

            for (int i = 0; i < dropCount; i++)
            {
                LootEntry picked = PickRandomLoot();
                if (picked.itemData != null)
                {
                    // Lần lượt rơi sang TRÁI (i=0), PHẢI (i=1), TRÁI XA HƠN (i=2), PHẢI XA HƠN (i=3)...
                    int side = (i % 2 == 0) ? -1 : 1;
                    int step = i / 2;

                    float xOffset = side * (baseSideDistance + step * sideSpacing) + Random.Range(-0.1f, 0.1f);
                    float yOffset = Random.Range(-0.15f, 0.15f); // Nhích nhẹ chiều cao để trông tự nhiên

                    Vector3 dropPosition = transform.position + new Vector3(xOffset, yOffset, 0f);

                    SpawnItemPickup(picked.itemData, picked.quantity > 0 ? picked.quantity : 1, dropPosition);
                }
            }
        }

        /// <summary>
        /// Thuật toán chọn vật phẩm ngẫu nhiên dựa theo Trọng số tỉ lệ (Weighted Random Selection).
        /// </summary>
        private LootEntry PickRandomLoot()
        {
            int totalWeight = 0;
            foreach (var entry in lootTable)
            {
                if (entry.itemData != null && entry.weight > 0)
                    totalWeight += entry.weight;
            }

            if (totalWeight <= 0)
            {
                int randIndex = Random.Range(0, lootTable.Count);
                return lootTable[randIndex];
            }

            int roll = Random.Range(0, totalWeight);
            int currentSum = 0;

            foreach (var entry in lootTable)
            {
                if (entry.itemData == null || entry.weight <= 0) continue;

                currentSum += entry.weight;
                if (roll < currentSum)
                {
                    return entry;
                }
            }

            return lootTable[0];
        }

        /// <summary>
        /// Sinh GameObject ItemPickup chứa dữ liệu vật phẩm tại vị trí đã tính toán trên Map.
        /// </summary>
        private void SpawnItemPickup(ItemData data, int qty, Vector3 position)
        {
            GameObject spawnedItemObj;

            if (itemPickupPrefab != null)
            {
                spawnedItemObj = Instantiate(itemPickupPrefab, position, Quaternion.identity);
            }
            else
            {
                // Tự động tạo GameObject Item Pickup mới trên Map nếu chưa gán Prefab
                spawnedItemObj = new GameObject($"Dropped_{data.itemName}");
                spawnedItemObj.transform.position = position;

                // Thêm SpriteRenderer hiển thị icon vật phẩm
                SpriteRenderer sr = spawnedItemObj.AddComponent<SpriteRenderer>();
                sr.sprite = data.icon;
                sr.sortingOrder = 10;

                // Thêm BoxCollider2D (Is Trigger) để phát hiện nhân vật đi qua nhặt đồ
                BoxCollider2D col = spawnedItemObj.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(0.8f, 0.8f);

                // Thêm script ItemPickup xử lý cộng đồ vào túi đồ (InventoryManager)
                ItemPickup pickup = spawnedItemObj.AddComponent<ItemPickup>();
                pickup.itemData = data;
                pickup.quantity = qty;
            }

            // Gán dữ liệu vật phẩm cho Component ItemPickup
            ItemPickup prefabPickup = spawnedItemObj.GetComponent<ItemPickup>();
            if (prefabPickup != null)
            {
                prefabPickup.itemData = data;
                prefabPickup.quantity = qty;
            }

            // Gán hình ảnh hiển thị của vật phẩm
            SpriteRenderer prefabSr = spawnedItemObj.GetComponent<SpriteRenderer>();
            if (prefabSr != null && data.icon != null)
            {
                prefabSr.sprite = data.icon;
                prefabSr.sortingOrder = 10;
            }
        }

        /// <summary>
        /// Rơi Chìa Khóa (Key) ra 2 bên rương khi mở rương (dùng cho Skill Tree).
        /// </summary>
        private void SpawnKeys()
        {
            if (Random.value > keyDropChance) return;

            int amountToDrop = Random.Range(keyDropMin, keyDropMax + 1);
            if (amountToDrop <= 0) return;

            for (int i = 0; i < amountToDrop; i++)
            {
                // Vị trí rơi chìa khóa (so le với item)
                float xOffset = Random.Range(-1.5f, 1.5f);
                float yOffset = Random.Range(-0.3f, 0.3f);
                Vector3 keyPos = transform.position + new Vector3(xOffset, yOffset, 0f);

                GameObject keyObj = new GameObject($"Dropped_Key_{i + 1}");
                keyObj.transform.position = keyPos;

                // Sprite Renderer
                SpriteRenderer sr = keyObj.AddComponent<SpriteRenderer>();
                if (keySprite != null)
                {
                    sr.sprite = keySprite;
                }
                else
                {
                    // Fallback load key.png từ Resources/Sprites nếu chưa gán Inspector
                    sr.sprite = Resources.Load<Sprite>("Sprites/Nhan/key") ?? Resources.Load<Sprite>("key");
                }
                sr.sortingOrder = 11; // Nổi lên trên

                // Collider
                CircleCollider2D col = keyObj.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.4f;

                // KeyPickup component
                KeyPickup keyPickup = keyObj.AddComponent<KeyPickup>();
                keyPickup.keyAmount = 1;
            }
            Debug.Log($"[TreasureChest] Rớt {amountToDrop} Chìa Khóa (Key) tại rương!");
        }
    }
}
