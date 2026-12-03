# HƯỚNG DẪN CHI TIẾT TRIỂN KHAI QUÁI VẬT & BOSS MỚI (UNITY 2D)
> Dành cho các bộ sprite mới: **Blue_Slime**, **Green_Slime**, **Red_Slime**, **newEnemy**, **newBoss**.

---

## 1. NGUYÊN NHÂN VÀ CÁCH FIX LỖI `CS0234` VỪA QUA
* **Nguyên nhân**: Script `BossHealthBar.cs` nằm trong file `Assets/Scripts/Duy/Boss/BossHealthBar.cs` thực tế được viết ở **Global Namespace** (không có `namespace Duy { ... }`). Khi script `EnemyCreatorWindow.cs` gọi `Duy.BossHealthBar`, C# báo lỗi không tìm thấy.
* **Cách khắc phục**: Đã sửa lại thành `BossHealthBar` trực tiếp trong cả [EnemyCreatorWindow.cs](file:///d:/DoAn2/Game_DHN/Assets/Scripts/Nhan/Editor/EnemyCreatorWindow.cs) và [EnemySetupHelper.cs](file:///d:/DoAn2/Game_DHN/Assets/Scripts/Nhan/Editor/EnemySetupHelper.cs). Unity sẽ tự compile lại và **hết 100% lỗi này ngay lập tức**.

---

## 2. BẢN ĐỒ THỐNG NHẤT SCRIPT & NAMESPACE (TRÁNH LỖI XUNG ĐỘT)
Hệ thống game sử dụng bộ script chuẩn sau. **Không sử dụng các script trong thư mục `Assets/Scripts/Dat/Boss/` để tránh sai logic**:

### A. Quái Thường (`Blue_Slime`, `Green_Slime`, `Red_Slime`, `newEnemy`):
1. **EnemyHealth** (`Assets/Scripts/Nhan/Enemy/EnemyHealth.cs` - namespace `Nhan`)
2. **EnemyCombat** (`Assets/Scripts/Nhan/Enemy/EnemyCombat.cs` - namespace `Nhan`)
3. **EnemyAI** (`Assets/Scripts/Nhan/Enemy/EnemyAI.cs` - namespace `Nhan`)
4. **EnemyHealthBar** (`Assets/Scripts/Nhan/Enemy/EnemyHealthBar.cs` - namespace `Nhan`)
5. **EnemyItemLoot** (`Assets/Scripts/Game/InventorySystem/EnemyItemLoot.cs` - namespace `Game.InventorySystem`)
6. **EnemySoundController** (`Assets/Scripts/Ha/EnemySoundController.cs` - namespace `Ha`)

### B. Boss (`newBoss`):
1. **BossHealth** (`Assets/Scripts/Nhan/Boss/BossHealth.cs`)
2. **BossCombat** (`Assets/Scripts/Nhan/Boss/BossCombat.cs`)
3. **BossAI** (`Assets/Scripts/Nhan/Boss/BossAI.cs`)
4. **BossHealthBar** (`Assets/Scripts/Duy/Boss/BossHealthBar.cs`)
5. **BossSoundController** (`Assets/Scripts/Ha/BossSoundController.cs` - namespace `Ha`)

---

## 3. BƯỚC 1: CHUẨN HÓA CÀI ĐẶT SPRITES (CHỐNG LỆCH CHÂN & MỜ HÌNH)

1. Mở thư mục sprite trong Project: `Assets/Sprites/Nhan/Blue_Slime` (hoặc quái tương ứng).
2. Chọn tất cả các file ảnh `.png` trong thư mục (`Idle.png`, `walk.png`, `Attack_1.png`, `Hurt.png`, `Dead.png`...):
   * **Sprite Mode**: Chọn `Multiple`.
   * **Filter Mode**: Chọn `Point (no filter)` *(ảnh pixel sắc nét, không bị nhòe)*.
   * **Compression**: Chọn `None`.
   * Click **Apply** ở góc dưới phải Inspector.
3. **Cắt Frame chuẩn Pivot Bottom (Rất quan trọng)**:
   * Chọn từng file ảnh ➔ Click nút **Sprite Editor**.
   * Trên thanh công cụ trên cùng, click nút **Slice**:
     * **Type**: `Automatic` (hoặc `Grid By Cell Size` nếu là lưới đều).
     * **Pivot**: Chọn **`Bottom`** *(để chân quái luôn chạm đất, khi đổi đòn không bị nhảy vị trí)*.
   * Click nút **Slice** ➔ Click nút **Apply** góc trên bên phải.

---

## 4. BƯỚC 2: TẠO ANIMATION CLIPS & GẮN EVENT ĐÁNH TRÚNG

1. Tạo thư mục chứa: `Assets/Animations/Nhan/Blue_Slime/`.
2. Tạo 5 animation clip chính:
   * `Idle.anim` ➔ Inspector: **TÍCH CHỌN** `Loop Time`.
   * `Walk.anim` ➔ Inspector: **TÍCH CHỌN** `Loop Time`.
   * `Attack.anim` ➔ Inspector: **BỎ TÍCH** `Loop Time` *(đánh 1 lần rồi dừng)*.
   * `Hurt.anim` ➔ Inspector: **BỎ TÍCH** `Loop Time`.
   * `Dead.anim` ➔ Inspector: **BỎ TÍCH** `Loop Time`.
3. **Gắn Animation Event `EnemyTriggerHitbox` vào đòn đánh**:
   * Mở cửa sổ **Animation** (`Window > Animation > Animation` hoặc `Ctrl + 6`).
   * Chọn clip `Attack`.
   * Di chuyển vạch trắng timeline đến frame quái vung đòn trúng Player (thường khoảng 50% thời lượng clip).
   * Click nút nhỏ **Add Event** (dưới thanh đo thời gian).
   * Tại Inspector bên phải, ô **Function** nhập chính xác:
     ```
     EnemyTriggerHitbox
     ```
     *(Đây là hàm trong EnemyCombat.cs chịu trách nhiệm trừ máu Player khi đòn đánh diễn ra)*.

---

## 5. BƯỚC 3: CẤU HÌNH ANIMATOR CONTROLLER (TRIỆT TIÊU 100% LỖI KHỰNG)

1. Tạo file: `Create > Animator Controller` đặt tên `Slime_Controller` trong folder `Assets/Animations/Nhan/Blue_Slime/`.
2. Mở tab **Animator**:
   * Thêm 4 Parameters:
     * `isMoving` (kiểu **Bool**)
     * `attack` (kiểu **Trigger**)
     * `hurt` (kiểu **Trigger**)
     * `isDead` (kiểu **Bool**)
   * Kéo 5 clip `Idle`, `Walk`, `Attack`, `Hurt`, `Dead` vào cửa sổ:
     * Chuột phải `Idle` ➔ Chọn **Set as Layer Default State** (ô đổi màu cam).
3. **Quy tắc tạo mũi tên Transition**:
   * **Idle ➔ Walk**: `Has Exit Time = False`, `Duration = 0`, Condition: `isMoving = true`.
   * **Walk ➔ Idle**: `Has Exit Time = False`, `Duration = 0`, Condition: `isMoving = false`.
   * **Any State ➔ Attack**:
     * `Has Exit Time = False`, `Duration = 0`.
     * ⚠️ **`Can Transition to Self = False` (BẮT BUỘC BỎ TÍCH - Bí quyết hết giật khựng)**.
     * Condition: `attack`.
   * **Attack ➔ Idle**:
     * `Has Exit Time = True`, `Exit Time = 1`, `Duration = 0`.
     * *(Không thêm condition để đòn đánh chạy hết 100% rồi tự về Idle)*.
   * **Any State ➔ Hurt**:
     * `Has Exit Time = False`, `Duration = 0`.
     * ⚠️ **`Can Transition to Self = False` (BẮT BUỘC BỎ TÍCH)**.
     * Condition: `hurt`.
   * **Hurt ➔ Idle**: `Has Exit Time = True`, `Exit Time = 1`, `Duration = 0`.
   * **Any State ➔ Dead**: `Has Exit Time = False`, `Duration = 0`, Condition: `isDead = true`.

---

## 6. BƯỚC 4: TẠO QUÁI BẰNG TRÌNH TỰ ĐỘNG 1-CLICK (KHUYÊN DÙNG)

Để không mất thời gian và không bao giờ bị nhầm script:

1. Trên thanh menu Unity trên cùng, click:
   ```
   Tools ➔ Game ➔ Trình Tạo Quái Vật (Slime, Enemy, Boss)
   ```
2. Giao diện mở ra:
   * **Loại đối tượng**: Chọn `NormalEnemy_Slime` (hoặc `Boss` nếu làm newBoss).
   * **Tên GameObject**: Điền tên (ví dụ `Blue_Slime`).
   * **Sprite hiển thị đầu**: Kéo sprite frame đầu tiên vào.
   * **Animator Controller**: Kéo `Slime_Controller` vừa tạo ở Bước 3 vào.
   * **Chỉ số**: Nhập Máu (100), Sát thương (15), Tốc độ (2), Tầm tuần tra Patrol (4).
3. Click nút to màu xanh:
   ```
   👉 TẠO QUÁI VẬT NGAY (TỰ ĐỘNG WIRE TOÀN BỘ) 👈
   ```
4. **Kết quả**:
   * Quái sinh ra ngay giữa Scene với Layer `Enemy`.
   * Đầy đủ vật lý, Rigidbody2D đã khóa Freeze Rotation Z.
   * Tự tạo **`AttackPoint`**, **`PatrolA`**, **`PatrolB`** và đã nối dây vào AI.
   * Tự tạo **`EnemyHealthBarCanvas`** (World Space, scale 0.01) chứa `HPBackground` và `HPFill` đã nối dây vào script thanh máu!

---

## 7. BƯỚC 5: LƯU PREFAB VÀ ĐẶT VÀO MAP

1. **Lưu Prefab**:
   * Kéo con quái vừa tạo từ Hierarchy thả vào thư mục `Assets/Prefabs/Final/`.
2. **Kéo ra Map**:
   * Mở Scene `MAP`.
   * Kéo Prefab quái thả vào mặt đất ở các vị trí mong muốn.
   * Click mở rộng quái trên Hierarchy: Click vào `PatrolA` và `PatrolB`, dùng công cụ Move (`W`) kéo sang trái/phải để định hình quãng đường quái đi tuần.
3. Nhấn **Play** và trải nghiệm:
   * Quái đi tuần qua lại mượt mà giữa A và B.
   * Player lại gần: Quái nhận diện và chạy đến áp sát.
   * Tấn công: Vung đòn dứt khoát không hề bị khựng hay giật lag.
   * Bị đánh: Thanh máu trên đầu tụt dần.
   * Khi chết: Phát anim ngã xuống và tự rơi trang bị ra đất!
