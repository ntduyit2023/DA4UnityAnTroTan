using UnityEngine;
using System.Collections;

namespace Duy
{
    /// <summary>
    /// ====================================================================================
    /// SCRIPT HIỆU ỨNG SKILL DÍNH LÊN QUÁI VẬT (SKILL EFFECT ON HIT)
    /// ====================================================================================
    /// Khi quái bị đạn/skill trúng, script này sẽ:
    /// 1. Tạo một sprite hiệu ứng bám vào quái (child transform)
    /// 2. Hiệu ứng mờ dần (fade out) theo thời gian
    /// 3. Tự hủy khi kết thúc vòng đời
    ///
    /// CÁCH DÙNG: Gọi hàm static SpawnEffect() từ bất kỳ đâu khi đạn trúng quái.
    /// Không cần gắn sẵn lên GameObject nào — script tự tạo và tự dọn rác.
    /// ====================================================================================
    /// </summary>
    public class SkillEffectOnHit : MonoBehaviour
    {
        [Header("=== THỜI GIAN HIỆU ỨNG ===")]
        [Tooltip("Tổng thời gian hiệu ứng tồn tại trên quái (giây)")]
        public float effectDuration = 0.8f; // Rút ngắn thời gian để gọn gàng hơn

        [Tooltip("Chờ bao lâu (giây) trước khi bắt đầu mờ dần")]
        public float fadeDelay = 0.1f;

        [Header("=== HÌNH ẢNH ===")]
        [Tooltip("Kích thước hiệu ứng tối đa (scale)")]
        public float effectScale = 1.0f; // Để to rõ hơn

        [Tooltip("Offset Y so với tâm quái (kéo lên trên ngực/đầu)")]
        public float effectOffsetY = 0.5f;

        [Tooltip("Có hiệu ứng Pop (giật to lên lúc mới xuất hiện) hay không?")]
        public bool usePopEffect = true;

        // ─── Component nội bộ ──────────────────────────────────────────────
        private SpriteRenderer sr;
        private float fadeDuration;
        
        // Hoạt ảnh
        private Sprite[] animSprites;
        private float fps = 12f;
        private bool followsTarget;
        private SpriteRenderer targetBody;
        private bool centerOnBody;

        public static bool IsTargetDead(Transform target)
        {
            if (target == null) return true;

            // 1. Quái thường Nhan
            var nhanHealth = target.GetComponent<Nhan.EnemyHealth>() ?? target.GetComponentInParent<Nhan.EnemyHealth>();
            if (nhanHealth != null && (nhanHealth.IsDead || nhanHealth.CurrentHealth <= 0)) return true;

            // 1.5. Quái thường Dat
            var datHealth = target.GetComponent<Dat.EnemyHealth>() ?? target.GetComponentInParent<Dat.EnemyHealth>();
            if (datHealth != null && datHealth.IsDead) return true;

            // 2. Boss Global / Nhan
            var globalBoss = target.GetComponent<global::BossHealth>() ?? target.GetComponentInParent<global::BossHealth>();
            if (globalBoss != null && (globalBoss.isDead || globalBoss.CurrentHealth <= 0)) return true;

            // 2.5. Boss Dat
            var datBoss = target.GetComponent<Dat.BossHealth>() ?? target.GetComponentInParent<Dat.BossHealth>();
            if (datBoss != null && (datBoss.isDead || datBoss.CurrentHealth <= 0)) return true;

            return false;
        }

        /// <summary>
        /// HÀM STATIC CHÍNH — Gọi từ bất kỳ đâu để spawn hiệu ứng lên quái.
        /// Hỗ trợ mảng Sprite[] để làm hoạt hình (Animation).
        /// </summary>
        public static SkillEffectOnHit SpawnEffect(
            Transform target,
            Sprite[] effectSprites,
            float duration = 0.8f,
            float scale = 1.0f,
            float offsetY = 0.5f,
            float animationFps = 12f, string channel = null, bool centerOnBody = false, bool allowDeathImpact = false)
        {
            if (target == null || effectSprites == null || effectSprites.Length == 0 || (!allowDeathImpact && IsTargetDead(target)))
            {
                return null;
            }

            // Dọn dẹp hiệu ứng cũ cùng loại trên quái (nếu có) để làm mới thời gian và tránh đè nhiều lớp sprite
            string effectName = channel ?? ("SkillEffect_" + effectSprites[0].name);
            Transform existingEffect = target.Find(effectName);
            if (existingEffect != null)
            {
                existingEffect.gameObject.SetActive(false);
                Destroy(existingEffect.gameObject);
            }

            GameObject effectObj = new GameObject(effectName);
            effectObj.transform.SetParent(target, false);
            effectObj.transform.localPosition = new Vector3(0f, offsetY, -0.1f);
            effectObj.transform.localScale = Vector3.zero; 

            SpriteRenderer spriteRenderer = effectObj.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = effectSprites[0];

            SpriteRenderer targetSr = FindBody(target);
            if (targetSr != null)
            {
                spriteRenderer.sortingLayerID = targetSr.sortingLayerID;
                spriteRenderer.sortingOrder = targetSr.sortingOrder + 10;
            }
            else
            {
                spriteRenderer.sortingOrder = 100;
            }

            SkillEffectOnHit effect = effectObj.AddComponent<SkillEffectOnHit>();
            effect.effectDuration = duration;
            effect.effectScale = scale;
            effect.effectOffsetY = offsetY;
            effect.followsTarget = !allowDeathImpact;
            effect.centerOnBody = centerOnBody;
            effect.targetBody = targetSr;
            if (allowDeathImpact) effectObj.transform.localScale = new Vector3(scale, scale, 1f);
            effect.AlignToBody();
            if (allowDeathImpact) effectObj.transform.SetParent(null, true);
            effect.sr = spriteRenderer;
            effect.animSprites = effectSprites;
            effect.fps = animationFps;

            effect.StartFade();

            return effect;
        }

        internal static SpriteRenderer FindBody(Transform target)
        {
            var body = target.GetComponent<SpriteRenderer>();
            if (body && body.sprite) return body;
            foreach (var child in target.GetComponentsInChildren<SpriteRenderer>())
                if (child.sprite && !child.GetComponent<SkillEffectOnHit>()) return child;
            return null;
        }

        private void AlignToBody()
        {
            if (!centerOnBody || !targetBody || !sr || !sr.sprite || !transform.parent) return;
            Vector3 center = targetBody.bounds.center;
            center.y += effectOffsetY * targetBody.bounds.size.y;
            // A low sprite pivot should not raise the actual animation off the target.
            Vector3 spriteCenter = transform.TransformVector(sr.sprite.bounds.center);
            Vector3 local = transform.parent.InverseTransformPoint(center - spriteCenter);
            local.z = -.1f;
            transform.localPosition = local;
            sr.sortingLayerID = targetBody.sortingLayerID;
            sr.sortingOrder = targetBody.sortingOrder + 10;
        }

        public static SkillEffectOnHit SpawnCastEffect(
            Vector3 worldPos,
            Sprite[] effectSprites,
            float duration = 0.6f,
            float scale = 1.0f,
            float animationFps = 15f)
        {
            if (effectSprites == null || effectSprites.Length == 0) return null;

            GameObject effectObj = new GameObject("CastEffect_" + effectSprites[0].name);
            effectObj.transform.position = worldPos;
            effectObj.transform.localScale = Vector3.zero;

            SpriteRenderer spriteRenderer = effectObj.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = effectSprites[0];
            spriteRenderer.sortingOrder = 100;

            SkillEffectOnHit effect = effectObj.AddComponent<SkillEffectOnHit>();
            effect.effectDuration = duration;
            effect.fadeDelay = 0.1f;
            effect.effectScale = scale;
            effect.sr = spriteRenderer;
            effect.animSprites = effectSprites;
            effect.fps = animationFps;
            effect.StartFade();

            return effect;
        }

        private void StartFade()
        {
            // Duy trì hiển thị rõ và sống động trong phần lớn thời gian debuff,
            // chỉ mờ dần (fade out) êm dịu trong khoảng 0.3s - 0.5s cuối cùng.
            float fadeOutTime = Mathf.Min(0.5f, effectDuration * 0.2f);
            fadeDelay = Mathf.Max(0f, effectDuration - fadeOutTime);
            fadeDuration = Mathf.Max(.01f, fadeOutTime);

            StartCoroutine(FadeRoutine());
            if (animSprites != null && animSprites.Length > 1)
            {
                StartCoroutine(AnimationRoutine());
            }
        }

        private IEnumerator AnimationRoutine()
        {
            float elapsed = 0f;
            while (true) // Chạy đến khi bị hủy
            {
                elapsed += Time.deltaTime;
                int frameIndex = Mathf.FloorToInt(elapsed * fps) % animSprites.Length;
                if (sr != null)
                {
                    sr.sprite = animSprites[frameIndex];
                }
                yield return null;
            }
        }

        private IEnumerator FadeRoutine()
        {
            // --- 1. Hiệu ứng Pop-in (Nổ to dần nhanh trong 0.1s đầu) ---
            float popTime = Mathf.Min(.10f, fadeDelay);
            if (usePopEffect)
            {
                float elapsedPop = 0f;
                while (elapsedPop < popTime)
                {
                    elapsedPop += Time.deltaTime;
                    // Dùng đồ thị hàm cong (ease-out) để Pop mượt hơn: 1 - (1-x)^3
                    float t = Mathf.Clamp01(elapsedPop / popTime);
                    float easeOut = 1f - Mathf.Pow(1f - t, 3f);
                    float currentScale = Mathf.Lerp(effectScale * .65f, effectScale, easeOut);
                    transform.localScale = new Vector3(currentScale, currentScale, 1f);
                    yield return null;
                }
            }
            transform.localScale = new Vector3(effectScale, effectScale, 1f);

            // --- 2. Thời gian duy trì rõ ---
            float hold = fadeDelay - (usePopEffect ? popTime : 0f);
            if (hold > 0f) yield return new WaitForSeconds(hold);

            // --- 3. Mờ dần và phình to nhẹ ra (Dissolve/Fade out) ---
            float elapsedFade = 0f;

            while (elapsedFade < fadeDuration)
            {
                elapsedFade += Time.deltaTime;
                float t = Mathf.Clamp01(elapsedFade / fadeDuration);
                
                // Mờ dần
                float alpha = Mathf.Lerp(1f, 0f, t);
                
                // Hơi to ra một xíu tạo cảm giác tan rã
                float currentScale = Mathf.Lerp(effectScale, effectScale * 1.2f, t);
                transform.localScale = new Vector3(currentScale, currentScale, 1f);

                if (sr != null)
                {
                    Color c = sr.color;
                    c.a = alpha;
                    sr.color = c;
                }

                yield return null;
            }

            Destroy(gameObject);
        }

        void LateUpdate()
        {
            // Tự động tiêu hủy ngay lập tức nếu mất quái cha hoặc quái cha đã chết
            if (followsTarget && IsTargetDead(transform.parent))
            {
                Destroy(gameObject);
                return;
            }
            AlignToBody();
        }
    }
}
