# Map 2 — Hỏa Ngục Dung Nham
Bàn giao ngày 08/11/2026. Project: D:\DA2\Game_DHN; Unity 6000.3.2f1.

## Kết quả
Đã triển khai vào scene hiện có Assets/Map2_Volcanic/Map2_Volcanic.unity bằng Unity Editor API. Scene đang mở ở Edit Mode. Map dùng tilemap thật, một Grid, nền và trần hang nối liên tục; những khe dung nham và lối xuống hang là khoảng trống thiết kế.

| Vùng | X | Nội dung |
|---|---:|---|
| Đèo Tro Tàn | 0–50 | Spawn an toàn, checkpoint, giới thiệu vòi lửa |
| Cầu Nham Nứt | 50–110 | Nhánh cầu trên có sàn sập hồi lại; hang dung nham phía dưới, rương phụ |
| Lò Rèn Cổ | 110–185 | Ba tầng, đường hầm bí mật, hai công tắc và hai cầu tắt |
| Ống Khói Núi Lửa | 185–250 | Tuyến leo bậc cao tối đa 2 tile, platform một chiều/di động, checkpoint |
| Đền Trái Tim Núi Lửa | 250–310 | Checkpoint cuối, arena khoảng 34×14, boss có đạn, cổng ra hoàn thành |

## Scene và va chạm
Kết quả kiểm kê cuối: Ground 3.708 ô, CaveWall 4.086 ô, One-Way Platforms 256 ô, ForegroundDetails 57 ô, LavaVisual 18 ô.
Ground có CompositeCollider2D Static, layer Ground; bounds ô (-2,-16,0), size (315,59,1). Tile trần nằm trong Ground và có va chạm. One-Way Platforms dùng CompositeCollider2D và PlatformEffector2D. CaveWall/LavaVisual không có collider. Trigger lava tách riêng. Chín Skeleton có ground mask thật (64), không còn mask 0. Một boss hiện có, bốn checkpoint, hai switch, bảy geyser, ba sàn sập và hai platform di động.

Gameplay mới chuẩn tile 32×32, cell 1×1, PPU 32, Point, không mipmap/nén. Không sửa bừa importer PPU 100 cũ: sub-sprite Terrain/CaveWall thực tế PPU 32. Tái sử dụng tile/art hiện có. Lava/basalt bổ sung trong Art/Generated là placeholder deterministic tạo bằng mã; không tải art bên ngoài. License.txt của art cũ dẫn tới Craftpix; báo cáo này không xác nhận quyền phát hành thương mại.

## Gameplay và kết nối
- Lava có damage interval 1 giây; lava/rơi vực đưa về checkpoint. Không trừ HP mỗi Update.
- Geyser: cooldown 2,6 giây → warning 0,9 giây → active 1,25 giây; trigger chỉ bật khi active, pha các vòi lệch nhau.
- Sàn sập cảnh báo 0,8 giây, hồi lại sau 3 giây; respawn hủy chu trình đang chạy.
- Switch tương tác E, mở cầu và đổi màu chỉ báo. Checkpoint/switch/boss lưu riêng vào map2_infernal_state.json trong persistentDataPath, ghi tệp tạm rồi thay thế.
- Dùng CharacterManager và ba player gốc. Phím 1/2/3 gọi SwitchCharacter hiện có. CameraTargetManager/Cinemachine theo nhân vật đang chọn.
- Tái sử dụng Inventory, Equipment, SkillTree, GameManager, PlayerHUD, WinLoseUI và dữ liệu nhân vật hiện có; không sửa script logic cũ.
- Boss dùng prefab/animator hiện có, bổ sung tham chiếu fireball bị thiếu. Vào arena đóng cổng; boss chết mở cổng; tới exit mới gọi luồng hoàn thành của WinLoseUI.
- Build Settings: SANH → MAP → Map2_Volcanic. WinLoseUI.NextLevel gốc chuyển được từ MAP sang Map2.

## File thay đổi
- Scene hiện có, cùng các nhóm/art/tile hiện có trong Assets/Map2_Volcanic.
- Editor/Map2LevelBuilder.cs: dựng scene qua API, backup trước khi dựng, kiểm tra scene bẩn, chạy lại không tăng đối tượng.
- Editor/Map2EditorTests.cs: validation, kiểm tra tuyến đường, idempotence, capture, khởi động kiểm thử Play Mode.
- Scripts/: Map2Session, LavaHazard, FireGeyser, CrumblingPlatform, MagmaSwitch, Map2Checkpoint, Map2MovingPlatform, Map2BossArena, Map2Exit; Map2SmokeProbe chỉ biên dịch trong Editor.
- Art/Generated, Previews và báo cáo này.
- ProjectSettings/EditorBuildSettings.asset: thêm scene sau MAP.
- Packages/manifest.json và packages-lock.json: thêm com.unity.pipeline 0.10.0-exp.1 để kết nối Unity CLI với Editor đang mở. Không đóng/kill Editor.

Không sửa PlayerController/Combat/Health/WinLoseUI hoặc logic save gốc. MAP.unity và SANH.unity giữ nguyên SHA-256 so với snapshot trước thao tác. Giữ nguyên branch /main/NhanhCuaTao_1/NhanhTestCLI; không commit/push. Các thay đổi tồn tại trước phiên này không bị revert.

## Kiểm thử đã chạy
Editor tests PASS:
- Một Grid; sprite/tile references hợp lệ; collider và trigger đúng; các manager/player/boss reference có đủ.
- Dựng lại hai lần có số đối tượng/tile reference ổn định.
- Tuyến chính x5–307 được kiểm tra trên tilemap: khe bắt buộc tối đa 3 tile, bậc tăng tối đa 2 tile, khoảng trống đầu tối thiểu 3 tile; kiểm tra tầm nhảy theo speed 8, jumpForce 12, gravityScale 3.
- Thứ tự scene hỗ trợ NextLevel.

Play Mode thật PASS, không ghi nhận Error/Exception trong lượt kiểm thử cuối:
- Time/frame tiến; chọn lần lượt cả ba class.
- Cả ba Rigidbody dùng thông số controller gốc nhảy lên và tiếp đất.
- Damage interval, trigger lava → checkpoint, rơi vực → checkpoint.
- Warning/active/cooldown của geyser khớp trigger.
- Sàn sập và hồi lại; cả hai switch mở cầu.
- Serialize và lưu/đọc thực sự checkpoint/switch qua tệp thử riêng.
- Arena kích hoạt boss/đóng cổng; event animation phát đạn thật.
- Boss chết mở cổng; trigger exit hoàn thành.
- Load MAP và gọi WinLoseUI.NextLevel thật chuyển tới Map2.

Log gốc: C:\Users\HONGHA\AppData\Local\UnityCLI\Logs\Map2_EditorTests.log, Map2_PlayModeTests.log, Map2_FinalInventory.json.
Lượt Play Mode cuối có 33 assertion PASS. Các lượt thử trước phát hiện kiểm thử đạn lấy mẫu muộn và kiểm thử lava bị cooldown do chính test tạo ra; đã sửa cách quan sát/đợi interval, không che lỗi bằng bỏ assertion.

Giới hạn: kiểm thử nhảy dùng vận tốc Rigidbody theo thông số controller, không giả lập phím bấm. Chưa chơi thủ công liên tục toàn tuyến bằng bàn phím, chưa đánh giá cân bằng chiến đấu/độ khó cả ba class. Kiểm thử boss chết dùng TakeDamage để kiểm tra luồng mở cổng; đây không phải bằng chứng đã thắng một trận đánh bằng thao tác người chơi. Chưa tạo executable build. Hệ inventory/skill/HUD được giữ tham chiếu gốc; chưa kiểm thử mọi thao tác UI và mọi skill.

## Ảnh
Previews/00_Overview.png: 2560×768.
Previews/01_AshPass.png, 02_AncientForge.png, 03_VolcanicTemple.png: mỗi ảnh 1280×720.
Đây là ảnh Camera.Render trực tiếp từ scene sau khi dựng, không phải ảnh concept.

## An toàn dữ liệu và rollback
Backup trước khi sửa: D:\DA2\_UnityBackups\Map2_Volcanic_20261108_132241.
Builder còn tạo các snapshot Map2_Builder_* riêng. Lượt Play Mode sao lưu dữ liệu ở D:\DA2\_UnityBackups\Map2_PlayModeSaveGuard_20261108; đã phục hồi cả 10 tệp save gốc và đối chiếu hash thành công sau lượt cuối. Đã gỡ tệp save do test tạo, không đưa save cá nhân vào gói bàn giao.
Để rollback: rời Play Mode, đóng scene đang sửa không lưu, khôi phục thư mục Map2_Volcanic và meta cùng EditorBuildSettings từ backup trước sửa. Nếu muốn gỡ kết nối CLI, hoàn nguyên riêng thay đổi com.unity.pipeline trong manifest/lock; không ghi đè những sửa đổi khác của người dùng.
Gói ZIP dùng cho chính project Game_DHN, phụ thuộc các prefab/script/UI/animation vốn có ngoài Map2_Volcanic; không phải project Unity độc lập. Không copy đè Build Settings lên project khác.
