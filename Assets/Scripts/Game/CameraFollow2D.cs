using UnityEngine;

namespace Game
{
    /// <summary>
    /// ═══════════════════════════════════════════════════════════════════════
    /// CAMERA FOLLOW 2D - CAMERA ĐI THEO NHÂN VẬT MƯỢT MÀ
    /// ═══════════════════════════════════════════════════════════════════════
    /// Gắn script này trực tiếp vào GameObject 'Camera' trong Scene.
    /// 
    /// Tính năng:
    /// 1. Tự động tìm nhân vật (Archer / Player) nếu chưa kéo thả target.
    /// 2. Di chuyển mượt mà với Vector3.SmoothDamp trong LateUpdate (chống giật hình).
    /// 3. Cho phép chỉnh offset (độ cao góc nhìn) và smoothTime trong Inspector.
    /// 4. Hỗ trợ tùy chọn giới hạn biên (Bounds) để không nhìn ra ngoài map.
    /// ═══════════════════════════════════════════════════════════════════════
    /// </summary>
    public class CameraFollow2D : MonoBehaviour
    {
        [Header("=== MỤC TIÊU THEO DÕI ===")]
        [Tooltip("Kéo nhân vật (Archer/Player) vào đây. Nếu để trống, script sẽ tự động tìm.")]
        public Transform target;

        [Header("=== ĐỘ MƯỢT & GÓC NHÌN ===")]
        [Tooltip("Thời gian làm mượt (càng nhỏ bám càng nhanh, khuyến nghị: 0.15 - 0.25)")]
        public float smoothTime = 0.2f;

        [Tooltip("Độ lệch vị trí camera so với nhân vật (Z luôn giữ -10)")]
        public Vector3 offset = new Vector3(0f, 1.2f, -10f);

        [Header("=== GIỚI HẠN BIÊN MAP (TÙY CHỌN) ===")]
        [Tooltip("Bật nếu muốn khóa camera không nhìn ra ngoài map")]
        public bool useBounds = false;
        public Vector2 minBounds = new Vector2(-10f, -5f);
        public Vector2 maxBounds = new Vector2(50f, 15f);

        private Vector3 velocity = Vector3.zero;

        void Start()
        {
            if (target == null)
            {
                FindTarget();
            }

            // Đưa camera tới ngay vị trí mục tiêu lúc ban đầu (tránh lia từ xa lại)
            if (target != null)
            {
                Vector3 initialPos = target.position + offset;
                if (useBounds)
                {
                    initialPos.x = Mathf.Clamp(initialPos.x, minBounds.x, maxBounds.x);
                    initialPos.y = Mathf.Clamp(initialPos.y, minBounds.y, maxBounds.y);
                }
                initialPos.z = offset.z;
                transform.position = initialPos;
            }
        }

        void LateUpdate()
        {
            if (target == null)
            {
                FindTarget();
                if (target == null) return;
            }

            Vector3 targetPos = target.position + offset;

            if (useBounds)
            {
                targetPos.x = Mathf.Clamp(targetPos.x, minBounds.x, maxBounds.x);
                targetPos.y = Mathf.Clamp(targetPos.y, minBounds.y, maxBounds.y);
            }

            targetPos.z = offset.z;

            // Di chuyển mượt mà không giật
            transform.position = Vector3.SmoothDamp(transform.position, targetPos, ref velocity, smoothTime);
        }

        private void FindTarget()
        {
            // 1. Tìm theo tag Player
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                target = player.transform;
                return;
            }

            // 2. Tìm theo PlayerHealth
            var hp = Object.FindFirstObjectByType<Nhan.PlayerHealth>();
            if (hp != null)
            {
                target = hp.transform;
                return;
            }

            // 3. Tìm theo tên "Archer"
            GameObject archer = GameObject.Find("Archer");
            if (archer != null)
            {
                target = archer.transform;
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (useBounds)
            {
                Gizmos.color = Color.cyan;
                Vector3 size = new Vector3(maxBounds.x - minBounds.x, maxBounds.y - minBounds.y, 1f);
                Vector3 center = new Vector3((minBounds.x + maxBounds.x) * 0.5f, (minBounds.y + maxBounds.y) * 0.5f, 0f);
                Gizmos.DrawWireCube(center, size);
            }
        }
    }
}

