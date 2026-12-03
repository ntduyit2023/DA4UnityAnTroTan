using UnityEngine;

namespace Nhan
{
    /// <summary>
    /// Giúp hiệu ứng kỹ năng dính chặt và di chuyển theo kẻ địch (Stick to Target).
    /// </summary>
    public class StickToTarget : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset;

        void LateUpdate()
        {
            if (target != null)
            {
                transform.position = target.position + offset;
            }
        }
    }
}

