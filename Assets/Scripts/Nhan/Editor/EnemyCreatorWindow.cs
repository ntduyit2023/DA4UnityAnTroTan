#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using Game.InventorySystem;

namespace Nhan.EditorTools
{
    public class EnemyCreatorWindow : EditorWindow
    {
        public enum MonsterType
        {
            NormalEnemy_Slime,
            Boss
        }

        private MonsterType monsterType = MonsterType.NormalEnemy_Slime;
        private string monsterName = "Blue_Slime";
        private Sprite defaultSprite;
        private RuntimeAnimatorController animatorController;

        // Chỉ số Quái thường
        private int maxHealth = 100;
        private int damage = 15;
        private float moveSpeed = 2f;
        private float attackRange = 0.8f;
        private float detectionRange = 5f;
        private float patrolDistance = 4f;

        // Chỉ số Boss
        private int bossHealth = 500;
        private float bossAttackRange = 15f;
        private float bossDetectionRange = 25f;

        private Vector2 scrollPos;

        [MenuItem("Tools/Game/Trình Tạo Quái Vật (Slime, Enemy, Boss)")]
        public static void ShowWindow()
        {
            var window = GetWindow<EnemyCreatorWindow>("Tạo Quái Vật Chuẩn");
            window.minSize = new Vector2(420, 520);
            window.Show();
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
            titleStyle.normal.textColor = new Color(0.2f, 0.8f, 1f);
            EditorGUILayout.LabelField("⚡ TRÌNH TẠO QUÁI VẬT TỰ ĐỘNG ⚡", titleStyle);
            EditorGUILayout.HelpBox("Công cụ này tự động liên kết các Script chuẩn nhất (thư mục Nhan/Enemy hoặc Nhan/Boss), tránh hoàn toàn lỗi xung đột namespace giữa các folder khác nhau.", MessageType.Info);
            GUILayout.Space(10);

            // 1. Phân loại
            EditorGUILayout.LabelField("1. Phân loại quái", EditorStyles.boldLabel);
            monsterType = (MonsterType)EditorGUILayout.EnumPopup("Loại đối tượng:", monsterType);
            monsterName = EditorGUILayout.TextField("Tên GameObject:", monsterName);

            GUILayout.Space(10);

            // 2. Hình ảnh & Animation
            EditorGUILayout.LabelField("2. Hình ảnh & Animation", EditorStyles.boldLabel);
            defaultSprite = (Sprite)EditorGUILayout.ObjectField("Sprite hiển thị đầu:", defaultSprite, typeof(Sprite), false);
            animatorController = (RuntimeAnimatorController)EditorGUILayout.ObjectField("Animator Controller:", animatorController, typeof(RuntimeAnimatorController), false);

            GUILayout.Space(10);

            // 3. Thông số chiến đấu
            if (monsterType == MonsterType.NormalEnemy_Slime)
            {
                EditorGUILayout.LabelField("3. Chỉ số Quái Thường (Slime / Melee)", EditorStyles.boldLabel);
                maxHealth = EditorGUILayout.IntField("Máu tối đa (HP):", maxHealth);
                damage = EditorGUILayout.IntField("Sát thương (Damage):", damage);
                moveSpeed = EditorGUILayout.FloatField("Tốc độ chạy:", moveSpeed);
                attackRange = EditorGUILayout.FloatField("Tầm đánh:", attackRange);
                detectionRange = EditorGUILayout.FloatField("Tầm phát hiện Player:", detectionRange);
                patrolDistance = EditorGUILayout.FloatField("Khoảng cách tuần tra (Patrol):", patrolDistance);
            }
            else
            {
                EditorGUILayout.LabelField("3. Chỉ số Boss", EditorStyles.boldLabel);
                bossHealth = EditorGUILayout.IntField("Máu Boss (HP):", bossHealth);
                bossAttackRange = EditorGUILayout.FloatField("Tầm đánh của Boss:", bossAttackRange);
                bossDetectionRange = EditorGUILayout.FloatField("Tầm phát hiện Player:", bossDetectionRange);
            }

            GUILayout.Space(20);

            // 4. Nút bấm tạo
            GUI.backgroundColor = new Color(0.2f, 0.9f, 0.4f);
            if (GUILayout.Button("👉 TẠO QUÁI VẬT NGAY (TỰ ĐỘNG WIRE TOÀN BỘ) 👈", GUILayout.Height(40)))
            {
                if (monsterType == MonsterType.NormalEnemy_Slime)
                {
                    BuildNormalEnemy();
                }
                else
                {
                    BuildBoss();
                }
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Space(10);
            EditorGUILayout.EndScrollView();
        }

        private void BuildNormalEnemy()
        {
            // 1. Root
            GameObject root = new GameObject(string.IsNullOrEmpty(monsterName) ? "New_Enemy" : monsterName);
            Undo.RegisterCreatedObjectUndo(root, "Create Normal Enemy");

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer != -1) root.layer = enemyLayer;

            // 2. Renderer & Animator
            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 5;
            if (defaultSprite != null) sr.sprite = defaultSprite;

            Animator anim = root.AddComponent<Animator>();
            if (animatorController != null) anim.runtimeAnimatorController = animatorController;

            // 3. Vật lý
            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.gravityScale = 1f;

            CapsuleCollider2D col = root.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.8f, 0.8f);

            // 4. Scripts chuẩn thư mục Nhan
            Nhan.EnemyHealth health = root.AddComponent<Nhan.EnemyHealth>();
            health.maxHealth = maxHealth;

            Nhan.EnemyCombat combat = root.AddComponent<Nhan.EnemyCombat>();
            combat.attackRange = attackRange;
            combat.damage = damage;
            combat.attackCooldown = 2f;
            combat.attackFreezeTime = 0.5f;
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer != -1) combat.playerLayer = 1 << playerLayer;

            Nhan.EnemyAI ai = root.AddComponent<Nhan.EnemyAI>();
            ai.speed = moveSpeed;
            ai.detectionRange = detectionRange;
            ai.waypointThreshold = 0.4f;
            ai.leashBuffer = 1.5f;

            Nhan.EnemyHealthBar healthBar = root.AddComponent<Nhan.EnemyHealthBar>();
            healthBar.offset = new Vector3(0f, 1.0f, 0f);

            root.AddComponent<EnemyItemLoot>();
            root.AddComponent<Ha.EnemySoundController>();

            // 5. Children: AttackPoint, PatrolA, PatrolB
            GameObject attackPoint = new GameObject("AttackPoint");
            attackPoint.transform.SetParent(root.transform);
            attackPoint.transform.localPosition = new Vector3(attackRange * 0.8f, 0f, 0f);
            combat.attackPoint = attackPoint.transform;

            GameObject patrolA = new GameObject("PatrolA");
            patrolA.transform.SetParent(root.transform);
            patrolA.transform.localPosition = new Vector3(-patrolDistance, 0f, 0f);
            ai.pointA = patrolA.transform;

            GameObject patrolB = new GameObject("PatrolB");
            patrolB.transform.SetParent(root.transform);
            patrolB.transform.localPosition = new Vector3(patrolDistance, 0f, 0f);
            ai.pointB = patrolB.transform;

            // 6. Canvas HealthBar
            CreateHealthBarCanvas(root, healthBar, 1.0f, new Vector2(100f, 16f), 0.01f);

            PlaceAtSceneCenter(root);
            Selection.activeGameObject = root;
            Debug.Log($"<color=cyan>[EnemyCreatorWindow]</color> Đã tạo thành công quái: <b>{root.name}</b>!");
        }

        private void BuildBoss()
        {
            GameObject bossRoot = new GameObject(string.IsNullOrEmpty(monsterName) ? "New_Boss" : monsterName);
            Undo.RegisterCreatedObjectUndo(bossRoot, "Create Boss");

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer != -1) bossRoot.layer = enemyLayer;

            SpriteRenderer sr = bossRoot.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 5;
            if (defaultSprite != null) sr.sprite = defaultSprite;

            Animator anim = bossRoot.AddComponent<Animator>();
            if (animatorController != null) anim.runtimeAnimatorController = animatorController;

            Rigidbody2D rb = bossRoot.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.gravityScale = 1f;

            CapsuleCollider2D col = bossRoot.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(1.2f, 2.5f);

            // Script Boss chuẩn
            BossHealth health = bossRoot.AddComponent<BossHealth>();
            health.maxHealth = bossHealth;

            BossCombat combat = bossRoot.AddComponent<BossCombat>();
            combat.attackRange = bossAttackRange;
            combat.attackCooldown = 3f;

            BossAI ai = bossRoot.AddComponent<BossAI>();
            ai.detectionRange = bossDetectionRange;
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

            // Canvas Boss HealthBar
            CreateBossHealthBarCanvas(bossRoot, healthBar, 2.5f, new Vector2(160f, 20f), 0.015f);

            PlaceAtSceneCenter(bossRoot);
            Selection.activeGameObject = bossRoot;
            Debug.Log($"<color=cyan>[EnemyCreatorWindow]</color> Đã tạo thành công Boss: <b>{bossRoot.name}</b>!");
        }

        private void CreateHealthBarCanvas(GameObject parent, Nhan.EnemyHealthBar healthBar, float posY, Vector2 size, float scale)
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
            bgImg.color = new Color(0f, 0f, 0f, 0.75f);

            // Fill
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

        private void CreateBossHealthBarCanvas(GameObject parent, BossHealthBar healthBar, float posY, Vector2 size, float scale)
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

        private void PlaceAtSceneCenter(GameObject go)
        {
            if (SceneView.lastActiveSceneView != null)
            {
                go.transform.position = (Vector2)SceneView.lastActiveSceneView.pivot;
            }
        }
    }
}
#endif
