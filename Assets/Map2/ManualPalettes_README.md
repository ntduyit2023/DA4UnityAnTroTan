# Tile Palette chỉnh Map 2
Đã nhập toàn bộ 148 PNG từ map(2).zip; giữ nguyên pixel, PPU 32, Point, không mipmap/nén. Tile 32×32 tương ứng 1×1 world unit; vật phẩm 16×16 tương ứng 0,5×0,5; cây 32×64 là 1×2, đá rộng giữ tỷ lệ gốc.

Mở Window > 2D > Tile Palette. Chọn:
- Map2_01_Terrain: 42 tile nền, collider Grid; vẽ lên Grid/Ground.
- Map2_02_CaveWall: 16 tile vách, không collider; vẽ lên Grid/CaveWall.
- Map2_03_Objects: đồ trang trí; vẽ lên ForegroundDetails hoặc Tilemap trang trí riêng.
- Map2_04_Animated: 7 AnimatedTile đã cắt frame ngang, tốc độ 8 fps. Đây là hình ảnh lặp, chưa có logic nhặt đồ/mở rương.
- Map2_05_LargeStamps: 5 mảng nền lớn để đóng dấu cả hình.
- Map2_06_Background: nền tổng và 7 layer gốc, giữ nguyên kích thước.
- Map2_07_LavaBasalt (nếu có): tái dùng tile generated trong map hiện tại.

Palettes ở Assets/Map2_Volcanic/ManualPalettes. PNG gốc ở ManualPalette_Source. Hai atlas tổng Tileset.png và Back_TileSet.png giữ để tham chiếu; palette dùng các tile rời sẵn có, tránh trùng.

Terrain/CaveWall dùng pivot giữa, Tile Anchor (0.5,0.5,0). Đồ trang trí/Animated/LargeStamps/Background dùng pivot giữa đáy và Tile Anchor (0.5,0,0) trong palette. Khi vẽ đồ trang trí vào một Tilemap riêng, đặt Tile Anchor của Tilemap đó thành (0.5,0,0) để chân hình nằm ở đáy ô; chỉnh này áp dụng cả những ô đã có trên Tilemap đó.

Tile Palette > Active Tilemap chọn lớp muốn vẽ, chọn Brush (B), chọn tile trong palette và vẽ Scene view. Xóa bằng Eraser (D). Tile Palette mặc định khóa để tránh sửa nhầm chính bảng mẫu; bật Edit Palette chỉ khi muốn sắp xếp bảng mẫu.

Chỉ PNG, tile assets, palette prefab và công cụ palette mới được thêm. Không lưu/ghi đè scene đang có chỉnh sửa chưa lưu. Không chạy lại Map2LevelBuilder sau khi chỉnh map bằng tay nếu muốn giữ bố cục thủ công, vì builder dựng lại phần map tự sinh.
