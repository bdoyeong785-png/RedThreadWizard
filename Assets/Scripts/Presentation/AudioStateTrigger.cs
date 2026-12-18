using UnityEngine;

namespace WandererMage.Presentation
{
    /// <summary>
    /// 읽기 전용 폴링 트리거. source의 bool/숫자 멤버가 false→true(상승 에지)가 될 때 효과음 재생, true인 동안 루프 SFX 재생(옵션).
    /// 예) PlayerChant.IsChanting → onRise="chant_start", loopWhileTrue="chant_loop", onFall="chant_cancel"(옵션)
    /// 기존 컴포넌트는 읽기만 한다.
    /// </summary>
    public class AudioStateTrigger : MonoBehaviour
    {
        public AudioBridge bridge;
        public Component source;
        public string memberName;
        [Tooltip("숫자 멤버일 때 이 값 초과면 true")] public float threshold = 0.5f;
        public string onRiseSfx, onFallSfx, loopWhileTrue;
        public bool useUiChannel;

        MemberReader reader; bool prev, inited;

        void Update()
        {
            if (!bridge || !source) return;
            if (reader == null) reader = new MemberReader(source, memberName);
            float v; if (!reader.TryGetFloat(out v)) return;
            bool cur = v > threshold;
            if (!inited) { prev = cur; inited = true; }
            if (cur && !prev) { Play(onRiseSfx); if (!string.IsNullOrEmpty(loopWhileTrue)) bridge.PlayLoopSfx(loopWhileTrue); }
            if (!cur && prev) { Play(onFallSfx); if (!string.IsNullOrEmpty(loopWhileTrue)) bridge.StopLoopSfx(); }
            prev = cur;
        }
        void Play(string k) { if (string.IsNullOrEmpty(k)) return; if (useUiChannel) bridge.PlayUi(k); else bridge.PlaySfx(k); }
        void OnDisable() { if (bridge && !string.IsNullOrEmpty(loopWhileTrue)) bridge.StopLoopSfx(); prev = false; inited = false; }
    }
}
