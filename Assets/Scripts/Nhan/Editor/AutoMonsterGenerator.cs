#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine.UI;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Game.InventorySystem;

namespace Nhan.EditorTools
{
    public class AutoMonsterGenerator : EditorWindow
    {
        [MenuItem("Tools/Game/⚡ Tự Động Tạo Toàn Bộ Animation & Prefab (5 Quái Mới) ⚡")]
        public static void GenerateAllMonsters()
        {
            if (!EditorUtility.DisplayDialog("Xác nhận tự động tạo",
                "Hệ thống sẽ tự động quét 5 folder sprites (Blue_Slime, Green_Slime, Red_Slime, newEnemy, newBoss), tự tạo toàn bộ Animation Clips, Animator Controller và sinh thẳng 5 Prefab hoàn chỉnh có AttackPoint, PatrolA, PatrolB, HealthBar vào 'Assets/Prefabs/Final/'.\n\nBạn có muốn tiếp tục?",
                "Tạo Ngay", "Hủy"))
            {
                return;
            }

            try
            {
                EditorUtility.DisplayProgressBar("Đang tạo quái vật...", "Đang khởi tạo thư mục...", 0.1f);

                string[] regularMonsters = new string[] { "Blue_Slime", "Green_Slime", "Red_Slime", "newEnemy" };

                for (int i = 0; i < regularMonsters.Length; i++)
                {
                    string mName = regularMonsters[i];
                    float progress = 0.1f + (float)i / regularMonsters.Length * 0.6f;
                    EditorUtility.DisplayProgressBar("Đang tạo quái vật...", $"Đang xử lý {mName}...", progress);
                    ProcessRegularMonster(mName);
                }

                EditorUtility.DisplayProgressBar("Đang tạo quái vật...", "Đang xử lý newBoss...", 0.8f);
                ProcessBoss("newBoss");

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog("Thành Công Rực Rỡ!",
                    "ĐÃ TẠO XONG TOÀN BỘ 5 QUÁI VẬT:\n- Blue_Slime\n- Green_Slime\n- Red_Slime\n- newEnemy\n- newBoss\n\nToàn bộ Animation Clips và Animator Controller đã lưu tại 'Assets/Animations/Nhan/'\nToàn bộ 5 Prefab chuẩn đã sẵn sàng tại 'Assets/Prefabs/Final/'!\nBây giờ bạn chỉ việc kéo thả chúng vào Scene MAP để chơi!",
                    "Tuyệt Vời");
            }
            catch (System.Exception ex)
            {
                EditorUtility.ClearProgressBar();
                Debug.LogError($"[AutoMonsterGenerator] Lỗi: {ex.Message}\n{ex.StackTrace}");
                EditorUtility.DisplayDialog("Có lỗi xảy ra", $"Chi tiết lỗi: {ex.Message}", "Đóng");
            }
        }

        private static void ProcessRegularMonster(string monsterName)
        {
            string spriteDir = $"Assets/Sprites/Nhan/{monsterName}";
            string animDir = $"Assets/Animations/Nhan/{monsterName}";

            if (!Directory.Exists(spriteDir))
            {
                Debug.LogWarning($"[AutoMonsterGenerator] Không tìm thấy thư mục sprite: {spriteDir}");
                return;
            }

            if (!Directory.Exists(animDir))
            {
                Directory.CreateDirectory(animDir);
            }

            // 1. Tạo các Animation Clips
            AnimationClip idleClip = CreateClipFromSpriteSheet(spriteDir, "Idle.png", $"{animDir}/{monsterName}_Idle.anim", true, 8);
            AnimationClip walkClip = CreateClipFromSpriteSheet(spriteDir, "Walk.png", $"{animDir}/{monsterName}_Walk.anim", true, 10);
            if (walkClip == null) walkClip = CreateClipFromSpriteSheet(spriteDir, "walk.png", $"{animDir}/{monsterName}_Walk.anim", true, 10);

            AnimationClip runClip = CreateClipFromSpriteSheet(spriteDir, "Run.png", $"{animDir}/{monsterName}_Run.anim", true, 12);
            AnimationClip attackClip = CreateClipFromSpriteSheet(spriteDir, "Attack_1.png", $"{animDir}/{monsterName}_Attack.anim", false, 10, true);
            AnimationClip hurtClip = CreateClipFromSpriteSheet(spriteDir, "Hurt.png", $"{animDir}/{monsterName}_Hurt.anim", false, 8);
            AnimationClip deadClip = CreateClipFromSpriteSheet(spriteDir, "Dead.png", $"{animDir}/{monsterName}_Dead.anim", false, 8);

            // 2. Tạo Animator Controller
            string controllerPath = $"{animDir}/{monsterName}_Animator.controller";
            AnimatorController controller = CreateEnemyAnimatorController(controllerPath, idleClip, walkClip ?? runClip, attackClip, hurtClip, deadClip);

            // 3. Tạo Prefab hoàn chỉnh
            CreateEnemyPrefab(monsterName, spriteDir, controller);
        }

        private static void ProcessBoss(string bossName)
        {
            string spriteDir = $"Assets/Sprites/Nhan/{bossName}";
            string animDir = $"Assets/Animations/Nhan/{bossName}";

            if (!Directory.Exists(spriteDir))
            {
                Debug.LogWarning($"[AutoMonsterGenerator] Không tìm thấy thư mục sprite: {spriteDir}");
                return;
            }

            if (!Directory.Exists(animDir))
            {
                Directory.CreateDirectory(animDir);
            }

            AnimationClip idleClip = CreateClipFromSpriteSheet(spriteDir, "Idle.png", $"{animDir}/{bossName}_Idle.anim", true, 8);
            AnimationClip walkClip = CreateClipFromSpriteSheet(spriteDir, "Walk.png", $"{animDir}/{bossName}_Walk.anim", true, 10);
            AnimationClip runClip = CreateClipFromSpriteSheet(spriteDir, "Run.png", $"{animDir}/{bossName}_Run.anim", true, 12);
            AnimationClip attackClip = CreateClipFromSpriteSheet(spriteDir, "Attack_1.png", $"{animDir}/{bossName}_Attack.anim", false, 10, true);
            AnimationClip hurtClip = CreateClipFromSpriteSheet(spriteDir, "Hurt.png", $"{animDir}/{bossName}_Hurt.anim", false, 8);
            AnimationClip deadClip = CreateClipFromSpriteSheet(spriteDir, "Dead.png", $"{animDir}/{bossName}_Dead.anim", false, 8);

            string controllerPath = $"{animDir}/{bossName}_Animator.controller";
            AnimatorController controller = CreateEnemyAnimatorController(controllerPath, idleClip, walkClip ?? runClip, attackClip, hurtClip, deadClip);

            CreateBossPrefab(bossName, spriteDir, controller);
        }

        private static AnimationClip CreateClipFromSpriteSheet(string spriteFolder, string fileName, string savePath, bool isLoop, float frameRate, bool addHitboxEvent = false)
        {
            string fullPath = $"{spriteFolder}/{fileName}";
            if (!File.Exists(fullPath))
            {
                // Thử viết thường
                fullPath = $"{spriteFolder}/{fileName.ToLower()}";
                if (!File.Exists(fullPath)) return null;
            }

            // Load toàn bộ sub-sprites đã cắt
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fullPath);
            List<Sprite> sprites = new List<Sprite>();
            foreach (var a in assets)
            {
                if (a is Sprite sp) sprites.Add(sp);
            }

            if (sprites.Count == 0) return null;

            // Sắp xếp theo tên frame (ví dụ: Idle_0, Idle_1...)
            sprites.Sort((a, b) =>
            {
                int numA = ExtractNumber(a.name);
                int numB = ExtractNumber(b.name);
                return numA.CompareTo(numB);
            });

            AnimationClip clip = new AnimationClip();
            clip.frameRate = frameRate;

            EditorCurveBinding binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };

            ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Count];
            for (int i = 0; i < sprites.Count; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe
                {
                    time = i / frameRate,
                    value = sprites[i]
                };
            }

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

            // Cấu hình Loop Time
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = isLoop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            // Gắn Animation Event EnemyTriggerHitbox nếu là đòn đánh
            if (addHitboxEvent)
            {
                float eventTime = Mathf.Max(0.1f, (keyframes.Length / 2f) / frameRate);
                AnimationEvent hitEvent = new AnimationEvent
                {
                    time = eventTime,
                    functionName = "EnemyTriggerHitbox"
                };
                AnimationUtility.SetAnimationEvents(clip, new AnimationEvent[] { hitEvent });
            }

            AssetDatabase.CreateAsset(clip, savePath);
            return clip;
        }

        private static int ExtractNumber(string name)
        {
            Match m = Regex.Match(name, @"\d+$");
            if (m.Success && int.TryParse(m.Value, out int n)) return n;
            return 0;
        }

        private static AnimatorController CreateEnemyAnimatorController(string path, AnimationClip idle, AnimationClip walk, AnimationClip attack, AnimationClip hurt, AnimationClip dead)
        {
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);

            // Add Parameters
            controller.AddParameter("isMoving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("hurt", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("isDead", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            AnimatorState stateIdle = sm.AddState("Idle");
            stateIdle.motion = idle;
            sm.defaultState = stateIdle;

            AnimatorState stateWalk = sm.AddState("Walk");
            stateWalk.motion = walk;

            AnimatorState stateAttack = sm.AddState("Attack");
            stateAttack.motion = attack;

            AnimatorState stateHurt = sm.AddState("Hurt");
            stateHurt.motion = hurt;

            AnimatorState stateDead = sm.AddState("Dead");
            stateDead.motion = dead;

            // 1. Idle <-> Walk
            if (walk != null)
            {
                var transWalk = stateIdle.AddTransition(stateWalk);
                transWalk.hasExitTime = false;
                transWalk.duration = 0f;
                transWalk.AddCondition(AnimatorConditionMode.If, 0, "isMoving");

                var transIdle = stateWalk.AddTransition(stateIdle);
                transIdle.hasExitTime = false;
                transIdle.duration = 0f;
                transIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "isMoving");
            }

            // 2. AnyState -> Attack -> Idle (Bỏ canTransitionToSelf để không khựng)
            if (attack != null)
            {
                var transAtk = sm.AddAnyStateTransition(stateAttack);
                transAtk.hasExitTime = false;
                transAtk.duration = 0f;
                transAtk.canTransitionToSelf = false;
                transAtk.AddCondition(AnimatorConditionMode.If, 0, "attack");

                var transBack = stateAttack.AddTransition(stateIdle);
                transBack.hasExitTime = true;
                transBack.exitTime = 1f;
                transBack.duration = 0f;
            }

            // 3. AnyState -> Hurt -> Idle
            if (hurt != null)
            {
                var transHurt = sm.AddAnyStateTransition(stateHurt);
                transHurt.hasExitTime = false;
                transHurt.duration = 0f;
                transHurt.canTransitionToSelf = false;
                transHurt.AddCondition(AnimatorConditionMode.If, 0, "hurt");

                var transBack = stateHurt.AddTransition(stateIdle);
                transBack.hasExitTime = true;
                transBack.exitTime = 1f;
                transBack.duration = 0f;
            }

            // 4. AnyState -> Dead
            if (dead != null)
            {
                var transDead = sm.AddAnyStateTransition(stateDead);
                transDead.hasExitTime = false;
                transDead.duration = 0f;
                transDead.AddCondition(AnimatorConditionMode.If, 0, "isDead");
            }

            return controller;
        }

        private static void CreateEnemyPrefab(string monsterName, string spriteFolder, RuntimeAnimatorController controller)
        {
            GameObject root = new GameObject(monsterName);
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer != -1) root.layer = enemyLayer;

            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 5;

            // Gán sprite đầu tiên từ Idle
            string idlePath = $"{spriteFolder}/Idle.png";
            if (File.Exists(idlePath))
            {
                Sprite firstSprite = AssetDatabase.LoadAllAssetsAtPath(idlePath).OfType<Sprite>().FirstOrDefault();
                if (firstSprite != null) sr.sprite = firstSprite;
            }

            Animator anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.gravityScale = 1f;

            CapsuleCollider2D col = root.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.8f, 0.8f);

            Nhan.EnemyHealth health = root.AddComponent<Nhan.EnemyHealth>();
            health.maxHealth = 100;

            Nhan.EnemyCombat combat = root.AddComponent<Nhan.EnemyCombat>();
            combat.attackRange = 0.8f;
            combat.damage = 15;
            combat.attackCooldown = 2f;
            combat.attackFreezeTime = 0.5f;
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer != -1) combat.playerLayer = 1 << playerLayer;

            Nhan.EnemyAI ai = root.AddComponent<Nhan.EnemyAI>();
            ai.speed = 2f;
            ai.detectionRange = 5f;
            ai.waypointThreshold = 0.4f;
            ai.leashBuffer = 1.5f;

            Nhan.EnemyHealthBar healthBar = root.AddComponent<Nhan.EnemyHealthBar>();
            healthBar.offset = new Vector3(0f, 1.0f, 0f);

            EnemyItemLoot loot = root.AddComponent<EnemyItemLoot>();
            loot.minDropCount = 1;
            loot.maxDropCount = 2;
            loot.keyDropChance = 0.3f;
            AssignLevel1Items(loot);

            root.AddComponent<Ha.EnemySoundController>();

            // Children
            GameObject attackPoint = new GameObject("AttackPoint");
            attackPoint.transform.SetParent(root.transform);
            attackPoint.transform.localPosition = new Vector3(0.6f, 0f, 0f);
            combat.attackPoint = attackPoint.transform;

            GameObject patrolA = new GameObject("PatrolA");
            patrolA.transform.SetParent(root.transform);
            patrolA.transform.localPosition = new Vector3(-4f, 0f, 0f);
            ai.pointA = patrolA.transform;

            GameObject patrolB = new GameObject("PatrolB");
            patrolB.transform.SetParent(root.transform);
            patrolB.transform.localPosition = new Vector3(4f, 0f, 0f);
            ai.pointB = patrolB.transform;

            // HealthBar Canvas
            BuildHealthBarUI(root, healthBar, 1.0f, new Vector2(100f, 16f), 0.01f);

            // Save Prefab
            string prefabsDir = "Assets/Prefabs/Final";
            if (!Directory.Exists(prefabsDir)) Directory.CreateDirectory(prefabsDir);
            string prefabPath = $"{prefabsDir}/{monsterName}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            DestroyImmediate(root);
        }

        private static void CreateBossPrefab(string bossName, string spriteFolder, RuntimeAnimatorController controller)
        {
            GameObject bossRoot = new GameObject(bossName);
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer != -1) bossRoot.layer = enemyLayer;

            SpriteRenderer sr = bossRoot.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 5;

            string idlePath = $"{spriteFolder}/Idle.png";
            if (File.Exists(idlePath))
            {
                Sprite firstSprite = AssetDatabase.LoadAllAssetsAtPath(idlePath).OfType<Sprite>().FirstOrDefault();
                if (firstSprite != null) sr.sprite = firstSprite;
            }

            Animator anim = bossRoot.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;

            Rigidbody2D rb = bossRoot.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.gravityScale = 1f;

            CapsuleCollider2D col = bossRoot.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(1.2f, 2.5f);

            BossHealth health = bossRoot.AddComponent<BossHealth>();
            health.maxHealth = 500;

            BossCombat combat = bossRoot.AddComponent<BossCombat>();
            combat.attackRange = 15f;
            combat.attackCooldown = 3f;

            BossAI ai = bossRoot.AddComponent<BossAI>();
            ai.detectionRange = 25f;
            ai.bgmTriggerRange = 35f;

            BossHealthBar healthBar = bossRoot.AddComponent<BossHealthBar>();
            healthBar.offset = new Vector3(0f, 2.5f, 0f);

            bossRoot.AddComponent<Ha.BossSoundController>();

            GameObject firePoint = new GameObject("FirePoint");
            firePoint.transform.SetParent(bossRoot.transform);
            firePoint.transform.localPosition = new Vector3(1f, 0.5f, 0f);
            combat.firePoint = firePoint.transform;

            GameObject attackPoint = new GameObject("AttackPoint");
            attackPoint.transform.SetParent(bossRoot.transform);
            attackPoint.transform.localPosition = new Vector3(1.2f, 0f, 0f);

            BuildBossHealthBarUI(bossRoot, healthBar, 2.5f, new Vector2(160f, 20f), 0.015f);

            string prefabsDir = "Assets/Prefabs/Final";
            if (!Directory.Exists(prefabsDir)) Directory.CreateDirectory(prefabsDir);
            string prefabPath = $"{prefabsDir}/{bossName}.prefab";
            PrefabUtility.SaveAsPrefabAsset(bossRoot, prefabPath);
            DestroyImmediate(bossRoot);
        }

        private static void BuildHealthBarUI(GameObject parent, Nhan.EnemyHealthBar healthBar, float posY, Vector2 size, float scale)
        {
            GameObject canvasGO = new GameObject("EnemyHealthBarCanvas");
            canvasGO.transform.SetParent(parent.transform);
            canvasGO.transform.localPosition = new Vector3(0f, posY, 0f);
            canvasGO.transform.localScale = new Vector3(scale, scale, scale);
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer != -1) canvasGO.layer = enemyLayer;

            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform canvasRect = canvasGO.GetComponent<RectTransform>();
            canvasRect.sizeDelta = size;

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

            healthBar.healthBarCanvas = canvas;
            healthBar.fillImage = fillImg;
        }

        private static void BuildBossHealthBarUI(GameObject parent, BossHealthBar healthBar, float posY, Vector2 size, float scale)
        {
            GameObject canvasGO = new GameObject("BossHealthBarCanvas");
            canvasGO.transform.SetParent(parent.transform);
            canvasGO.transform.localPosition = new Vector3(0f, posY, 0f);
            canvasGO.transform.localScale = new Vector3(scale, scale, scale);
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer != -1) canvasGO.layer = enemyLayer;

            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform canvasRect = canvasGO.GetComponent<RectTransform>();
            canvasRect.sizeDelta = size;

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

            healthBar.healthBarCanvas = canvas;
            healthBar.fillImage = fillImg;
        }

        private static void AssignLevel1Items(EnemyItemLoot loot)
        {
            if (loot == null) return;
            loot.level1Items = new List<ItemData>();
            string[] guids = new string[]
            {
                "57af15d7fcc235d4d84e25fe5845b5dd", // Armor_Lv1
                "87cadc86d0dd18e429d00aaa30ec9b73", // Bow_Lv1
                "faa6aa5f260421d4e94cfe478382a8a8", // Staff_Lv1
                "528e77b32fba64c4592a3869a6922a94"  // Sword_Lv1
            };

            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(path))
                {
                    ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
                    if (item != null) loot.level1Items.Add(item);
                }
            }
        }
    }
}
#endif
