using UnityEngine;

namespace WandererMage.Presentation
{
    /// <summary>
    /// PlayerCombat의 영창 상태를 읽기 전용으로 구독해 마법진(회전/스케일)과 영창 공 모션(대기/차징/해제 버스트)을 구동한다.
    /// 기존 PlayerCombat / PlayerStats / AudioBridge 로직은 수정하지 않으며, 모든 슬롯은 null 안전 가드 처리한다.
    /// </summary>
    public class ChantVfxBinder : MonoBehaviour
    {
        [Header("Source (읽기 전용)")]
        public Component combatSource;
        public string isCastingMember = "isCasting";
        public string currentTimerMember = "currentCastTimer";
        public string maxTimeMember = "castTime";

        [Header("VFX Renderers (비파괴 자식 SpriteRenderer)")]
        public SpriteRenderer magicCircleRenderer;
        public SpriteRenderer orbRenderer;

        [Header("Sprite Frames")]
        public Sprite[] magicCircleFrames;
        public Sprite[] orbIdleFrames;
        public Sprite[] orbChargeBurstFrames;

        [Header("Magic Circle Motion")]
        public float circleRotateSpeed = 90f;
        public float circleMinScale = 0.45f;
        public float circleMaxScale = 1.15f;

        [Header("Orb Motion")]
        public bool showOrbWhenIdle = true;
        public float orbIdleFps = 8f;
        public float orbIdleScale = 0.4f;
        public float orbChargeScale = 0.85f;
        public float releaseBurstDuration = 0.22f;

        [Header("Audio Bridge (선택: 영창 취소/발사 보조 연동)")]
        public AudioBridge audioBridge;
        public string cancelSfxKey = "chant_cancel";
        public string castSfxKey = "magic_cast";

        MemberReader rCasting, rCur, rMax;
        bool prevCasting;
        float peakProgress;
        float releaseTimer;
        float idleAnimTime;

        void Awake()
        {
            if (combatSource != null)
            {
                rCasting = new MemberReader(combatSource, isCastingMember);
                rCur = new MemberReader(combatSource, currentTimerMember);
                rMax = new MemberReader(combatSource, maxTimeMember);
            }

            if (magicCircleRenderer != null)
            {
                magicCircleRenderer.enabled = false;
            }
            if (orbRenderer != null)
            {
                orbRenderer.enabled = showOrbWhenIdle && orbIdleFrames != null && orbIdleFrames.Length > 0;
            }
        }

        void LateUpdate()
        {
            if (combatSource == null) return;
            if (rCasting == null) rCasting = new MemberReader(combatSource, isCastingMember);
            if (rCur == null) rCur = new MemberReader(combatSource, currentTimerMember);
            if (rMax == null) rMax = new MemberReader(combatSource, maxTimeMember);

            bool isCasting = false;
            if (rCasting != null && rCasting.IsValid) rCasting.TryGetBool(out isCasting);

            float cur = 0f, max = 1f;
            if (rCur != null && rCur.IsValid) rCur.TryGetFloat(out cur);
            if (rMax != null && rMax.IsValid) rMax.TryGetFloat(out max);
            float progress = max > 0f ? Mathf.Clamp01(cur / max) : 0f;

            // Rising edge
            if (isCasting && !prevCasting)
            {
                peakProgress = progress;
                releaseTimer = 0f;
            }

            // Falling edge: distinguish completed cast vs cancelled cast
            if (!isCasting && prevCasting)
            {
                if (peakProgress >= 0.98f)
                {
                    releaseTimer = releaseBurstDuration;
                    if (audioBridge != null && !string.IsNullOrEmpty(castSfxKey))
                    {
                        audioBridge.PlaySfx(castSfxKey);
                    }
                }
                else
                {
                    releaseTimer = 0f;
                    if (audioBridge != null && !string.IsNullOrEmpty(cancelSfxKey))
                    {
                        audioBridge.PlaySfx(cancelSfxKey);
                    }
                }
                peakProgress = 0f;
            }

            if (isCasting)
            {
                if (progress > peakProgress) peakProgress = progress;
                UpdateMagicCircle(progress);
                UpdateOrbCharging(progress);
            }
            else if (releaseTimer > 0f)
            {
                releaseTimer -= Time.deltaTime;
                HideMagicCircle();
                UpdateOrbRelease(1f - Mathf.Clamp01(releaseTimer / Mathf.Max(0.01f, releaseBurstDuration)));
            }
            else
            {
                HideMagicCircle();
                UpdateOrbIdle();
            }

            prevCasting = isCasting;
        }

        void UpdateMagicCircle(float progress)
        {
            if (magicCircleRenderer == null) return;
            magicCircleRenderer.enabled = true;
            Transform tr = magicCircleRenderer.transform;
            tr.Rotate(0f, 0f, circleRotateSpeed * Time.deltaTime);
            float s = Mathf.Lerp(circleMinScale, circleMaxScale, progress);
            tr.localScale = new Vector3(s, s, 1f);

            if (magicCircleFrames != null && magicCircleFrames.Length > 0)
            {
                int idx = Mathf.Clamp(Mathf.FloorToInt(progress * (magicCircleFrames.Length - 0.001f)), 0, magicCircleFrames.Length - 1);
                magicCircleRenderer.sprite = magicCircleFrames[idx];
            }
        }

        void HideMagicCircle()
        {
            if (magicCircleRenderer != null && magicCircleRenderer.enabled)
            {
                magicCircleRenderer.enabled = false;
                magicCircleRenderer.transform.localScale = new Vector3(circleMinScale, circleMinScale, 1f);
            }
        }

        void UpdateOrbIdle()
        {
            if (orbRenderer == null) return;
            if (!showOrbWhenIdle || orbIdleFrames == null || orbIdleFrames.Length == 0)
            {
                orbRenderer.enabled = false;
                return;
            }

            orbRenderer.enabled = true;
            idleAnimTime += Time.deltaTime * orbIdleFps;
            int idx = Mathf.FloorToInt(idleAnimTime) % orbIdleFrames.Length;
            orbRenderer.sprite = orbIdleFrames[idx];
            orbRenderer.transform.localScale = new Vector3(orbIdleScale, orbIdleScale, 1f);
        }

        void UpdateOrbCharging(float progress)
        {
            if (orbRenderer == null) return;
            orbRenderer.enabled = true;

            if (orbChargeBurstFrames != null && orbChargeBurstFrames.Length >= 2)
            {
                int chargeCount = Mathf.Max(1, orbChargeBurstFrames.Length - 1);
                int idx = Mathf.Clamp(Mathf.FloorToInt(progress * (chargeCount - 0.001f)), 0, chargeCount - 1);
                orbRenderer.sprite = orbChargeBurstFrames[idx];
            }
            else if (orbIdleFrames != null && orbIdleFrames.Length > 0)
            {
                idleAnimTime += Time.deltaTime * orbIdleFps * 1.5f;
                orbRenderer.sprite = orbIdleFrames[Mathf.FloorToInt(idleAnimTime) % orbIdleFrames.Length];
            }

            float s = Mathf.Lerp(orbIdleScale, orbChargeScale, progress);
            orbRenderer.transform.localScale = new Vector3(s, s, 1f);
        }

        void UpdateOrbRelease(float burstT)
        {
            if (orbRenderer == null) return;
            if (orbChargeBurstFrames != null && orbChargeBurstFrames.Length > 0)
            {
                orbRenderer.enabled = true;
                int startIdx = Mathf.Max(0, orbChargeBurstFrames.Length - 2);
                int idx = burstT < 0.5f ? startIdx : orbChargeBurstFrames.Length - 1;
                orbRenderer.sprite = orbChargeBurstFrames[idx];
                float s = Mathf.Lerp(orbChargeScale, orbChargeScale * 1.35f, burstT);
                orbRenderer.transform.localScale = new Vector3(s, s, 1f);
            }
            else
            {
                orbRenderer.enabled = false;
            }
        }
    }
}
