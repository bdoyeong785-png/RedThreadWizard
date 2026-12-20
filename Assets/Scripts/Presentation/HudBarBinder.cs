using UnityEngine;
using UnityEngine.UI;

namespace WandererMage.Presentation
{
    /// <summary>
    /// HP/MP/영창 게이지 표시 전용 바인더(읽기 전용 폴링). 기존 스크립트 값은 절대 쓰지 않는다.
    /// - Image.type = Filled(Horizontal 또는 Radial360)로 자동 설정(스프라이트가 있을 때).
    /// - 값 = current/max, 또는 normalized 멤버 하나만 지정 가능(영창 0~1).
    /// - HP: 지연 잔상 바(trailImage, 선택). MP: 부족/봉인 틴트(선택).
    /// - 멤버 누락/미할당 시 Debug.LogWarning 1회 후 해당 바만 스킵.
    /// </summary>
    public class HudBarBinder : MonoBehaviour
    {
        public enum Kind { HP, MP, Chant }
        [System.Serializable]
        public class Bar
        {
            public Kind kind;
            public Image fill;
            [Tooltip("선택: 피격 지연 잔상(HP) Image. fill 뒤에 배치")] public Image trailImage;
            public Component source;
            public string currentMember, maxMember;
            [Tooltip("current/max 대신 0~1 값 멤버(영창 진행도 등)")] public string normalizedMember;
            [Header("MP only")]
            public string sealedMember;          // bool 멤버(봉인) 선택
            public float lowThreshold = 0.1f;    // 이 비율 이하면 어둡게
            public Color normalTint = Color.white, lowTint = new Color(.45f, .45f, .55f, 1f);
            [Header("Smoothing")]
            public float smooth = 12f, trailDelay = 0.4f, trailSpeed = 1.2f;
            [HideInInspector] public float shown, trail, hold, last = -1;
            [HideInInspector] public MemberReader rc, rm, rn, rs;
        }
        public Bar[] bars;

        void Awake()
        {
            if (bars == null) return;
            foreach (var b in bars)
            {
                if (b.fill && b.fill.sprite) { b.fill.type = Image.Type.Filled; if (b.fill.fillMethod != Image.FillMethod.Radial360) b.fill.fillMethod = Image.FillMethod.Horizontal; }
                if (b.trailImage && b.trailImage.sprite) { b.trailImage.type = Image.Type.Filled; b.trailImage.fillMethod = Image.FillMethod.Horizontal; }
                if (b.source)
                {
                    b.rc = new MemberReader(b.source, b.currentMember); b.rm = new MemberReader(b.source, b.maxMember);
                    b.rn = new MemberReader(b.source, b.normalizedMember); b.rs = new MemberReader(b.source, b.sealedMember);
                }
            }
        }

        void LateUpdate()
        {
            if (bars == null) return;
            foreach (var b in bars) if (b != null && b.fill && b.source) Tick(b);
        }

        void Tick(Bar b)
        {
            if (b.rc == null && !string.IsNullOrEmpty(b.currentMember)) b.rc = new MemberReader(b.source, b.currentMember);
            if (b.rm == null && !string.IsNullOrEmpty(b.maxMember)) b.rm = new MemberReader(b.source, b.maxMember);
            if (b.rn == null && !string.IsNullOrEmpty(b.normalizedMember)) b.rn = new MemberReader(b.source, b.normalizedMember);
            if (b.rs == null && !string.IsNullOrEmpty(b.sealedMember)) b.rs = new MemberReader(b.source, b.sealedMember);

            float target;
            if (!string.IsNullOrEmpty(b.normalizedMember)) { if (b.rn == null || !b.rn.TryGetFloat(out target)) return; }
            else
            {
                float c, m; if (b.rc == null || b.rm == null || !b.rc.TryGetFloat(out c) || !b.rm.TryGetFloat(out m) || m <= 0f) return;
                target = c / m;
            }
            target = Mathf.Clamp01(target);

            if (b.kind == Kind.Chant)
            {   // 취소(감소/0) 시 즉시 초기화, 진행 중엔 스무딩 없음
                b.shown = target; b.fill.fillAmount = target; b.last = target; return;
            }
            b.shown = Mathf.Lerp(b.shown, target, 1f - Mathf.Exp(-b.smooth * Time.unscaledDeltaTime));
            if (Mathf.Abs(b.shown - target) < 0.001f) b.shown = target;
            b.fill.fillAmount = b.shown;

            if (b.kind == Kind.HP && b.trailImage)
            {
                if (b.last >= 0 && target < b.last - 0.0001f) b.hold = b.trailDelay;
                if (target > b.trail) b.trail = target;
                else if (b.hold > 0) b.hold -= Time.unscaledDeltaTime;
                else b.trail = Mathf.MoveTowards(b.trail, target, b.trailSpeed * Time.unscaledDeltaTime);
                b.trailImage.fillAmount = b.trail;
            }
            if (b.kind == Kind.MP)
            {
                bool sealedNow = false; if (b.rs != null && b.rs.IsValid) b.rs.TryGetBool(out sealedNow);
                b.fill.color = (sealedNow || target <= b.lowThreshold) ? b.lowTint : b.normalTint;
            }
            b.last = target;
        }
    }
}
