using UnityEngine;
using Game.InventorySystem;

namespace Nhan
{

public class ItemPickup : MonoBehaviour
{
    [Header("Thiết lập vật phẩm")]
    [Tooltip("Kéo ItemData ScriptableObject vào đây")]
    public ItemData itemData;

    [Tooltip("Số lượng item nhặt được")]
    public int quantity = 1;

    public enum LegacyItemType { Damage, Armor, Health }

    [Header("Fallback (nếu không có ItemData)")]
    public LegacyItemType legacyType;
    public int legacyAmount = 10;

    private void Start()
    {
        string path = Game.SaveSystem.GameSaveManager.GetHierarchyPath(transform);
        if (Game.SaveSystem.GameSaveManager.IsGroundItemPickedUp(path))
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            // Phát âm thanh nhặt đồ ngay lập tức
            PlayPickupSound(collision.gameObject);

            if (itemData != null)
            {
                // === HỆ THỐNG MỚI: Thêm vào InventoryManager ===
                if (InventoryManager.Instance != null)
                {
                    int leftover = InventoryManager.Instance.AddItem(itemData, quantity);
                    if (leftover > 0)
                    {
                        Debug.LogWarning($"[ItemPickup] Túi đồ đầy! Không thể nhặt {leftover}x {itemData.itemName}.");
                        return; // Không phá hủy nếu không nhặt được hết
                    }
                    Debug.Log($"[ItemPickup] Nhặt được {quantity}x {itemData.itemName}");
                }
            }
            else
            {
                // === FALLBACK: Hệ thống cũ — áp dụng trực tiếp ===
                ApplyLegacyEffect(collision.gameObject);
            }

            // Ghi nhận vật phẩm ngoài đường đã nhặt vào Save System
            Game.SaveSystem.GameSaveManager.RegisterPickedUpGroundItem(Game.SaveSystem.GameSaveManager.GetHierarchyPath(transform));

            Destroy(gameObject);
        }
    }

    private void PlayPickupSound(GameObject player)
    {
        if (Ha.AudioManager.Instance == null) return;

        PlayerCombat combat = player.GetComponent<PlayerCombat>();
        PlayerCombat.CharacterType charType = PlayerCombat.CharacterType.Swordsman;
        if (combat != null)
        {
            charType = combat.GetEffectiveCharacterType();
        }
        else
        {
            string pName = player.name.ToLower();
            if (pName.Contains("enchant") || pName.Contains("phap")) charType = PlayerCombat.CharacterType.Enchantress;
            else if (pName.Contains("arch") || pName.Contains("cung")) charType = PlayerCombat.CharacterType.Archer;
        }

        // 1. Dựa vào ItemData
        if (itemData != null)
        {
            switch (itemData.itemType)
            {
                case ItemType.Weapon:
                    Ha.AudioManager.Instance.PlayPickupSword(charType);
                    return;

                case ItemType.Armor:
                case ItemType.Helmet:
                case ItemType.Boots:
                case ItemType.Accessory:
                    Ha.AudioManager.Instance.PlayPickupArmor(charType);
                    return;

                case ItemType.Consumable:
                    Ha.AudioManager.Instance.PlayPickupHealth(charType);
                    return;
            }

            string nameLower = (itemData.itemName + " " + itemData.itemId + " " + gameObject.name).ToLower();
            if (nameLower.Contains("cung") || nameLower.Contains("kiem") || nameLower.Contains("gay") ||
                nameLower.Contains("bow") || nameLower.Contains("sword") || nameLower.Contains("staff") || nameLower.Contains("wand"))
            {
                Ha.AudioManager.Instance.PlayPickupSword(charType);
                return;
            }
            if (nameLower.Contains("giap") || nameLower.Contains("mu") || nameLower.Contains("non") || nameLower.Contains("giay") || nameLower.Contains("armor"))
            {
                Ha.AudioManager.Instance.PlayPickupArmor(charType);
                return;
            }
            if (nameLower.Contains("mau") || nameLower.Contains("potion") || nameLower.Contains("health") || nameLower.Contains("heal"))
            {
                Ha.AudioManager.Instance.PlayPickupHealth(charType);
                return;
            }
        }

        // 2. Dựa vào Legacy Type
        switch (legacyType)
        {
            case LegacyItemType.Damage:
                Ha.AudioManager.Instance.PlayPickupSword(charType);
                break;
            case LegacyItemType.Armor:
                Ha.AudioManager.Instance.PlayPickupArmor(charType);
                break;
            case LegacyItemType.Health:
                Ha.AudioManager.Instance.PlayPickupHealth(charType);
                break;
        }
    }

    void ApplyLegacyEffect(GameObject player)
    {
        switch (legacyType)
        {
            case LegacyItemType.Damage:
                PlayerCombat combat = player.GetComponent<PlayerCombat>();
                if (combat != null) combat.AddAttackDamage(legacyAmount);
                break;

            case LegacyItemType.Armor:
                PlayerHealth healthArmor = player.GetComponent<PlayerHealth>();
                if (healthArmor != null) healthArmor.AddArmor(legacyAmount);
                break;

            case LegacyItemType.Health:
                PlayerHealth health = player.GetComponent<PlayerHealth>();
                if (health != null) health.Heal(legacyAmount);
                break;
        }
    }
}

} // end namespace Nhan