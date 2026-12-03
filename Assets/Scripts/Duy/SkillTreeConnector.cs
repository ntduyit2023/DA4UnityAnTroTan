using System;
using UnityEngine;
using UnityEngine.UI;
using Nhan;

namespace Duy
{
    /// <summary>
    /// Component quản lý đường nối liên kết giữa 2 node kỹ năng.
    /// - Khi cả 2 node (fromNode và toNode) đều đã được học -> Đường nối phát sáng rực rỡ và dày hơn.
    /// - Khi chưa học đủ cả 2 node -> Đường nối ở trạng thái kim loại trầm tối.
    /// - Tự động bám chuẩn tâm (center) của 2 node, miễn nhiễm với sự xê dịch của VerticalLayoutGroup.
    /// </summary>
    [AddComponentMenu("Game/Skill Tree Connector")]
    public class SkillTreeConnector : MonoBehaviour
    {
        [Header("=== LIÊN KẾT 2 NODE ===")]
        public SkillNodeId fromNode;
        public SkillNodeId toNode;

        [Header("=== RECTTRANSFORM CỦA 2 NODE ===")]
        public RectTransform fromRT;
        public RectTransform toRT;

        [Header("=== THÀNH PHẦN HIỂN THỊ ===")]
        public Image lineImage;

        [Header("=== MÀU SẮC TRẠNG THÁI ===")]
        public Color defaultColor = new Color(0.22f, 0.26f, 0.35f, 0.45f);
        public Color glowingColor = new Color(1.0f, 0.85f, 0.25f, 1.0f);

        [Header("=== ĐỘ DÀY ĐƯỜNG NỐI ===")]
        public float defaultThickness = 4.0f;
        public float glowingThickness = 6.5f;

        private RectTransform _rectTransform;

        void Awake()
        {
            if (lineImage == null) lineImage = GetComponent<Image>();
            _rectTransform = GetComponent<RectTransform>();
            EnsureNodeReferences();
        }

        void Start()
        {
            EnsureNodeReferences();
            AlignToNodes();
            UpdateVisualState();
        }

        public void EnsureNodeReferences()
        {
            if (fromRT == null || toRT == null)
            {
                SkillTreeUI parentUI = GetComponentInParent<SkillTreeUI>();
                if (parentUI != null && parentUI.nodeUIList != null)
                {
                    foreach (var n in parentUI.nodeUIList)
                    {
                        if (n != null)
                        {
                            if (fromRT == null && n.nodeId == fromNode) fromRT = n.GetComponent<RectTransform>();
                            if (toRT == null && n.nodeId == toNode) toRT = n.GetComponent<RectTransform>();
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Căn chỉnh vị trí, góc xoay và độ dài của đường nối trực tiếp theo tâm của 2 RectTransform.
        /// </summary>
        public void AlignToNodes()
        {
            EnsureNodeReferences();
            if (fromRT == null || toRT == null) return;
            if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();

            Transform container = transform.parent;
            if (container == null) return;

            Vector3 worldA = fromRT.TransformPoint(fromRT.rect.center);
            Vector3 worldB = toRT.TransformPoint(toRT.rect.center);

            Vector3 posA = container.InverseTransformPoint(worldA);
            Vector3 posB = container.InverseTransformPoint(worldB);

            Vector2 dir = (Vector2)(posB - posA);
            float distance = dir.magnitude;
            if (distance < 0.001f) return;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            _rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _rectTransform.anchoredPosition = (posA + posB) * 0.5f;

            var manager = SkillTreeManager.Instance;
            bool isFromUnlocked = manager != null && manager.IsNodeUnlocked(fromNode);
            bool isToUnlocked = manager != null && manager.IsNodeUnlocked(toNode);
            bool isConnected = isFromUnlocked && isToUnlocked;

            _rectTransform.sizeDelta = new Vector2(distance, isConnected ? glowingThickness : defaultThickness);
            _rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        public void UpdateVisualState()
        {
            if (lineImage == null) lineImage = GetComponent<Image>();
            if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();

            AlignToNodes();

            var manager = SkillTreeManager.Instance;
            bool isFromUnlocked = manager != null && manager.IsNodeUnlocked(fromNode);
            bool isToUnlocked = manager != null && manager.IsNodeUnlocked(toNode);
            bool isConnected = isFromUnlocked && isToUnlocked;

            if (lineImage != null)
            {
                lineImage.color = isConnected ? glowingColor : defaultColor;
            }

            if (_rectTransform != null)
            {
                Vector2 size = _rectTransform.sizeDelta;
                size.y = isConnected ? glowingThickness : defaultThickness;
                _rectTransform.sizeDelta = size;
            }
        }
    }
}
