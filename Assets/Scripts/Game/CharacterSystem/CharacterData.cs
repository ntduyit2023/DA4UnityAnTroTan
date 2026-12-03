using UnityEngine;

namespace Game.CharacterSystem
{
    /// <summary>
    /// ScriptableObject chứa dữ liệu TĨNH của từng nhân vật.
    /// Tạo asset: chuột phải trong Project > Create > Game > Character Data
    /// </summary>
    [CreateAssetMenu(fileName = "NewCharacterData", menuName = "Game/Character Data")]
    public class CharacterData : ScriptableObject
    {
        [Header("Thông Tin Nhân Vật")]
        [Tooltip("ID duy nhất để nhận dạng nhân vật (không dấu, không khoảng trắng)")]
        public string characterId = "Character";

        [Tooltip("Tên hiển thị trên UI")]
        public string displayName = "Nhân Vật";

        [Tooltip("Mô tả ngắn về nhân vật")]
        [TextArea(2, 4)]
        public string description = "Mô tả nhân vật";

        [Tooltip("Icon avatar hiển thị trong panel chọn nhân vật")]
        public Sprite icon;

        public Sprite hudPortrait;

        [Header("Chỉ Số Cơ Bản")]
        [Tooltip("Cấp độ nhân vật hiển thị trên HUD")]
        public int level = 1;

        [Tooltip("Máu tối đa")]
        public int maxHealth = 100;

        [Tooltip("Năng lượng/Mana tối đa")]
        public int maxMana = 50;

        [Tooltip("Tốc độ di chuyển")]
        public float moveSpeed = 8f;

        [Tooltip("Sát thương cơ bản")]
        public int baseDamage = 20;

        [Header("Trạng Thái Mở Khóa")]
        [Tooltip("Nhân vật đã mở khóa chưa? Nếu false, không chọn được trong panel")]
        public bool isUnlocked = true;

        [Tooltip("Điều kiện mở khóa — hiển thị trên UI khi bị khóa")]
        public string unlockCondition = "";

        [Header("Skill Icons")]
        [Tooltip("Icon đánh thường A")]
        public Sprite basicAttackIcon;

        [Tooltip("Icon skill Z (Skill 1)")]
        public Sprite skill1Icon;

        [Tooltip("Icon skill X (Skill 2)")]
        public Sprite skill2Icon;
    }
}
