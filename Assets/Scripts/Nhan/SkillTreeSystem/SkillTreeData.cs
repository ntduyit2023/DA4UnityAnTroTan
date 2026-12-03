using System;
using UnityEngine;

namespace Nhan
{
    public enum ElementType
    {
        None,
        Ice,
        Fire,
        Lightning,
        Poison
    }

    public enum BranchType
    {
        Elemental,
        Combat,
        Survival
    }

    public enum SkillNodeId
    {
        // ─── NHÁNH NGUYÊN TỐ: BĂNG (ICE) ───
        Ice_T1,
        Ice_T2,
        Ice_T3,
        Ice_Ult,

        // ─── NHÁNH NGUYÊN TỐ: LỬA (FIRE) ───
        Fire_T1,
        Fire_T2,
        Fire_T3,
        Fire_Ult,

        // ─── NHÁNH NGUYÊN TỐ: SẤM (LIGHTNING) ───
        Light_T1,
        Light_T2,
        Light_T3,
        Light_Ult,

        // ─── NHÁNH NGUYÊN TỐ: ĐỘC (POISON) ───
        Poison_T1,
        Poison_T2,
        Poison_T3,
        Poison_Ult,

        // ─── NHÁNH CHIẾN ĐẤU (COMBAT - 8 NODES) ───
        Combat_Dmg1,
        Combat_Crit,
        Combat_Pierce,
        Combat_Aim,
        Combat_AtkSpeed,
        Combat_Lifesteal,
        Combat_Bloodlust,
        Combat_Ult,

        // ─── NHÁNH SINH TỒN (SURVIVAL - 8 NODES) ───
        Surv_HP1,
        Surv_Regen,
        Surv_Dodge,
        Surv_Armor,
        Surv_MoveSpeed,
        Surv_Resist,
        Surv_Shield,
        Surv_Ult,

        // ─── TƯƠNG THÍCH NGƯỢC SAVE CŨ (OBSOLETE) ───
        Mau1, Mau2, HoiPhuc1, HoiPhuc2, BatKhuat,
        Dame1, Dame2, DameSkill1, DameSkill2, CuongNo,
        TocChay1, TocChay2, TocDanh1, TocDanh2, ThanToc
    }

    public enum BonusType
    {
        MaxHP,
        HPRegenPerSec,
        DamagePercent,
        SkillDamagePercent,
        MoveSpeedPercent,
        AttackSpeedPercent,
        CritChancePercent,
        ArmorPiercePercent,
        LifestealPercent,
        DamageReductionPercent,
        DodgeChancePercent,
        AttackRangePercent
    }

    [System.Serializable]
    public struct BonusEntry
    {
        public BonusType type;
        public float value;

        public BonusEntry(BonusType type, float value)
        {
            this.type = type;
            this.value = value;
        }
    }

    [System.Serializable]
    public struct SkillNodeDef
    {
        public SkillNodeId id;
        public string displayName;
        public string skillTypeName;
        public string description;
        public int keyCost;
        public SkillNodeId[] prerequisites;
        public BonusEntry[] bonuses;
        public bool isUltimate;
        public ElementType element;
        public BranchType branch;
    }

    public static class SkillTreeDatabase
    {
        public static ElementType GetNodeElement(SkillNodeId id)
        {
            if (id >= SkillNodeId.Ice_T1 && id <= SkillNodeId.Ice_Ult) return ElementType.Ice;
            if (id >= SkillNodeId.Fire_T1 && id <= SkillNodeId.Fire_Ult) return ElementType.Fire;
            if (id >= SkillNodeId.Light_T1 && id <= SkillNodeId.Light_Ult) return ElementType.Lightning;
            if (id >= SkillNodeId.Poison_T1 && id <= SkillNodeId.Poison_Ult) return ElementType.Poison;
            return ElementType.None;
        }

        public static BranchType GetNodeBranch(SkillNodeId id)
        {
            if (id >= SkillNodeId.Ice_T1 && id <= SkillNodeId.Poison_Ult) return BranchType.Elemental;
            if (id >= SkillNodeId.Combat_Dmg1 && id <= SkillNodeId.Combat_Ult) return BranchType.Combat;
            return BranchType.Survival;
        }

        public static SkillNodeDef[] GetAllNodes()
        {
            return new SkillNodeDef[]
            {
                // ====================================================================
                // 1. NHANH NGUYEN TO — HE BANG (ICE)
                // ====================================================================
                new SkillNodeDef {
                    id = SkillNodeId.Ice_T1,
                    displayName = "Khai Mở Băng",
                    skillTypeName = "Hệ Băng - Cấp 1",
                    description = "Khai mở sức mạnh hệ Băng: Đòn đánh mang hàn khí làm chậm quái, tăng +5% sát thương đòn đánh.",
                    keyCost = 1,
                    prerequisites = new SkillNodeId[] { },
                    bonuses = new BonusEntry[] { new BonusEntry(BonusType.DamagePercent, 0.05f) },
                    isUltimate = false,
                    element = ElementType.Ice,
                    branch = BranchType.Elemental
                },
                new SkillNodeDef {
                    id = SkillNodeId.Ice_T2,
                    displayName = "Làm Chậm",
                    skillTypeName = "Hệ Băng - Cấp 2",
                    description = "Hàn khí ngưng tụ: Tăng +10% sát thương đòn đánh, +5% sát thương kỹ năng và cường hóa thời gian làm chậm mục tiêu.",
                    keyCost = 2,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Ice_T1 },
                    bonuses = new BonusEntry[] {
                        new BonusEntry(BonusType.DamagePercent, 0.10f),
                        new BonusEntry(BonusType.SkillDamagePercent, 0.05f)
                    },
                    isUltimate = false,
                    element = ElementType.Ice,
                    branch = BranchType.Elemental
                },
                new SkillNodeDef {
                    id = SkillNodeId.Ice_T3,
                    displayName = "Băng Nổ",
                    skillTypeName = "Hệ Băng - Cấp 3",
                    description = "Băng giá nứt vỡ: Tăng +15% sát thương đòn đánh, +15% sát thương kỹ năng. Mục tiêu dính hàn băng nhận thêm sát thương khuếch đại.",
                    keyCost = 4,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Ice_T2 },
                    bonuses = new BonusEntry[] {
                        new BonusEntry(BonusType.DamagePercent, 0.15f),
                        new BonusEntry(BonusType.SkillDamagePercent, 0.15f)
                    },
                    isUltimate = false,
                    element = ElementType.Ice,
                    branch = BranchType.Elemental
                },
                new SkillNodeDef {
                    id = SkillNodeId.Ice_Ult,
                    displayName = "Băng Vĩnh Cửu",
                    skillTypeName = "Hệ Băng - Cấp 4 (Cực Hạn)",
                    description = "Đạt cực hạn Băng: Tăng +25% sát thương đòn đánh, +30% sát thương kỹ năng, đòn đánh và kỹ năng làm chậm quái tối đa.",
                    keyCost = 6,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Ice_T3 },
                    bonuses = new BonusEntry[] {
                        new BonusEntry(BonusType.DamagePercent, 0.25f),
                        new BonusEntry(BonusType.SkillDamagePercent, 0.30f)
                    },
                    isUltimate = false,
                    element = ElementType.Ice,
                    branch = BranchType.Elemental
                },

                // ====================================================================
                // 2. NHANH NGUYEN TO — HE LUA (FIRE)
                // ====================================================================
                new SkillNodeDef {
                    id = SkillNodeId.Fire_T1,
                    displayName = "Khai Mở Lửa",
                    skillTypeName = "Hệ Lửa - Cấp 1",
                    description = "Khai mở sức mạnh hệ Lửa: Đòn đánh kích hoạt ngọn lửa thiêu đốt (DoT) lên quái, tăng +5% sát thương đòn đánh.",
                    keyCost = 1,
                    prerequisites = new SkillNodeId[] { },
                    bonuses = new BonusEntry[] { new BonusEntry(BonusType.DamagePercent, 0.05f) },
                    isUltimate = false,
                    element = ElementType.Fire,
                    branch = BranchType.Elemental
                },
                new SkillNodeDef {
                    id = SkillNodeId.Fire_T2,
                    displayName = "Thiêu Đốt",
                    skillTypeName = "Hệ Lửa - Cấp 2",
                    description = "Ngọn lửa rực cháy: Tăng +10% sát thương đòn đánh, +5% sát thương kỹ năng và gia tăng sát thương thiêu đốt theo thời gian.",
                    keyCost = 2,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Fire_T1 },
                    bonuses = new BonusEntry[] {
                        new BonusEntry(BonusType.DamagePercent, 0.10f),
                        new BonusEntry(BonusType.SkillDamagePercent, 0.05f)
                    },
                    isUltimate = false,
                    element = ElementType.Fire,
                    branch = BranchType.Elemental
                },
                new SkillNodeDef {
                    id = SkillNodeId.Fire_T3,
                    displayName = "Bão Lửa",
                    skillTypeName = "Hệ Lửa - Cấp 3",
                    description = "Bão lửa bùng phát: Tăng +15% sát thương đòn đánh, +15% sát thương kỹ năng, khuếch đại bộc phá diện rộng.",
                    keyCost = 4,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Fire_T2 },
                    bonuses = new BonusEntry[] {
                        new BonusEntry(BonusType.DamagePercent, 0.15f),
                        new BonusEntry(BonusType.SkillDamagePercent, 0.15f)
                    },
                    isUltimate = false,
                    element = ElementType.Fire,
                    branch = BranchType.Elemental
                },
                new SkillNodeDef {
                    id = SkillNodeId.Fire_Ult,
                    displayName = "Hỏa Bộc Phá",
                    skillTypeName = "Hệ Lửa - Cấp 4 (Cực Hạn)",
                    description = "Đạt cực hạn Lửa: Tăng +25% sát thương đòn đánh, +30% sát thương kỹ năng, thiêu rụi mọi kẻ địch trong biển lửa.",
                    keyCost = 6,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Fire_T3 },
                    bonuses = new BonusEntry[] {
                        new BonusEntry(BonusType.DamagePercent, 0.25f),
                        new BonusEntry(BonusType.SkillDamagePercent, 0.30f)
                    },
                    isUltimate = false,
                    element = ElementType.Fire,
                    branch = BranchType.Elemental
                },

                // ====================================================================
                // 3. NHANH NGUYEN TO — HE SAM (LIGHTNING)
                // ====================================================================
                new SkillNodeDef {
                    id = SkillNodeId.Light_T1,
                    displayName = "Khai Mở Sét",
                    skillTypeName = "Hệ Sấm - Cấp 1",
                    description = "Khai mở sức mạnh hệ Sấm: Đòn đánh phóng tia điện giật lan sang quái lân cận, tăng +5% tốc độ đánh.",
                    keyCost = 1,
                    prerequisites = new SkillNodeId[] { },
                    bonuses = new BonusEntry[] { new BonusEntry(BonusType.AttackSpeedPercent, 0.05f) },
                    isUltimate = false,
                    element = ElementType.Lightning,
                    branch = BranchType.Elemental
                },
                new SkillNodeDef {
                    id = SkillNodeId.Light_T2,
                    displayName = "Quá Tải",
                    skillTypeName = "Hệ Sấm - Cấp 2",
                    description = "Dòng điện quá tải: Tăng +10% tốc độ đánh, +8% sát thương toàn bộ đòn đánh và giảm độ trễ xuất chiêu.",
                    keyCost = 2,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Light_T1 },
                    bonuses = new BonusEntry[] {
                        new BonusEntry(BonusType.AttackSpeedPercent, 0.10f),
                        new BonusEntry(BonusType.DamagePercent, 0.08f)
                    },
                    isUltimate = false,
                    element = ElementType.Lightning,
                    branch = BranchType.Elemental
                },
                new SkillNodeDef {
                    id = SkillNodeId.Light_T3,
                    displayName = "Bão Sét",
                    skillTypeName = "Hệ Sấm - Cấp 3",
                    description = "Cuồng lôi bão táp: Tăng +15% tốc độ đánh, +12% sát thương đòn đánh, tần suất giật sét dồn dập.",
                    keyCost = 4,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Light_T2 },
                    bonuses = new BonusEntry[] {
                        new BonusEntry(BonusType.AttackSpeedPercent, 0.15f),
                        new BonusEntry(BonusType.DamagePercent, 0.12f)
                    },
                    isUltimate = false,
                    element = ElementType.Lightning,
                    branch = BranchType.Elemental
                },
                new SkillNodeDef {
                    id = SkillNodeId.Light_Ult,
                    displayName = "Thiên Lôi",
                    skillTypeName = "Hệ Sấm - Cấp 4 (Cực Hạn)",
                    description = "Đạt cực hạn Sấm: Tăng +20% tốc độ đánh thần tốc, +30% sát thương kỹ năng, sấm sét giáng đòn hủy diệt liên hoàn.",
                    keyCost = 6,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Light_T3 },
                    bonuses = new BonusEntry[] {
                        new BonusEntry(BonusType.AttackSpeedPercent, 0.20f),
                        new BonusEntry(BonusType.SkillDamagePercent, 0.30f)
                    },
                    isUltimate = false,
                    element = ElementType.Lightning,
                    branch = BranchType.Elemental
                },

                // ====================================================================
                // 4. NHANH NGUYEN TO — HE DOC (POISON)
                // ====================================================================
                new SkillNodeDef {
                    id = SkillNodeId.Poison_T1,
                    displayName = "Khai Mở Độc",
                    skillTypeName = "Hệ Độc - Cấp 1",
                    description = "Khai mở sức mạnh hệ Độc: Đòn đánh tẩm độc ăn mòn rút máu liên tục, bỏ qua 8% giáp phòng ngự của quái.",
                    keyCost = 1,
                    prerequisites = new SkillNodeId[] { },
                    bonuses = new BonusEntry[] { new BonusEntry(BonusType.ArmorPiercePercent, 0.08f) },
                    isUltimate = false,
                    element = ElementType.Poison,
                    branch = BranchType.Elemental
                },
                new SkillNodeDef {
                    id = SkillNodeId.Poison_T2,
                    displayName = "Ăn Mòn",
                    skillTypeName = "Hệ Độc - Cấp 2",
                    description = "Độc tố thẩm thấu: Bỏ qua 12% giáp mục tiêu, tăng +8% sát thương đòn đánh và gia tăng thời gian độc tính.",
                    keyCost = 2,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Poison_T1 },
                    bonuses = new BonusEntry[] {
                        new BonusEntry(BonusType.ArmorPiercePercent, 0.12f),
                        new BonusEntry(BonusType.DamagePercent, 0.08f)
                    },
                    isUltimate = false,
                    element = ElementType.Poison,
                    branch = BranchType.Elemental
                },
                new SkillNodeDef {
                    id = SkillNodeId.Poison_T3,
                    displayName = "Sương Độc",
                    skillTypeName = "Hệ Độc - Cấp 3",
                    description = "Sương độc tử vong: Bỏ qua 15% giáp mục tiêu, tăng +12% sát thương đòn đánh, ăn mòn lớp phòng thủ kẻ địch.",
                    keyCost = 4,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Poison_T2 },
                    bonuses = new BonusEntry[] {
                        new BonusEntry(BonusType.ArmorPiercePercent, 0.15f),
                        new BonusEntry(BonusType.DamagePercent, 0.12f)
                    },
                    isUltimate = false,
                    element = ElementType.Poison,
                    branch = BranchType.Elemental
                },
                new SkillNodeDef {
                    id = SkillNodeId.Poison_Ult,
                    displayName = "Vạn Độc",
                    skillTypeName = "Hệ Độc - Cấp 4 (Cực Hạn)",
                    description = "Đạt cực hạn Độc: Bỏ qua 20% giáp mọi quái vật và trùm, tăng +30% sát thương kỹ năng, độc tố cực độc phân hủy phòng ngự.",
                    keyCost = 6,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Poison_T3 },
                    bonuses = new BonusEntry[] {
                        new BonusEntry(BonusType.ArmorPiercePercent, 0.20f),
                        new BonusEntry(BonusType.SkillDamagePercent, 0.30f)
                    },
                    isUltimate = false,
                    element = ElementType.Poison,
                    branch = BranchType.Elemental
                },

                // ====================================================================
                // 5. NHANH CHIEN DAU (COMBAT - 8 NODES)
                // ====================================================================
                new SkillNodeDef {
                    id = SkillNodeId.Combat_Dmg1,
                    displayName = "Sát Thương",
                    skillTypeName = "Chiến Đấu - Bậc 1",
                    description = "Tăng +8% sát thương toàn bộ đòn đánh của nhân vật.",
                    keyCost = 1,
                    prerequisites = new SkillNodeId[] { },
                    bonuses = new BonusEntry[] { new BonusEntry(BonusType.DamagePercent, 0.08f) },
                    isUltimate = false,
                    element = ElementType.None,
                    branch = BranchType.Combat
                },
                new SkillNodeDef {
                    id = SkillNodeId.Combat_Crit,
                    displayName = "Chí Mạng",
                    skillTypeName = "Chiến Đấu - Bậc 2",
                    description = "Tăng +6% tỷ lệ bạo kích và sát thương bạo kích.",
                    keyCost = 2,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Combat_Dmg1 },
                    bonuses = new BonusEntry[] { new BonusEntry(BonusType.CritChancePercent, 0.06f) },
                    isUltimate = false,
                    element = ElementType.None,
                    branch = BranchType.Combat
                },
                new SkillNodeDef {
                    id = SkillNodeId.Combat_Pierce,
                    displayName = "Xuyên Giáp",
                    skillTypeName = "Chiến Đấu - Bậc 3",
                    description = "Đòn đánh bỏ qua 18% giáp phòng ngự của quái vật và trùm.",
                    keyCost = 2,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Combat_Crit },
                    bonuses = new BonusEntry[] { new BonusEntry(BonusType.ArmorPiercePercent, 0.18f) },
                    isUltimate = false,
                    element = ElementType.None,
                    branch = BranchType.Combat
                },
                new SkillNodeDef {
                    id = SkillNodeId.Combat_Aim,
                    displayName = "Tầm Ngắm",
                    skillTypeName = "Chiến Đấu - Bậc 4",
                    description = "Tăng 15% tầm đánh/tầm bay chiêu thức và tăng 10% sát thương.",
                    keyCost = 3,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Combat_Pierce },
                    bonuses = new BonusEntry[] {
                        new BonusEntry(BonusType.AttackRangePercent, 0.15f),
                        new BonusEntry(BonusType.DamagePercent, 0.10f)
                    },
                    isUltimate = false,
                    element = ElementType.None,
                    branch = BranchType.Combat
                },
                new SkillNodeDef {
                    id = SkillNodeId.Combat_AtkSpeed,
                    displayName = "Tốc Đánh",
                    skillTypeName = "Chiến Đấu - Bậc 5",
                    description = "Tăng 20% tốc độ đánh, giảm thời gian hồi chiêu giữa các đòn đánh.",
                    keyCost = 3,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Combat_Aim },
                    bonuses = new BonusEntry[] { new BonusEntry(BonusType.AttackSpeedPercent, 0.20f) },
                    isUltimate = false,
                    element = ElementType.None,
                    branch = BranchType.Combat
                },
                new SkillNodeDef {
                    id = SkillNodeId.Combat_Lifesteal,
                    displayName = "Hút Máu",
                    skillTypeName = "Chiến Đấu - Bậc 6",
                    description = "Hồi phục 3.5% lượng sát thương gây ra thành máu cho nhân vật.",
                    keyCost = 4,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Combat_AtkSpeed },
                    bonuses = new BonusEntry[] { new BonusEntry(BonusType.LifestealPercent, 0.035f) },
                    isUltimate = false,
                    element = ElementType.None,
                    branch = BranchType.Combat
                },
                new SkillNodeDef {
                    id = SkillNodeId.Combat_Bloodlust,
                    displayName = "Uy Lực",
                    skillTypeName = "Chiến Đấu - Bậc 7",
                    description = "Tăng mạnh sĩ khí chiến đấu: +15% sát thương đòn đánh.",
                    keyCost = 4,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Combat_Lifesteal },
                    bonuses = new BonusEntry[] { new BonusEntry(BonusType.DamagePercent, 0.15f) },
                    isUltimate = false,
                    element = ElementType.None,
                    branch = BranchType.Combat
                },
                new SkillNodeDef {
                    id = SkillNodeId.Combat_Ult,
                    displayName = "Cuồng Bạo",
                    skillTypeName = "Chiến Đấu - TỐI THƯỢNG",
                    description = "Khi máu ≤ 15%: Bùng nổ trạng thái Cuồng Bạo trong 8 giây: Tăng +40% tốc đánh, +40% sát thương, +10% hút máu (Hồi chiêu: 45s).",
                    keyCost = 10,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Combat_Bloodlust },
                    bonuses = new BonusEntry[] {
                        new BonusEntry(BonusType.AttackSpeedPercent, 0.10f),
                        new BonusEntry(BonusType.DamagePercent, 0.10f)
                    },
                    isUltimate = true,
                    element = ElementType.None,
                    branch = BranchType.Combat
                },

                // ====================================================================
                // 6. NHANH SINH TON (SURVIVAL - 8 NODES)
                // ====================================================================
                new SkillNodeDef {
                    id = SkillNodeId.Surv_HP1,
                    displayName = "Sinh Lực",
                    skillTypeName = "Sinh Tồn - Bậc 1",
                    description = "Tăng +120 Máu tối đa cho nhân vật.",
                    keyCost = 1,
                    prerequisites = new SkillNodeId[] { },
                    bonuses = new BonusEntry[] { new BonusEntry(BonusType.MaxHP, 120f) },
                    isUltimate = false,
                    element = ElementType.None,
                    branch = BranchType.Survival
                },
                new SkillNodeDef {
                    id = SkillNodeId.Surv_Regen,
                    displayName = "Hồi Máu",
                    skillTypeName = "Sinh Tồn - Bậc 2",
                    description = "Hồi phục 6 máu mỗi giây liên tục cho nhân vật.",
                    keyCost = 2,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Surv_HP1 },
                    bonuses = new BonusEntry[] { new BonusEntry(BonusType.HPRegenPerSec, 6f) },
                    isUltimate = false,
                    element = ElementType.None,
                    branch = BranchType.Survival
                },
                new SkillNodeDef {
                    id = SkillNodeId.Surv_Dodge,
                    displayName = "Né Tránh",
                    skillTypeName = "Sinh Tồn - Bậc 3",
                    description = "Tăng 12% tỷ lệ né tránh hoàn toàn sát thương từ đòn đánh quái.",
                    keyCost = 2,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Surv_Regen },
                    bonuses = new BonusEntry[] { new BonusEntry(BonusType.DodgeChancePercent, 0.12f) },
                    isUltimate = false,
                    element = ElementType.None,
                    branch = BranchType.Survival
                },
                new SkillNodeDef {
                    id = SkillNodeId.Surv_Armor,
                    displayName = "Kiên Cố",
                    skillTypeName = "Sinh Tồn - Bậc 4",
                    description = "Giảm 18% toàn bộ sát thương nhận vào từ quái vật và trùm.",
                    keyCost = 3,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Surv_Dodge },
                    bonuses = new BonusEntry[] { new BonusEntry(BonusType.DamageReductionPercent, 0.18f) },
                    isUltimate = false,
                    element = ElementType.None,
                    branch = BranchType.Survival
                },
                new SkillNodeDef {
                    id = SkillNodeId.Surv_MoveSpeed,
                    displayName = "Tốc Hành",
                    skillTypeName = "Sinh Tồn - Bậc 5",
                    description = "Tăng 18% tốc độ di chuyển cơ bản trên mọi địa hình.",
                    keyCost = 3,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Surv_Armor },
                    bonuses = new BonusEntry[] { new BonusEntry(BonusType.MoveSpeedPercent, 0.18f) },
                    isUltimate = false,
                    element = ElementType.None,
                    branch = BranchType.Survival
                },
                new SkillNodeDef {
                    id = SkillNodeId.Surv_Resist,
                    displayName = "Thể Lực",
                    skillTypeName = "Sinh Tồn - Bậc 6",
                    description = "Tăng cường thể chất kháng thể: +150 Máu tối đa.",
                    keyCost = 4,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Surv_MoveSpeed },
                    bonuses = new BonusEntry[] { new BonusEntry(BonusType.MaxHP, 150f) },
                    isUltimate = false,
                    element = ElementType.None,
                    branch = BranchType.Survival
                },
                new SkillNodeDef {
                    id = SkillNodeId.Surv_Shield,
                    displayName = "Hộ Thuẫn",
                    skillTypeName = "Sinh Tồn - Bậc 7",
                    description = "Tạo kết giới giảm thêm 15% sát thương nhận vào.",
                    keyCost = 4,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Surv_Resist },
                    bonuses = new BonusEntry[] { new BonusEntry(BonusType.DamageReductionPercent, 0.15f) },
                    isUltimate = false,
                    element = ElementType.None,
                    branch = BranchType.Survival
                },
                new SkillNodeDef {
                    id = SkillNodeId.Surv_Ult,
                    displayName = "Bất Tử",
                    skillTypeName = "Sinh Tồn - TỐI THƯỢNG",
                    description = "Khi máu ≤ 15%: Kích hoạt Bất Tử trong 3.5 giây (miễn nhiễm mọi sát thương), hồi ngay 30% Máu tối đa và tăng +30% tốc chạy (Hồi chiêu: 90s).",
                    keyCost = 10,
                    prerequisites = new SkillNodeId[] { SkillNodeId.Surv_Shield },
                    bonuses = new BonusEntry[] {
                        new BonusEntry(BonusType.MaxHP, 100f),
                        new BonusEntry(BonusType.HPRegenPerSec, 5f)
                    },
                    isUltimate = true,
                    element = ElementType.None,
                    branch = BranchType.Survival
                }
            };
        }
    }
}
