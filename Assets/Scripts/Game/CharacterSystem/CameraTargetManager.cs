using UnityEngine;
using Unity.Cinemachine;

namespace Game.CharacterSystem
{
    /// <summary>
    /// CameraTargetManager — Tự động đổi Follow và LookAt của Cinemachine Virtual Camera
    /// sang nhân vật đang Active khi CharacterManager.OnCharacterSwitched được bắn.
    ///
    /// GẮN VÀO: Cùng GameObject với CharacterManager, HOẶC GameObject riêng trong Scene.
    /// THAM CHIẾU: Kéo CinemachineCamera (Virtual Camera) vào Inspector.
    ///
    /// LƯU Ý CINEMACHINE 3.x (Unity 6):
    ///   - Dùng CinemachineCamera thay vì CinemachineVirtualCamera
    ///   - Đổi target qua vcam.Target.TrackingTarget
    /// </summary>
    public class CameraTargetManager : MonoBehaviour
    {
        [Header("Cinemachine Virtual Camera")]
        [Tooltip("Kéo component CinemachineCamera từ Virtual Camera vào đây")]
        public CinemachineCamera virtualCamera;

        // ─────────────────────────────────────────────────────────────────
        private CinemachinePositionComposer composer;
        private Transform[] lobbyPoints;
        private Transform boss;
        private Nhan.EnemyHealth bossHealth;
        private float normalSize;
        private Vector3 normalOffset;
        private float zoomVelocity;
        private float offsetVelocity;

        private void SetUpContextFraming()
        {
            if (virtualCamera == null)
                return;

            string scenePath = virtualCamera.gameObject.scene.path;
            if (scenePath == "Assets/Scenes/Nhan/SANH.unity")
            {
                var points = new System.Collections.Generic.List<Transform>();
                foreach (var npc in Object.FindObjectsByType<NPCStartGameInteraction>(FindObjectsSortMode.None))
                    if (npc.gameObject.scene == virtualCamera.gameObject.scene)
                        points.Add(npc.transform);
                foreach (var npc in Object.FindObjectsByType<NPCUpgradeInteraction>(FindObjectsSortMode.None))
                    if (npc.gameObject.scene == virtualCamera.gameObject.scene)
                        points.Add(npc.transform);
                lobbyPoints = points.ToArray();
            }
            else if (scenePath == "Assets/Map2/Map2.unity")
            {
                foreach (var movement in Object.FindObjectsByType<Nhan.BossJumpMovement>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (movement.gameObject.scene != virtualCamera.gameObject.scene)
                        continue;
                    boss = movement.transform;
                    bossHealth = movement.GetComponentInParent<Nhan.EnemyHealth>();
                    break;
                }
            }

            if (lobbyPoints == null && boss == null)
                return;

            composer = virtualCamera.GetComponent<CinemachinePositionComposer>();
            if (composer == null)
                return;

            normalSize = virtualCamera.Lens.OrthographicSize;
            normalOffset = composer.TargetOffset;
        }

        private void Update()
        {
            if (composer == null || virtualCamera.Target.TrackingTarget == null)
                return;

            Vector2 player = virtualCamera.Target.TrackingTarget.position;
            float weight = 0f;
            float horizontalOffset = 0f;
            float size = normalSize;

            if (lobbyPoints != null)
            {
                float nearest = 5f;
                foreach (var point in lobbyPoints)
                {
                    if (point == null || !point.gameObject.activeInHierarchy)
                        continue;
                    float distance = Vector2.Distance(player, point.position);
                    if (distance >= nearest)
                        continue;
                    nearest = distance;
                    horizontalOffset = point.position.x - player.x;
                }
                weight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5f, 2f, nearest));
                size -= 0.30f * weight;
                horizontalOffset = Mathf.Clamp(horizontalOffset * 0.5f, -1f, 1f) * weight;
            }
            else if (boss != null && boss.gameObject.activeInHierarchy && (bossHealth == null || !bossHealth.IsDead))
            {
                float horizontalDistance = boss.position.x - player.x;
                float proximity = Mathf.InverseLerp(17f, 9f, Mathf.Abs(horizontalDistance));
                float sameFloor = Mathf.InverseLerp(13f, 6f, Mathf.Abs(boss.position.y - player.y));
                weight = Mathf.SmoothStep(0f, 1f, proximity * sameFloor);
                size += 0.85f * weight;
                horizontalOffset = Mathf.Clamp(horizontalDistance * 0.32f, -2.3f, 2.3f) * weight;
            }

            var lens = virtualCamera.Lens;
            lens.OrthographicSize = Mathf.SmoothDamp(lens.OrthographicSize, size, ref zoomVelocity, 0.45f);
            virtualCamera.Lens = lens;

            var offset = normalOffset;
            offset.x = Mathf.SmoothDamp(composer.TargetOffset.x, normalOffset.x + horizontalOffset, ref offsetVelocity, 0.38f);
            composer.TargetOffset = offset;
        }

        void OnEnable()
        {
            // Đăng ký lắng nghe event chuyển nhân vật
            CharacterManager.OnCharacterSwitched += OnCharacterSwitched;
        }

        void OnDisable()
        {
            // Hủy đăng ký để tránh memory leak
            CharacterManager.OnCharacterSwitched -= OnCharacterSwitched;
        }

        void Start()
        {
            if (virtualCamera == null)
                virtualCamera = Object.FindFirstObjectByType<CinemachineCamera>(FindObjectsInactive.Include);

            // Gán camera ngay từ đầu cho nhân vật default
            if (CharacterManager.Instance != null && CharacterManager.Instance.ActiveSlot != null)
                ApplyCameraTarget(CharacterManager.Instance.ActiveSlot.Transform);

            SetUpContextFraming();
        }

        // ─────────────────────────────────────────────────────────────────

        /// <summary>Được gọi tự động khi CharacterManager chuyển nhân vật.</summary>
        private void OnCharacterSwitched(CharacterSlot newSlot)
        {
            if (newSlot == null || newSlot.Transform == null) return;
            ApplyCameraTarget(newSlot.Transform);
        }

        /// <summary>Đổi Follow và LookAt của Cinemachine sang transform mới.</summary>
        private void ApplyCameraTarget(Transform target)
        {
            if (virtualCamera == null)
                virtualCamera = Object.FindFirstObjectByType<CinemachineCamera>(FindObjectsInactive.Include);

            if (virtualCamera == null)
            {
                Debug.LogWarning("[CameraTargetManager] Chưa gán VirtualCamera!");
                return;
            }

            // Cinemachine 3.x — đổi target theo API mới
            virtualCamera.Target.TrackingTarget = target;
            virtualCamera.Target.LookAtTarget   = target;

            Debug.Log($"[CameraTargetManager] Camera đã chuyển target sang: {target.name}");
        }
    }
}
