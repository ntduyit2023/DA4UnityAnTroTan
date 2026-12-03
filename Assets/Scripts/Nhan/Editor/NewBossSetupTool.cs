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
    public class NewBossSetupTool : EditorWindow
    {
        [Header("=== Cấu Hình Chỉ Số newBoss ===")]
        private int bossHealth = 600;
        private int bossDamage = 50;
        private float bossAttackRange = 2.2f;
        private float bossAttackCooldown = 2.5f;
        private float bossFreezeTime = 0.7f;
        private float bossMoveSpeed = 2.8f;
        private float bossDetectionRange = 10f;
        private float patrolDistance = 6f;

        [Header("=== Độ Cao Nhảy (Jump Height) ===")]
        private float bossJumpForce = 11f; // Độ cao nhảy (càng lớn Boss nhảy càng cao)
        private float bossJumpInterval = 0.9f;

        private Vector2 scrollPos;

        [MenuItem("Tools/Game/👑 Cấu Hình newBoss (Nhảy Patrol + Attack_3 + Dame Khủng)")]
        public static void ShowWindow()
        {
            var win = GetWindow<NewBossSetupTool>("Cấu Hình newBoss");
            win.minSize = new Vector2(450, 600);
            win.Show();
        }

        void OnGUI()
        {
            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
            GUILayout.Space(10);

            GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleCenter
            };
            titleStyle.normal.textColor = new Color(1f, 0.4f, 0.2f);
            EditorGUILayout.LabelField("👑 THIẾT LẬP newBoss CHUYÊN BIỆT 👑", titleStyle);
            EditorGUILayout.HelpBox(
                "Yêu cầu:\n" +
                "1. Sử dụng sprites Jump thay cho Walk (Boss nhảy qua lại 2 điểm Patrol A & B).\n" +
                "2. Animation Attack sử dụng sprites Attack_3 mạnh mẽ.\n" +
                "3. Tăng tầm đánh (Attack Range) & Tăng Sát thương (Damage) cực cao.\n" +
                "4. Tùy chỉnh ĐỘ CAO NHẢY theo ý muốn (Boss bay cao lượn không trung).",
                MessageType.Info);

            GUILayout.Space(10);

            // 1. Chỉ số chiến đấu
            EditorGUILayout.LabelField("1. Chỉ Số Chiến Đấu & Tầm Đánh", EditorStyles.boldLabel);
            bossDamage = EditorGUILayout.IntField("Sát thương đòn đánh (Damage):", bossDamage);
            bossAttackRange = EditorGUILayout.FloatField("Tầm đánh rộng (Attack Range):", bossAttackRange);
            bossHealth = EditorGUILayout.IntField("Máu tối đa của Boss (HP):", bossHealth);
            bossAttackCooldown = EditorGUILayout.FloatField("Thời gian hồi đòn đánh (s):", bossAttackCooldown);
            bossFreezeTime = EditorGUILayout.FloatField("Thời gian đứng vung đòn (s):", bossFreezeTime);

            GUILayout.Space(10);

            // 2. Di chuyển & Độ cao nhảy
            EditorGUILayout.LabelField("2. Di Chuyển Bằng Động Tác Nhảy (Jump)", EditorStyles.boldLabel);
            bossJumpForce = EditorGUILayout.Slider("🚀 ĐỘ CAO NHẢY (Jump Force):", bossJumpForce, 6f, 22f);
            bossJumpInterval = EditorGUILayout.Slider("⏱️ Nhịp nhảy (Thời gian giữa 2 bước):", bossJumpInterval, 0.4f, 2.0f);
            bossMoveSpeed = EditorGUILayout.FloatField("Tốc độ bay tới trước (Speed):", bossMoveSpeed);
            bossDetectionRange = EditorGUILayout.FloatField("Tầm phát hiện Player:", bossDetectionRange);
            patrolDistance = EditorGUILayout.FloatField("Khoảng cách điểm Patrol A & B (m):", patrolDistance);

            GUILayout.Space(20);

            // NÚT 1: CẬP NHẬT TRỰC TIẾP GAMEOBJECT ĐANG CHỌN TRONG HIERARCHY
            GUI.backgroundColor = new Color(0.3f, 0.8f, 1f);
            if (GUILayout.Button("🔄 CẬP NHẬT GAMEOBJECT 'newBoss' ĐANG CÓ TRÊN SCENE", GUILayout.Height(42)))
            {
                ApplyToSceneObject();
            }

            GUILayout.Space(10);

            // NÚT 2: TỰ TẠO LẠI TOÀN BỘ (ANIMATIONS + PREFAB CHUẨN)
            GUI.backgroundColor = new Color(1f, 0.5f, 0.2f);
            if (GUILayout.Button("⚡ TỰ ĐỘNG TẠO MỚI TOÀN BỘ ANIMATION & PREFAB FINAL ⚡", GUILayout.Height(45)))
            {
                BuildEverythingFromScratch();
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Space(15);
            EditorGUILayout.EndScrollView();
        }

        private void ApplyToSceneObject()
        {
            GameObject target = Selection.activeGameObject;
            if (target == null || (!target.name.ToLower().Contains("newboss") && !target.name.ToLower().Contains("boss")))
            {
                // Thử tìm trong Scene
                target = GameObject.Find("newBoss");
            }

            if (target == null)
            {
                EditorUtility.DisplayDialog("Chưa tìm thấy newBoss",
                    "Vui lòng click chọn GameObject 'newBoss' trong cửa sổ Hierarchy trước khi nhấn nút này!", "Đã Hiểu");
                return;
            }

            // 1. Tạo Animations & Controller chuẩn
            var controller = BuildAnimationsAndController();

            // 2. Gán vào target
            SetupComponentsOnGameObject(target, controller);

            Selection.activeGameObject = target;
            EditorUtility.DisplayDialog("Hoàn tất!",
                $"Đã cập nhật thành công GameObject '{target.name}' trong Scene:\n" +
                $"- Động tác Walk đổi sang JUMP (15 frames)\n" +
                $"- Độ cao nhảy bật lên trời (Jump Force): {bossJumpForce}\n" +
                $"- Đòn đánh Attack đổi sang ATTACK_3\n" +
                $"- Tầm đánh: {bossAttackRange}m | Damage: {bossDamage}\n" +
                $"- Đã tạo PatrolA (-{patrolDistance}m) & PatrolB (+{patrolDistance}m)!", "OK");
        }

        private void BuildEverythingFromScratch()
        {
            var controller = BuildAnimationsAndController();
            string spriteDir = "Assets/Sprites/Nhan/newBoss";

            GameObject root = new GameObject("newBoss");
            SetupComponentsOnGameObject(root, controller);

            // Gán Sprite đầu tiên
            string idlePath = $"{spriteDir}/Idle.png";
            if (File.Exists(idlePath))
            {
                Sprite sp = AssetDatabase.LoadAllAssetsAtPath(idlePath).OfType<Sprite>().FirstOrDefault();
                if (sp != null) root.GetComponent<SpriteRenderer>().sprite = sp;
            }

            // Lưu thành Prefab
            string prefabsDir = "Assets/Prefabs/Final";
            if (!Directory.Exists(prefabsDir)) Directory.CreateDirectory(prefabsDir);
            string prefabPath = $"{prefabsDir}/newBoss.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

            // Đặt vào giữa Scene
            if (SceneView.lastActiveSceneView != null)
            {
                root.transform.position = (Vector2)SceneView.lastActiveSceneView.pivot;
            }
            Selection.activeGameObject = root;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("Thành Công Rực Rỡ!",
                $"Đã tạo hoàn chỉnh newBoss và lưu thành Prefab tại '{prefabPath}'!\n" +
                $"Bạn có thể kéo ra Scene MAP và chơi thử ngay lập tức!", "Tuyệt Vời");
        }

        private AnimatorController BuildAnimationsAndController()
        {
            string spriteDir = "Assets/Sprites/Nhan/newBoss";
            string animDir = "Assets/Animations/Nhan/newBoss";

            if (!Directory.Exists(animDir)) Directory.CreateDirectory(animDir);

            // 1. Clip Jump (Thay thế cho Walk) - Loop Time = true
            AnimationClip jumpWalkClip = CreateClipFromSprites(spriteDir, "Jump.png", $"{animDir}/newBoss_JumpWalk.anim", true, 12, false);

            // 2. Clip Attack 3 (Thay thế cho Attack cũ) - Loop Time = false, có Hitbox Event
            AnimationClip attack3Clip = CreateClipFromSprites(spriteDir, "Attack_3.png", $"{animDir}/newBoss_Attack3.anim", false, 10, true);

            // 3. Clip Idle, Hurt, Dead
            AnimationClip idleClip = CreateClipFromSprites(spriteDir, "Idle.png", $"{animDir}/newBoss_Idle.anim", true, 8, false);
            AnimationClip hurtClip = CreateClipFromSprites(spriteDir, "Hurt.png", $"{animDir}/newBoss_Hurt.anim", false, 8, false);
            AnimationClip deadClip = CreateClipFromSprites(spriteDir, "Dead.png", $"{animDir}/newBoss_Dead.anim", false, 8, false);

            // 4. Tạo Animator Controller
            string controllerPath = $"{animDir}/newBoss_Animator.controller";
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

            controller.AddParameter("isMoving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("hurt", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("isDead", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            // States
            AnimatorState stateIdle = sm.AddState("Idle");
            stateIdle.motion = idleClip;
            sm.defaultState = stateIdle;

            // State Walk dùng chính Clip Jump!
            AnimatorState stateWalk = sm.AddState("Jump_Walk");
            stateWalk.motion = jumpWalkClip;

            // State Attack dùng Attack 3!
            AnimatorState stateAttack = sm.AddState("Attack_3");
            stateAttack.motion = attack3Clip;

            AnimatorState stateHurt = sm.AddState("Hurt");
            stateHurt.motion = hurtClip;

            AnimatorState stateDead = sm.AddState("Dead");
            stateDead.motion = deadClip;

            // Transitions
            // Idle <-> Walk (Jump)
            var transWalk = stateIdle.AddTransition(stateWalk);
            transWalk.hasExitTime = false;
            transWalk.duration = 0f;
            transWalk.AddCondition(AnimatorConditionMode.If, 0, "isMoving");

            var transIdle = stateWalk.AddTransition(stateIdle);
            transIdle.hasExitTime = false;
            transIdle.duration = 0f;
            transIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "isMoving");

            // Any State -> Attack 3 (Can Transition To Self = false)
            var transAtk = sm.AddAnyStateTransition(stateAttack);
            transAtk.hasExitTime = false;
            transAtk.duration = 0f;
            transAtk.canTransitionToSelf = false;
            transAtk.AddCondition(AnimatorConditionMode.If, 0, "attack");

            var transAtkBack = stateAttack.AddTransition(stateIdle);
            transAtkBack.hasExitTime = true;
            transAtkBack.exitTime = 1f;
            transAtkBack.duration = 0f;

            // Any State -> Hurt
            var transHurt = sm.AddAnyStateTransition(stateHurt);
            transHurt.hasExitTime = false;
            transHurt.duration = 0f;
            transHurt.canTransitionToSelf = false;
            transHurt.AddCondition(AnimatorConditionMode.If, 0, "hurt");

            var transHurtBack = stateHurt.AddTransition(stateIdle);
            transHurtBack.hasExitTime = true;
            transHurtBack.exitTime = 1f;
            transHurtBack.duration = 0f;

            // Any State -> Dead
            var transDead = sm.AddAnyStateTransition(stateDead);
            transDead.hasExitTime = false;
            transDead.duration = 0f;
            transDead.AddCondition(AnimatorConditionMode.If, 0, "isDead");

            return controller;
        }

        private void SetupComponentsOnGameObject(GameObject go, RuntimeAnimatorController controller)
        {
            Undo.RegisterCompleteObjectUndo(go, "Setup newBoss");

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer != -1) go.layer = enemyLayer;

            // SpriteRenderer
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 5;

            // Animator
            Animator anim = go.GetComponent<Animator>();
            if (anim == null) anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;

            // Rigidbody2D
            Rigidbody2D rb = go.GetComponent<Rigidbody2D>();
            if (rb == null) rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.gravityScale = 1f;

            // CapsuleCollider2D
            CapsuleCollider2D col = go.GetComponent<CapsuleCollider2D>();
            if (col == null) col = go.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(1.4f, 2.6f);
            col.offset = new Vector2(0f, 0f);

            // EnemyHealth (Máu Boss)
            Nhan.EnemyHealth health = go.GetComponent<Nhan.EnemyHealth>();
            if (health == null) health = go.AddComponent<Nhan.EnemyHealth>();
            health.maxHealth = bossHealth;

            // EnemyCombat (Tầm đánh & Dame to)
            Nhan.EnemyCombat combat = go.GetComponent<Nhan.EnemyCombat>();
            if (combat == null) combat = go.AddComponent<Nhan.EnemyCombat>();
            combat.attackRange = bossAttackRange;
            combat.damage = bossDamage;
            combat.attackCooldown = bossAttackCooldown;
            combat.attackFreezeTime = bossFreezeTime;
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer != -1) combat.playerLayer = 1 << playerLayer;

            // EnemyAI (Nhảy tuần tra giữa PatrolA & PatrolB)
            Nhan.EnemyAI ai = go.GetComponent<Nhan.EnemyAI>();
            if (ai == null) ai = go.AddComponent<Nhan.EnemyAI>();
            ai.speed = bossMoveSpeed;
            ai.detectionRange = bossDetectionRange;
            ai.waypointThreshold = 0.5f;
            ai.leashBuffer = 2.0f;

            // EnemyHealthBar
            Nhan.EnemyHealthBar healthBar = go.GetComponent<Nhan.EnemyHealthBar>();
            if (healthBar == null) healthBar = go.AddComponent<Nhan.EnemyHealthBar>();
            healthBar.offset = new Vector3(0f, 2.5f, 0f);

            // BossJumpMovement: Giúp Boss thực sự bật nhảy vút lên cao trong không gian
            BossJumpMovement jumpMove = go.GetComponent<BossJumpMovement>();
            if (jumpMove == null) jumpMove = go.AddComponent<BossJumpMovement>();
            jumpMove.jumpForce = bossJumpForce;
            jumpMove.jumpInterval = bossJumpInterval;
            jumpMove.jumpGravity = 2.5f;

            if (go.GetComponent<EnemyItemLoot>() == null) go.AddComponent<EnemyItemLoot>();
            if (go.GetComponent<Ha.EnemySoundController>() == null) go.AddComponent<Ha.EnemySoundController>();

            // Tạo hoặc cập nhật AttackPoint
            Transform attackPointTrans = go.transform.Find("AttackPoint");
            if (attackPointTrans == null)
            {
                GameObject ap = new GameObject("AttackPoint");
                ap.transform.SetParent(go.transform);
                attackPointTrans = ap.transform;
            }
            attackPointTrans.localPosition = new Vector3(bossAttackRange * 0.7f, 0f, 0f);
            combat.attackPoint = attackPointTrans;

            // Tạo hoặc cập nhật PatrolA
            Transform patrolATrans = go.transform.Find("PatrolA");
            if (patrolATrans == null)
            {
                GameObject pA = new GameObject("PatrolA");
                pA.transform.SetParent(go.transform);
                patrolATrans = pA.transform;
            }
            patrolATrans.localPosition = new Vector3(-patrolDistance, 0f, 0f);
            ai.pointA = patrolATrans;

            // Tạo hoặc cập nhật PatrolB
            Transform patrolBTrans = go.transform.Find("PatrolB");
            if (patrolBTrans == null)
            {
                GameObject pB = new GameObject("PatrolB");
                pB.transform.SetParent(go.transform);
                patrolBTrans = pB.transform;
            }
            patrolBTrans.localPosition = new Vector3(patrolDistance, 0f, 0f);
            ai.pointB = patrolBTrans;

            // Tạo hoặc cập nhật Canvas thanh máu World Space
            Transform canvasTrans = go.transform.Find("EnemyHealthBarCanvas");
            if (canvasTrans == null)
            {
                BuildBossHealthBarCanvas(go, healthBar);
            }
            else
            {
                healthBar.healthBarCanvas = canvasTrans.GetComponent<Canvas>();
                Transform fillTrans = canvasTrans.Find("HPFill");
                if (fillTrans != null) healthBar.fillImage = fillTrans.GetComponent<Image>();
            }
        }

        private static void BuildBossHealthBarCanvas(GameObject parent, Nhan.EnemyHealthBar healthBar)
        {
            GameObject canvasGO = new GameObject("EnemyHealthBarCanvas");
            canvasGO.transform.SetParent(parent.transform);
            canvasGO.transform.localPosition = new Vector3(0f, 2.5f, 0f);
            canvasGO.transform.localScale = new Vector3(0.015f, 0.015f, 0.015f);

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer != -1) canvasGO.layer = enemyLayer;

            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform canvasRect = canvasGO.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(160f, 22f);

            // Nền đen
            GameObject bgGO = new GameObject("HPBackground");
            bgGO.transform.SetParent(canvasGO.transform);
            bgGO.transform.localPosition = Vector3.zero;
            bgGO.transform.localScale = Vector3.one;
            RectTransform bgRect = bgGO.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;
            Image bgImg = bgGO.AddComponent<Image>();
            bgImg.color = new Color(0f, 0f, 0f, 0.85f);

            // Thanh đỏ máu Boss
            GameObject fillGO = new GameObject("HPFill");
            fillGO.transform.SetParent(canvasGO.transform);
            fillGO.transform.localPosition = Vector3.zero;
            fillGO.transform.localScale = Vector3.one;
            RectTransform fillRect = fillGO.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.sizeDelta = Vector2.zero;
            Image fillImg = fillGO.AddComponent<Image>();
            fillImg.color = new Color(0.9f, 0.15f, 0.15f, 1f);
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 1f;

            healthBar.healthBarCanvas = canvas;
            healthBar.fillImage = fillImg;
        }

        private static AnimationClip CreateClipFromSprites(string spriteFolder, string fileName, string savePath, bool isLoop, float frameRate, bool addHitboxEvent)
        {
            string fullPath = $"{spriteFolder}/{fileName}";
            if (!File.Exists(fullPath))
            {
                Debug.LogWarning($"[NewBossSetupTool] Không tìm thấy file: {fullPath}");
                return null;
            }

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fullPath);
            List<Sprite> sprites = new List<Sprite>();
            foreach (var a in assets)
            {
                if (a is Sprite sp) sprites.Add(sp);
            }

            if (sprites.Count == 0) return null;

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

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = isLoop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (addHitboxEvent)
            {
                // Đặt event ở khoảng 60% thời lượng clip (thời điểm chém trúng)
                float eventTime = Mathf.Max(0.1f, (keyframes.Length * 0.6f) / frameRate);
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
    }
}
#endif
