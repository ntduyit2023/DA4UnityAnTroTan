# Hiệu ứng kỹ năng MapStyle

Đã dùng 7 sprite sheet mới, mỗi sheet 8 frame, PPU32.

- Archer: NormalArrow → Arrow_Normal_8F; PoisonArrow → Arrow_Skill1_Poison_8F; MagicArrow → Arrow_Skill2_Lightning_8F.
- Swordsman: Special1_FX → Skill1_FireSlash; chiêu 2 có SpriteRenderer con Skill2_IceWave_Visual chạy theo clip ra chiêu. Prefab Special2_FX cũng đã có bộ IceWave mới.
- Enchantress: chiêu 1 có SpriteRenderer con Skill1_Firefall_Visual; MagicOrb dùng PoisonZone_Visual và bộ Skill2_PoisonZone.

Các hình con chỉ có Transform/SpriteRenderer, không có script hoặc collider gây sát thương. Clip đứng/chạy/nhảy/hurt/dead reset hiệu ứng về sprite null; clip ra chiêu phát 8 frame rồi ẩn. Toàn bộ sự kiện/thời lượng hoạt ảnh nhân vật được giữ, sai số số thực dưới 0,00001 giây.

Cơ chế gameplay cũ được giữ nguyên: MagicOrb của pháp sư vẫn di chuyển và va chạm như đạn phép trước đây; hình vùng độc được gắn vào chính projectile đó. Thay hình này không bổ sung cơ chế vùng độc đứng yên hoặc sát thương theo thời gian. Nguyên tố/debuff vẫn do hệ SkillTree/StatusEffect hiện có xử lý.

Đã kiểm tra 8 frame hiển thị trên 6 prefab hiệu ứng/projectile, hiệu ứng gắn vào clip và việc reset khi đổi hành động. Đây là kiểm tra lấy mẫu animation trong Editor, chưa phải lượt chơi bàn phím xuyên suốt.

Tất cả 157 script và tệp scene giữ nguyên hash trước/sau; các block serialized của script gameplay, Rigidbody2D và Collider2D trên prefab giữ nguyên. Scene đang có chỉnh sửa chưa lưu vẫn được giữ.

Bản sao lưu ở D:\DA2\_UnityBackups\Skills_VisualSwap_20261108_152223. Kết quả lấy mẫu ở Validation.txt trong thư mục này.
