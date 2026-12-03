namespace Game.InventorySystem
{
    /// <summary>
    /// Đại diện cho 1 ô chứa item trong túi đồ.
    /// Bao gồm loại item (ItemData) và số lượng hiện tại.
    /// </summary>
    [System.Serializable]
    public class ItemStack
    {
        public ItemData data;
        public int quantity;

        public ItemStack(ItemData data, int quantity = 1)
        {
            this.data = data;
            this.quantity = quantity;
        }

        /// <summary>Ô này có trống không?</summary>
        public bool IsEmpty => data == null || quantity <= 0;

        /// <summary>Còn chỗ để xếp thêm không?</summary>
        public bool CanAddMore => data != null && data.isStackable && quantity < data.maxStackSize;

        /// <summary>Số lượng tối đa có thể thêm vào ô này.</summary>
        public int SpaceRemaining => data != null && data.isStackable ? data.maxStackSize - quantity : 0;

        /// <summary>Xóa trắng ô này.</summary>
        public void Clear()
        {
            data = null;
            quantity = 0;
        }
    }
}
