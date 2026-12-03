#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace Nhan
{
    public class InspectPlayer : EditorWindow
    {
        [MenuItem("Tools/Inspect Player in Scene")]
        public static void Inspect()
        {
            Debug.Log("=== Inspecting Player GameObjects in Scene ===");
            var controllers = Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            if (controllers.Length == 0)
            {
                Debug.LogWarning("No GameObject with PlayerController found in the active scene!");
                return;
            }

            foreach (var controller in controllers)
            {
                GameObject go = controller.gameObject;
                Debug.Log($"GameObject Name: {go.name}");
                Debug.Log($"Position: {go.transform.position}");
                Debug.Log($"Layer: {LayerMask.LayerToName(go.layer)} (Index: {go.layer})");

                // Rigidbody2D
                Rigidbody2D rb = go.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    Debug.Log($"[Rigidbody2D] Body Type: {rb.bodyType}");
                    Debug.Log($"[Rigidbody2D] Constraints: {rb.constraints}");
                    Debug.Log($"[Rigidbody2D] Gravity Scale: {rb.gravityScale}");
                    Debug.Log($"[Rigidbody2D] Velocity: {rb.linearVelocity}");
                    Debug.Log($"[Rigidbody2D] Is Simulated: {rb.simulated}");
                }
                else
                {
                    Debug.LogWarning("[Rigidbody2D] NOT found on this GameObject!");
                }

                // Collider
                Collider2D col = go.GetComponent<Collider2D>();
                if (col != null)
                {
                    Debug.Log($"[Collider] Type: {col.GetType().Name}");
                    Debug.Log($"[Collider] Enabled: {col.enabled}");
                    Debug.Log($"[Collider] Is Trigger: {col.isTrigger}");
                    Debug.Log($"[Collider] Bounds: Min={col.bounds.min}, Max={col.bounds.max}");
                    if (col is CapsuleCollider2D cap)
                    {
                        Debug.Log($"[CapsuleCollider2D] Size: {cap.size}, Offset: {cap.offset}");
                    }
                }
                else
                {
                    Debug.LogWarning("[Collider] NOT found on this GameObject!");
                }

                // GroundCheck
                Debug.Log($"[PlayerController] groundCheck Field Assigned: {(controller.groundCheck != null ? controller.groundCheck.name : "null")}");
                if (controller.groundCheck != null)
                {
                    Debug.Log($"[GroundCheck] Local Position: {controller.groundCheck.localPosition}");
                    Debug.Log($"[GroundCheck] Global Position: {controller.groundCheck.position}");
                }

                // Ground Layer Mask
                int groundMask = controller.groundLayer.value;
                Debug.Log($"[PlayerController] groundLayer Mask: {groundMask}");
                for (int i = 0; i < 32; i++)
                {
                    if (((1 << i) & groundMask) != 0)
                    {
                        Debug.Log($"  - Includes Layer: {LayerMask.LayerToName(i)} (Index: {i})");
                    }
                }

                // Check what overlaps ground check circle
                Vector2 checkPos = controller.groundCheck != null ? (Vector2)controller.groundCheck.position : (col != null ? (Vector2)col.bounds.min : (Vector2)go.transform.position);
                Collider2D[] overlaps = Physics2D.OverlapCircleAll(checkPos, 0.2f, controller.groundLayer);
                Debug.Log($"[Ground Check Test] OverlapCircle at {checkPos} with radius 0.2 found {overlaps.Length} colliders.");
                foreach (var overlap in overlaps)
                {
                    Debug.Log($"  - Overlapped: {overlap.name} on Layer {LayerMask.LayerToName(overlap.gameObject.layer)}");
                }
            }
            Debug.Log("=== Inspection Finished ===");
        }
    }
}
#endif
