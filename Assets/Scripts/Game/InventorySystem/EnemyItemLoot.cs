using System.Collections.Generic;
using UnityEngine;
using Nhan;

namespace Game.InventorySystem
{
    /// <summary>
    /// ====================================================================================
    /// SCRIPT QUẢN LÝ RỚT VẬT PHẨM KHI QUÁI BỊ TIÊU DIỆT (ENEMY ITEM LOOT)
    /// ====================================================================================
    /// Tác dụng: Gắn vào GameObject của Quái vật (Skeleton, Boss,...).
    /// Khi quái chết, script tự động tính toán và rơi ngẫu nhiên từ 1 đến 2 vật phẩm CẤP 1
    /// (Kiếm, Cung, Gậy phép, Áo giáp). KHÔNG rơi bình máu theo đúng thiết kế game.
    /// ====================================================================================
    /// </summary>
    [AddComponentMenu("Game/Enemy Item Loot")]
    public class EnemyItemLoot : MonoBehaviour
    {
        [Header("=== CẤU HÌNH SỐ LƯỢNG RỚT ĐỒ ===")]
        [Tooltip("Số lượng vật phẩm rơi tối thiểu khi quái chết (Mặc định = 1)")]
        public int minDropCount = 1;

        [Tooltip("Số lượng vật phẩm rơi tối đa khi quái chết (Mặc định = 2)")]
        public int maxDropCount = 2;

        [Header("=== DANH SÁCH VẬT PHẨM CẤP 1 (KHÔNG CÓ BÌNH MÁU) ===")]
        [Tooltip("Kéo các ItemData Cấp 1 vào đây (Cung_Lv1, Giáp_Lv1, Gậy_Lv1, Kiếm_Lv1)")]
        public List<ItemData> level1Items = new List<ItemData>();

        [Header("=== PREFAB TÙY CHỌN ===")]
        [Tooltip("(Tùy chọn) Prefab ItemPickup. Nếu để trống script sẽ tự tạo GameObject ItemPickup động")]
        public GameObject itemPickupPrefab;

        [Header("=== CẤU HÌNH RƠI CHÌA KHÓA (KEY) ===")]
        [Tooltip("Tỉ lệ rơi Chìa Khóa khi quái chết (0-1). 0.3 = 30% cơ hội rơi Key")]
        [Range(0f, 1f)]
        public float keyDropChance = 0.3f;

        [Tooltip("Sprite của Chìa Khóa (kéo key.png vào đây)")]
        public Sprite keySprite;

        // Cờ đánh dấu đã rớt đồ chưa (tránh rớt trùng lặp nhiều lần nếu Die() bị gọi lại)
        private bool _hasDropped = false;

        /// <summary>
        /// ====================================================================================
        /// HÀM CHÍNH: RỚT VẬT PHẨM KHI QUÁI CHẾT (Được gọi từ EnemyHealth.Die())
        /// ====================================================================================
        /// </summary>
        public void DropLoot()
        {
            // Nếu quái đã rớt đồ rồi thì không thực hiện lại
            if (_hasDropped) return;
            _hasDropped = true;

            // Kiểm tra nếu danh sách Item Cấp 1 chưa được gán trên Inspector
            if (level1Items == null || level1Items.Count == 0)
            {
                Debug.LogWarning($"[EnemyItemLoot] CẢNH BÁO: Bảng 'Level 1 Items' trên Inspector của quái {gameObject.name} đang bị trống! Hãy kéo 4 item Cấp 1 vào danh sách này.");
                return;
            }

            // 1. Tính toán ngẫu nhiên số lượng vật phẩm sẽ rớt (từ 1 đến 2 món)
            int dropAmount = Random.Range(minDropCount, maxDropCount + 1);

            // 2. Khoảng cách dồn sang 2 bên quái (Trái & Phải) để người chơi dễ nhìn thấy
            float baseSideDistance = 0.8f;
            float sideSpacing = 0.6f;

            // 3. Vòng lặp sinh ra từng vật phẩm rơi ra đất
            for (int i = 0; i < dropAmount; i++)
            {
                // Chọn ngẫu nhiên 1 vật phẩm Cấp 1 trong danh sách
                int randomIndex = Random.Range(0, level1Items.Count);
                ItemData selectedItem = level1Items[randomIndex];

                if (selectedItem != null)
                {
                    // Lần lượt phân bổ sang TRÁI (i=0) và PHẢI (i=1)
                    int side = (i % 2 == 0) ? -1 : 1;
                    int step = i / 2;

                    float xOffset = side * (baseSideDistance + step * sideSpacing) + Random.Range(-0.1f, 0.1f);
                    float yOffset = Random.Range(-0.1f, 0.1f);

                    Vector3 dropPosition = transform.position + new Vector3(xOffset, yOffset, 0f);

                    // Sinh GameObject vật phẩm rơi ra đất
                    SpawnItemPickup(selectedItem, 1, dropPosition);
                }
            }

            // 4. Sinh Chìa Khóa (Key) với tỉ lệ 30%
            SpawnKeys();

            Debug.Log($"[EnemyItemLoot] Quái {gameObject.name} đã rớt {dropAmount} vật phẩm Cấp 1 ra bản đồ!");
        }

        /// <summary>
        /// Hàm sinh GameObject ItemPickup trên Map để người chơi đi qua nhặt vào túi đồ.
        /// </summary>
        private void SpawnItemPickup(ItemData data, int qty, Vector3 position)
        {
            GameObject spawnedObj;

            if (itemPickupPrefab != null)
            {
                spawnedObj = Instantiate(itemPickupPrefab, position, Quaternion.identity);
            }
            else
            {
                // Tự động tạo GameObject Item Pickup mới trên Map nếu chưa gán Prefab
                spawnedObj = new GameObject($"Dropped_{data.itemName}");
                spawnedObj.transform.position = position;

                // Thêm SpriteRenderer hiển thị icon vật phẩm
                SpriteRenderer sr = spawnedObj.AddComponent<SpriteRenderer>();
                sr.sprite = data.icon;
                sr.sortingOrder = 10; // Đảm bảo hiển thị nổi rõ trên mặt đất

                // Thêm BoxCollider2D (Is Trigger) để phát hiện nhân vật đi qua nhặt đồ
                BoxCollider2D col = spawnedObj.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(0.8f, 0.8f);

                // Thêm script ItemPickup xử lý cộng đồ vào túi đồ (InventoryManager)
                ItemPickup pickup = spawnedObj.AddComponent<ItemPickup>();
                pickup.itemData = data;
                pickup.quantity = qty;
            }

            // Gán dữ liệu vật phẩm cho Component ItemPickup
            ItemPickup prefabPickup = spawnedObj.GetComponent<ItemPickup>();
            if (prefabPickup != null)
            {
                prefabPickup.itemData = data;
                prefabPickup.quantity = qty;
            }

            // Gán hình ảnh hiển thị của vật phẩm
            SpriteRenderer prefabSr = spawnedObj.GetComponent<SpriteRenderer>();
            if (prefabSr != null && data.icon != null)
            {
                prefabSr.sprite = data.icon;
                prefabSr.sortingOrder = 10;
            }
        }

        /// <summary>
        /// Rơi Chìa Khóa (Key) ra bản đồ khi quái bị tiêu diệt (dùng cho Skill Tree).
        /// </summary>
        private void SpawnKeys()
        {
            if (Random.value > keyDropChance) return;

            // Vị trí rơi chìa khóa (so le với item)
            float xOffset = Random.Range(-0.6f, 0.6f);
            float yOffset = Random.Range(-0.2f, 0.2f);
            Vector3 keyPos = transform.position + new Vector3(xOffset, yOffset, 0f);

            GameObject keyObj = new GameObject($"Dropped_Key_{gameObject.name}");
            keyObj.transform.position = keyPos;

            // Sprite Renderer
            SpriteRenderer sr = keyObj.AddComponent<SpriteRenderer>();
            if (keySprite != null)
            {
                sr.sprite = keySprite;
            }
            else
            {
                // Fallback load key.png
                sr.sprite = Resources.Load<Sprite>("Sprites/Nhan/key") ?? Resources.Load<Sprite>("key");
            }
            sr.sortingOrder = 11;

            // Collider
            CircleCollider2D col = keyObj.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.4f;

            // KeyPickup component
            KeyPickup keyPickup = keyObj.AddComponent<KeyPickup>();
            keyPickup.keyAmount = 1;

            Debug.Log($"[EnemyItemLoot] Quái {gameObject.name} rớt 1 Chìa Khóa (Key)!");
        }
    }
}
