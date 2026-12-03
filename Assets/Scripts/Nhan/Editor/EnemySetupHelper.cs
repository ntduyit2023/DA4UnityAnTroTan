#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using Game.InventorySystem;

namespace Nhan.EditorTools
{
    public class EnemySetupHelper : MonoBehaviour
    {
        [MenuItem("GameObject/2D Object/Tạo Quái Mới Chuẩn (AttackPoint, Patrol, HealthBar)", false, 10)]
        [MenuItem("Tools/Game/Tạo Template Quái Vật Mới (Slime & Enemy)")]
        public static void CreateEnemyTemplate()
        {
            // 1. Tạo GameObject Gốc (Root)
            GameObject enemyRoot = new GameObject("New_Enemy");
            Undo.RegisterCreatedObjectUndo(enemyRoot, "Create Enemy Template");

            // Đặt Layer là Enemy (Layer 9)
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer != -1)
            {
                enemyRoot.layer = enemyLayer;
            }

            // 2. Thêm các Component hiển thị và vật lý
            SpriteRenderer sr = enemyRoot.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 5;

            Animator anim = enemyRoot.AddComponent<Animator>();

            Rigidbody2D rb = enemyRoot.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.gravityScale = 1f;

            CapsuleCollider2D col = enemyRoot.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.8f, 0.8f);
            col.offset = new Vector2(0f, 0f);

            // 3. Thêm các Script Logic
            EnemyHealth health = enemyRoot.AddComponent<EnemyHealth>();
            health.maxHealth = 100;

            EnemyCombat combat = enemyRoot.AddComponent<EnemyCombat>();
            combat.attackRange = 0.6f;
            combat.damage = 20;
            combat.attackCooldown = 2f;
            combat.attackFreezeTime = 0.5f;
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer != -1)
            {
                combat.playerLayer = 1 << playerLayer;
            }

            EnemyAI ai = enemyRoot.AddComponent<EnemyAI>();
            ai.speed = 2f;
            ai.detectionRange = 5f;
            ai.waypointThreshold = 0.4f;
            ai.leashBuffer = 1.5f;

            EnemyHealthBar healthBar = enemyRoot.AddComponent<EnemyHealthBar>();
            healthBar.offset = new Vector3(0f, 1.0f, 0f);

            enemyRoot.AddComponent<EnemyItemLoot>();

            // 4. Tạo các Object Con (Children): AttackPoint, PatrolA, PatrolB
            GameObject attackPoint = new GameObject("AttackPoint");
            attackPoint.transform.SetParent(enemyRoot.transform);
            attackPoint.transform.localPosition = new Vector3(0.5f, 0f, 0f);
            combat.attackPoint = attackPoint.transform;

            GameObject patrolA = new GameObject("PatrolA");
            patrolA.transform.SetParent(enemyRoot.transform);
            patrolA.transform.localPosition = new Vector3(-4f, 0f, 0f);
            ai.pointA = patrolA.transform;

            GameObject patrolB = new GameObject("PatrolB");
            patrolB.transform.SetParent(enemyRoot.transform);
            patrolB.transform.localPosition = new Vector3(4f, 0f, 0f);
            ai.pointB = patrolB.transform;

            // 5. Tạo EnemyHealthBarCanvas (World Space)
            GameObject canvasGO = new GameObject("EnemyHealthBarCanvas");
            canvasGO.transform.SetParent(enemyRoot.transform);
            canvasGO.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            canvasGO.transform.localScale = new Vector3(0.01f, 0.01f, 0.01f);
            if (enemyLayer != -1) canvasGO.layer = enemyLayer;

            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform canvasRect = canvasGO.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(100f, 16f);

            // Nền đen thanh máu (HPBackground)
            GameObject bgGO = new GameObject("HPBackground");
            bgGO.transform.SetParent(canvasGO.transform);
            bgGO.transform.localPosition = Vector3.zero;
            bgGO.transform.localScale = Vector3.one;
            RectTransform bgRect = bgGO.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;
            Image bgImg = bgGO.AddComponent<Image>();
            bgImg.color = new Color(0f, 0f, 0f, 0.75f);

            // Thanh máu xanh (HPFill)
            GameObject fillGO = new GameObject("HPFill");
            fillGO.transform.SetParent(canvasGO.transform);
            fillGO.transform.localPosition = Vector3.zero;
            fillGO.transform.localScale = Vector3.one;
            RectTransform fillRect = fillGO.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.sizeDelta = Vector2.zero;
            Image fillImg = fillGO.AddComponent<Image>();
            fillImg.color = new Color(0.2f, 0.9f, 0.2f, 1f);
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 1f;

            // Kết nối vào EnemyHealthBar
            healthBar.healthBarCanvas = canvas;
            healthBar.fillImage = fillImg;

            // Đặt vị trí xuất hiện ở giữa tầm nhìn Scene
            if (SceneView.lastActiveSceneView != null)
            {
                enemyRoot.transform.position = (Vector2)SceneView.lastActiveSceneView.pivot;
            }

            Selection.activeGameObject = enemyRoot;
            Debug.Log("[EnemySetupHelper] Đã tạo thành công Template Quái Vật với đầy đủ AttackPoint, PatrolA, PatrolB, HealthBar!");
        }

        [MenuItem("GameObject/2D Object/Tạo Boss Mới Chuẩn (newBoss)", false, 11)]
        [MenuItem("Tools/Game/Tạo Template Boss Mới (newBoss)")]
        public static void CreateBossTemplate()
        {
            // 1. Tạo GameObject Gốc (Root)
            GameObject bossRoot = new GameObject("New_Boss");
            Undo.RegisterCreatedObjectUndo(bossRoot, "Create Boss Template");

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer != -1) bossRoot.layer = enemyLayer;

            // 2. Thêm SpriteRenderer, Animator, Rigidbody2D, CapsuleCollider2D
            SpriteRenderer sr = bossRoot.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 5;

            Animator anim = bossRoot.AddComponent<Animator>();

            Rigidbody2D rb = bossRoot.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.gravityScale = 1f;

            CapsuleCollider2D col = bossRoot.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(1.2f, 2.5f);
            col.offset = new Vector2(0f, 0f);

            // 3. Logic Scripts Boss
            BossHealth bossHealth = bossRoot.AddComponent<BossHealth>();
            bossHealth.maxHealth = 500;

            BossCombat bossCombat = bossRoot.AddComponent<BossCombat>();
            bossCombat.attackRange = 15f;
            bossCombat.attackCooldown = 3f;

            BossAI bossAI = bossRoot.AddComponent<BossAI>();
            bossAI.detectionRange = 25f;
            bossAI.bgmTriggerRange = 35f;

            BossHealthBar bossHealthBar = bossRoot.AddComponent<BossHealthBar>();
            bossHealthBar.offset = new Vector3(0f, 2.5f, 0f);

            bossRoot.AddComponent<Ha.BossSoundController>();

            // 4. Các điểm AttackPoint / FirePoint & Patrol Points
            GameObject firePoint = new GameObject("FirePoint");
            firePoint.transform.SetParent(bossRoot.transform);
            firePoint.transform.localPosition = new Vector3(1f, 0.5f, 0f);
            bossCombat.firePoint = firePoint.transform;

            GameObject attackPoint = new GameObject("AttackPoint");
            attackPoint.transform.SetParent(bossRoot.transform);
            attackPoint.transform.localPosition = new Vector3(1.2f, 0f, 0f);

            // 5. Canvas Thanh Máu Boss (World Space)
            GameObject canvasGO = new GameObject("BossHealthBarCanvas");
            canvasGO.transform.SetParent(bossRoot.transform);
            canvasGO.transform.localPosition = new Vector3(0f, 2.5f, 0f);
            canvasGO.transform.localScale = new Vector3(0.015f, 0.015f, 0.015f);
            if (enemyLayer != -1) canvasGO.layer = enemyLayer;

            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform canvasRect = canvasGO.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(160f, 20f);

            // Background
            GameObject bgGO = new GameObject("HPBackground");
            bgGO.transform.SetParent(canvasGO.transform);
            bgGO.transform.localPosition = Vector3.zero;
            bgGO.transform.localScale = Vector3.one;
            RectTransform bgRect = bgGO.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;
            Image bgImg = bgGO.AddComponent<Image>();
            bgImg.color = new Color(0f, 0f, 0f, 0.8f);

            // Fill Bar
            GameObject fillGO = new GameObject("HPFill");
            fillGO.transform.SetParent(canvasGO.transform);
            fillGO.transform.localPosition = Vector3.zero;
            fillGO.transform.localScale = Vector3.one;
            RectTransform fillRect = fillGO.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.sizeDelta = Vector2.zero;
            Image fillImg = fillGO.AddComponent<Image>();
            fillImg.color = new Color(0.85f, 0.1f, 0.1f, 1f);
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 1f;

            bossHealthBar.healthBarCanvas = canvas;
            bossHealthBar.fillImage = fillImg;

            if (SceneView.lastActiveSceneView != null)
            {
                bossRoot.transform.position = (Vector2)SceneView.lastActiveSceneView.pivot;
            }

            Selection.activeGameObject = bossRoot;
            Debug.Log("[EnemySetupHelper] Đã tạo thành công Template Boss với đầy đủ FirePoint, AttackPoint, BossHealthBarCanvas!");
        }

        [MenuItem("Tools/Game/🔧 Sửa Lỗi Thiếu Animator Cho Toàn Bộ Quái Trong Scene")]
        public static void FixMissingAnimatorsInScene()
        {
            var allEnemies = Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
            int fixedCount = 0;
            var skeletonController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/Dat/Enemy/Skeleton enemy_12.controller");

            foreach (var enemy in allEnemies)
            {
                Animator anim = enemy.GetComponent<Animator>();
                if (anim == null)
                {
                    Undo.AddComponent<Animator>(enemy.gameObject);
                    anim = enemy.GetComponent<Animator>();
                    if (enemy.name.ToLower().Contains("skeleton") && skeletonController != null)
                    {
                        anim.runtimeAnimatorController = skeletonController;
                    }
                    fixedCount++;
                    Debug.Log($"[EnemySetupHelper] Đã gắn thêm Animator còn thiếu cho GameObject: '{enemy.name}'");
                }
            }

            if (fixedCount > 0)
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
                EditorUtility.DisplayDialog("Thành Công!", $"Đã tự động sửa và gắn lại Animator cho {fixedCount} quái vật trong Scene!", "Tuyệt Vời");
            }
            else
            {
                EditorUtility.DisplayDialog("Thông Báo", "Tất cả quái vật trong Scene đều đã có Animator đầy đủ!", "OK");
            }
        }
    }
}
#endif
