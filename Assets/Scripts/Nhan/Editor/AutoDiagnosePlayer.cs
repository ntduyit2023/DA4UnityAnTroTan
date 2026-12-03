#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace Nhan
{
    [InitializeOnLoad]
    public class AutoDiagnosePlayer
    {
        static AutoDiagnosePlayer()
        {
            EditorApplication.delayCall += Diagnose;
        }

        public static void Diagnose()
        {
            Debug.Log("=== [AutoDiagnose] Checking Player and Scene Colliders ===");

            var controllers = Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            if (controllers.Length == 0)
            {
                Debug.LogWarning("[AutoDiagnose] No PlayerController found in the scene.");
                return;
            }

            foreach (var controller in controllers)
            {
                GameObject playerGo = controller.gameObject;
                CapsuleCollider2D col = playerGo.GetComponent<CapsuleCollider2D>();
                
                Debug.Log($"[AutoDiagnose] Player Name: {playerGo.name}");
                Debug.Log($"[AutoDiagnose] Position: {playerGo.transform.position}");
                if (col != null)
                {
                    Debug.Log($"[AutoDiagnose] Collider size: {col.size}, offset: {col.offset}, bottom boundary Y: {col.bounds.min.y}");
                }

                // Check GroundCheck
                if (controller.groundCheck != null)
                {
                    Debug.Log($"[AutoDiagnose] GroundCheck localPosition: {controller.groundCheck.localPosition}, global Y: {controller.groundCheck.position.y}");
                }
                else
                {
                    Debug.LogWarning("[AutoDiagnose] GroundCheck is null on PlayerController!");
                }

                // Check Raycast down from player to see what is physically below them
                Vector2 rayStart = playerGo.transform.position;
                RaycastHit2D hit = Physics2D.Raycast(rayStart, Vector2.down, 10f);
                if (hit.collider != null)
                {
                    float distance = hit.distance;
                    string name = hit.collider.name;
                    int layer = hit.collider.gameObject.layer;
                    string layerName = LayerMask.LayerToName(layer);
                    Debug.Log($"[AutoDiagnose] Collider directly below player: '{name}' at distance {distance} units. Layer: '{layerName}' (Index: {layer})");
                }
                else
                {
                    Debug.LogWarning("[AutoDiagnose] Raycast 10 units down hit nothing!");
                }

                // Perform simulated ground checks using different configurations
                int currentMaskValue = controller.groundLayer.value;
                Debug.Log($"[AutoDiagnose] Current groundLayer mask value: {currentMaskValue} (Includes Layer 6: {(currentMaskValue & (1 << 6)) != 0})");

                Vector2 checkPos = controller.groundCheck != null ? (Vector2)controller.groundCheck.position : (col != null ? (Vector2)col.bounds.min : (Vector2)playerGo.transform.position);
                
                // Test overlapping using current layer mask
                Collider2D[] overlapsDefault = Physics2D.OverlapCircleAll(checkPos, 0.2f, controller.groundLayer);
                Debug.Log($"[AutoDiagnose] OverlapCircle (r=0.2) at checkPos {checkPos} with current groundLayer mask hit {overlapsDefault.Length} colliders:");
                foreach (var over in overlapsDefault)
                {
                    Debug.Log($"   - Hit: '{over.name}' on Layer: '{LayerMask.LayerToName(over.gameObject.layer)}'");
                }

                // Test overlapping using ALL layers (LayerMask = -1)
                Collider2D[] overlapsAll = Physics2D.OverlapCircleAll(checkPos, 0.2f, -1);
                Debug.Log($"[AutoDiagnose] OverlapCircle (r=0.2) at checkPos {checkPos} with ALL layers mask hit {overlapsAll.Length} colliders:");
                foreach (var over in overlapsAll)
                {
                    Debug.Log($"   - Hit: '{over.name}' on Layer: '{LayerMask.LayerToName(over.gameObject.layer)}'");
                }
            }

            Debug.Log("=== [AutoDiagnose] Done ===");
        }
    }
}
#endif
