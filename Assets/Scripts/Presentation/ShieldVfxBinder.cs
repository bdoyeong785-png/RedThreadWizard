using UnityEngine;

namespace WandererMage.Presentation
{
    /// <summary>
    /// PlayerStats의 보호막 상태(isShieldActive, isShieldBroken)를 읽기 전용으로 폴링해
    /// 2D 보호막 스프라이트(페이드인, 회전/펄스, 파괴 플래시 후 페이드아웃)만 구동한다.
    /// 기존 AudioStateTrigger(shield_on/shield_break)와 충돌하지 않도록 사운드는 재생하지 않는다.
    /// </summary>
    public class ShieldVfxBinder : MonoBehaviour
    {
        [Header("Source (읽기 전용)")]
        public Component statsSource;
        public string activeMember = "isShieldActive";
        public string brokenMember = "isShieldBroken";

        [Header("Shield Visual (충돌/물리 분리 자식 SpriteRenderer)")]
        public SpriteRenderer shieldRenderer;
        public Color activeColor = new Color(0.75f, 0.96f, 1f, 0.82f);
        public Color flashColor = new Color(1f, 0.92f, 0.65f, 1f);

        [Header("Motion & Timing")]
        public float baseScale = 1.0f;
        public float pulseAmplitude = 0.045f;
        public float pulseSpeed = 4.0f;
        public float rotateSpeed = 45f;
        public float fadeInSpeed = 12f;
        public float fadeOutSpeed = 8f;
        public float breakFlashDuration = 0.14f;
        public float breakScalePop = 1.18f;

        MemberReader rActive, rBroken;
        bool prevActive, prevBroken;
        float currentAlpha;
        float flashTimer;

        void Awake()
        {
            if (statsSource != null)
            {
                rActive = new MemberReader(statsSource, activeMember);
                rBroken = new MemberReader(statsSource, brokenMember);
            }

            if (shieldRenderer != null)
            {
                Color c = activeColor;
                c.a = 0f;
                shieldRenderer.color = c;
                shieldRenderer.enabled = false;
            }
        }

        void LateUpdate()
        {
            if (statsSource == null || shieldRenderer == null) return;
            if (rActive == null && !string.IsNullOrEmpty(activeMember)) rActive = new MemberReader(statsSource, activeMember);
            if (rBroken == null && !string.IsNullOrEmpty(brokenMember)) rBroken = new MemberReader(statsSource, brokenMember);

            bool isActive = false;
            if (rActive != null && rActive.IsValid) rActive.TryGetBool(out isActive);

            bool isBroken = false;
            if (rBroken != null && rBroken.IsValid) rBroken.TryGetBool(out isBroken);

            if (isBroken && !prevBroken)
            {
                flashTimer = breakFlashDuration;
                currentAlpha = 1f;
            }
            else if (!isActive && prevActive && isBroken && flashTimer <= 0f)
            {
                flashTimer = breakFlashDuration;
                currentAlpha = 1f;
            }

            Transform tr = shieldRenderer.transform;

            if (flashTimer > 0f)
            {
                flashTimer -= Time.unscaledDeltaTime;
                shieldRenderer.enabled = true;
                shieldRenderer.color = flashColor;
                tr.localScale = new Vector3(baseScale * breakScalePop, baseScale * breakScalePop, 1f);
                tr.Rotate(0f, 0f, rotateSpeed * 2f * Time.unscaledDeltaTime);
            }
            else if (isActive)
            {
                currentAlpha = Mathf.MoveTowards(currentAlpha, activeColor.a, fadeInSpeed * Time.deltaTime);
                shieldRenderer.enabled = true;
                Color c = activeColor;
                c.a = currentAlpha;
                shieldRenderer.color = c;

                float p = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmplitude;
                tr.localScale = new Vector3(baseScale * p, baseScale * p, 1f);
                tr.Rotate(0f, 0f, rotateSpeed * Time.deltaTime);
            }
            else if (currentAlpha > 0.001f)
            {
                currentAlpha = Mathf.MoveTowards(currentAlpha, 0f, fadeOutSpeed * Time.deltaTime);
                shieldRenderer.enabled = true;
                Color c = activeColor;
                c.a = currentAlpha;
                shieldRenderer.color = c;
                tr.localScale = new Vector3(baseScale, baseScale, 1f);
            }
            else
            {
                currentAlpha = 0f;
                if (shieldRenderer.enabled) shieldRenderer.enabled = false;
            }

            prevActive = isActive;
            prevBroken = isBroken;
        }
    }
}
