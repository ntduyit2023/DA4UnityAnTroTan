#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Nhan
{
    [InitializeOnLoad]
    public class FixBlueSlimeScenePositions
    {
        static FixBlueSlimeScenePositions()
        {
            EditorApplication.delayCall += AutoFix;
        }

        private static void AutoFix()
        {
            // Chỉ chạy trong Editor không ở PlayMode
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            FixAllBlueSlimes(false);
        }

        [MenuItem("Game DHN/Cân chỉnh vị trí Blue Slime trên MAP")]
        public static void FixMenuCommand()
        {
            FixAllBlueSlimes(true);
        }

        public static void FixAllBlueSlimes(bool showDialog)
        {
            int groundMask = LayerMask.GetMask("Ground");
            if (groundMask == 0) groundMask = 1 << 6;

            var allObjects = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            int fixedCount = 0;

            foreach (var t in allObjects)
            {
                if (t == null) continue;
                if (!t.name.StartsWith("Blue_Slime")) continue;

                // Đảm bảo CapsuleCollider2D chuẩn
                var col = t.GetComponent<CapsuleCollider2D>();
                if (col != null)
                {
                    if (col.offset != Vector2.zero)
                    {
                        Undo.RecordObject(col, "Fix Collider Offset");
                        col.offset = Vector2.zero;
                        col.size = new Vector2(0.8f, 0.8f);
                        EditorUtility.SetDirty(col);
                    }
                }

                // Tìm mặt đất bên dưới vị trí mong muốn
                Vector3 currentPos = t.position;
                Vector2 rayStart = new Vector2(currentPos.x, currentPos.y + 6f);
                RaycastHit2D hit = Physics2D.Raycast(rayStart, Vector2.down, 15f, groundMask);

                if (hit.collider != null)
                {
                    float targetY = hit.point.y + 0.40f;
                    // Nếu vị trí hiện tại đang chìm dưới đất hoặc lệch quá 0.05
                    if (Mathf.Abs(currentPos.y - targetY) > 0.03f)
                    {
                        Undo.RecordObject(t, "Snap Blue Slime to Ground");
                        t.position = new Vector3(currentPos.x, targetY, currentPos.z);
                        EditorUtility.SetDirty(t);
                        fixedCount++;
                        Debug.Log($"[FixBlueSlime] Đã cân chỉnh {t.name}: Y từ {currentPos.y:F2} -> {targetY:F2} (Mặt đất {hit.collider.name} tại Y={hit.point.y:F2})");
                    }
                }
            }

            if (fixedCount > 0)
            {
                var activeScene = EditorSceneManager.GetActiveScene();
                if (activeScene.isLoaded)
                {
                    EditorSceneManager.MarkSceneDirty(activeScene);
                }
            }

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Hoàn tất cân chỉnh Blue Slime",
                    $"Đã kiểm tra và cân chỉnh {fixedCount} Blue Slime trên scene đứng vững chắc trên mặt đất!",
                    "OK"
                );
            }
        }
    }
}
#endif
