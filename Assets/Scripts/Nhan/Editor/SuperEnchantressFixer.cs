#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Collections.Generic;

namespace Nhan
{
    [InitializeOnLoad]
    public class SuperEnchantressFixer
    {
        static SuperEnchantressFixer()
        {
            EditorApplication.delayCall += ExecuteAllFixes;
        }

        public static void ExecuteAllFixes()
        {
            string prefabPath = "Assets/Prefabs/Final/Enchantress.prefab";
            string animatorPath = "Assets/Animations/Nhan/EnchantressAnimator.controller";
            string attackAnimPath = "Assets/Animations/Nhan/Enchantress_Attack1.anim";

            Debug.Log("=== [SuperFixer] Starting Auto Fix for Enchantress ===");

            // 1. Fix the Prefab
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab != null)
            {
                GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
                if (instance != null)
                {
                    // Fix Capsule Collider
                    CapsuleCollider2D col = instance.GetComponent<CapsuleCollider2D>();
                    if (col != null)
                    {
                        Undo.RecordObject(col, "Fix Prefab Collider");
                        col.size = new Vector2(1.1f, 1.8f);
                        col.offset = new Vector2(0f, -0.13f);
                    }

                    // Fix GroundCheck child position
                    Transform groundCheckTrans = instance.transform.Find("GroundCheck");
                    if (groundCheckTrans != null)
                    {
                        Undo.RecordObject(groundCheckTrans, "Fix Prefab GroundCheck Position");
                        groundCheckTrans.localPosition = new Vector3(0f, -1.05f, 0f);
                    }

                    // Fix PlayerController settings
                    PlayerController controller = instance.GetComponent<PlayerController>();
                    if (controller != null)
                    {
                        Undo.RecordObject(controller, "Fix Prefab PlayerController");
                        if (groundCheckTrans != null)
                        {
                            controller.groundCheck = groundCheckTrans;
                        }
                        // Set groundLayer to include both Layer 6 (Ground) and Layer 0 (Default) to be extremely safe
                        controller.groundLayer = (1 << 6) | (1 << 0);
                    }

                    // Fix PlayerCombat settings
                    PlayerCombat combat = instance.GetComponent<PlayerCombat>();
                    if (combat != null)
                    {
                        Undo.RecordObject(combat, "Fix Prefab PlayerCombat");
                        combat.attackRange = 1.0f;
                        combat.attackCooldown = 0.5f;
                        combat.attackFreezeTime = 0.5f;
                        combat.damageDelay = 0.25f;

                        combat.skill1Cooldown = 3.0f;
                        combat.skill1Multiplier = 2.0f;
                        combat.skill1Range = 3.5f;
                        combat.skill1DamageDelay = 0.35f;
                        combat.skill1FreezeTime = 0.7f;

                        combat.skill2Cooldown = 6.0f;
                        combat.skill2Multiplier = 3.0f;
                        combat.skill2CastDuration = 2.5f;
                        combat.lightningCount = 5;
                        combat.distanceBetweenLightnings = 1.8f;
                        combat.timeBetweenLightnings = 0.25f;
                        combat.lightningOffsetY = 0.25f;
                        combat.poisonZoneGroundOffsetY = -0.5f;
                    }

                    PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                    Object.DestroyImmediate(instance);
                    Debug.Log("[SuperFixer] Prefab successfully fixed.");
                }
            }

            // 2. Fix the active scene instances
            var sceneControllers = Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var controller in sceneControllers)
            {
                GameObject playerGo = controller.gameObject;

                // Fix Capsule Collider
                CapsuleCollider2D col = playerGo.GetComponent<CapsuleCollider2D>();
                if (col != null)
                {
                    Undo.RecordObject(col, "Fix Scene Collider");
                    col.size = new Vector2(1.1f, 1.8f);
                    col.offset = new Vector2(0f, -0.13f);
                }

                // Fix GroundCheck child position
                Transform groundCheckTrans = playerGo.transform.Find("GroundCheck");
                if (groundCheckTrans != null)
                {
                    Undo.RecordObject(groundCheckTrans, "Fix Scene GroundCheck Position");
                    groundCheckTrans.localPosition = new Vector3(0f, -1.05f, 0f);
                }

                // Fix controller variables
                Undo.RecordObject(controller, "Fix Scene PlayerController");
                if (groundCheckTrans != null)
                {
                    controller.groundCheck = groundCheckTrans;
                }
                controller.groundLayer = (1 << 6) | (1 << 0); // Include Ground & Default layers

                // Fix Combat
                PlayerCombat combat = playerGo.GetComponent<PlayerCombat>();
                if (combat != null)
                {
                    Undo.RecordObject(combat, "Fix Scene PlayerCombat");
                    combat.attackRange = 1.0f;
                    combat.attackCooldown = 0.5f;
                    combat.attackFreezeTime = 0.5f;
                    combat.damageDelay = 0.25f;

                    combat.skill1Cooldown = 3.0f;
                    combat.skill1Multiplier = 2.0f;
                    combat.skill1Range = 3.5f;
                    combat.skill1DamageDelay = 0.35f;
                    combat.skill1FreezeTime = 0.7f;

                    combat.skill2Cooldown = 6.0f;
                    combat.skill2Multiplier = 3.0f;
                    combat.skill2CastDuration = 2.5f;
                    combat.lightningCount = 5;
                    combat.distanceBetweenLightnings = 1.8f;
                    combat.timeBetweenLightnings = 0.25f;
                    combat.lightningOffsetY = 0.25f;
                    combat.poisonZoneGroundOffsetY = -0.5f;
                }

                Debug.Log($"[SuperFixer] Scene instance '{playerGo.name}' successfully fixed.");
            }

            // 3. Fix Animator Controller (Speeds and Transitions)
            AnimatorController animController = AssetDatabase.LoadAssetAtPath<AnimatorController>(animatorPath);
            if (animController != null)
            {
                Undo.RecordObject(animController, "Fix Animator Speeds and Transitions");
                AnimatorStateMachine stateMachine = animController.layers[0].stateMachine;

                AnimatorState jumpState = null;
                AnimatorState idleState = null;
                AnimatorState runState = null;

                foreach (var childState in stateMachine.states)
                {
                    AnimatorState state = childState.state;
                    if (state.name == "Attack1")
                    {
                        state.speed = 1.8f;
                    }
                    else if (state.name == "Special1")
                    {
                        state.speed = 1.2f;
                    }
                    else if (state.name == "Special2")
                    {
                        state.speed = 2.0f;
                    }
                    else if (state.name == "Jump")
                    {
                        jumpState = state;
                    }
                    else if (state.name == "Idle")
                    {
                        idleState = state;
                    }
                    else if (state.name == "Run")
                    {
                        runState = state;
                    }
                }

                // Note: Jump transitions to Land (and from Land to Idle/Run) are preserved.
                EditorUtility.SetDirty(animController);
                AssetDatabase.SaveAssets();
                Debug.Log("[SuperFixer] Animator Controller successfully fixed.");
            }

            // 4. Remove empty Animation Event from Attack1
            AnimationClip attackClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(attackAnimPath);
            if (attackClip != null)
            {
                AnimationEvent[] events = AnimationUtility.GetAnimationEvents(attackClip);
                List<AnimationEvent> filteredEvents = new List<AnimationEvent>();
                bool removed = false;

                foreach (var ev in events)
                {
                    if (!string.IsNullOrEmpty(ev.functionName))
                    {
                        filteredEvents.Add(ev);
                    }
                    else
                    {
                        removed = true;
                    }
                }

                if (removed)
                {
                    Undo.RecordObject(attackClip, "Remove Empty Animation Event");
                    AnimationUtility.SetAnimationEvents(attackClip, filteredEvents.ToArray());
                    EditorUtility.SetDirty(attackClip);
                    AssetDatabase.SaveAssets();
                    Debug.Log("[SuperFixer] Removed empty animation event from Attack1.");
                }
            }

            Debug.Log("=== [SuperFixer] Auto Fix Completed Successfully! ===");
        }
    }
}
#endif
