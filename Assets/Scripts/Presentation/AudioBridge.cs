using System;
using System.Collections.Generic;
using UnityEngine;

namespace WandererMage.Presentation
{
    /// <summary>
    /// 얇은 오디오 브리지. 기존 AudioManager가 있어도 건드리지 않고 병행한다(자체 AudioSource 3채널: BGM/SFX/UI).
    /// 클립 누락/소스 누락 시 예외 없이 스킵. 호출은 UnityEvent·Animation Event·AudioStateTrigger로 연결.
    /// </summary>
    public class AudioBridge : MonoBehaviour
    {
        [Serializable] public struct Entry { public string key; public AudioClip clip; }

        [Header("Channels (미할당 시 자식 AudioSource를 자동 생성)")]
        public AudioSource bgmSource, sfxSource, uiSource, loopSfxSource;
        [Header("Clips  (key = 파일명, 예: jump / ui_click / bgm_stage)")]
        public List<Entry> clips = new List<Entry>();
        [Range(0f, 1f)] public float stepVolume = 0.6f;

        readonly Dictionary<string, AudioClip> map = new Dictionary<string, AudioClip>();

        void Awake()
        {
            bgmSource = bgmSource ? bgmSource : Make("BGM", true);
            sfxSource = sfxSource ? sfxSource : Make("SFX", false);
            uiSource = uiSource ? uiSource : Make("UI", false);
            loopSfxSource = loopSfxSource ? loopSfxSource : Make("SFX_Loop", true);
            foreach (var e in clips) if (!string.IsNullOrEmpty(e.key) && e.clip) map[e.key] = e.clip;
        }

        AudioSource Make(string n, bool loop)
        {
            var go = new GameObject("AudioBridge_" + n); go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>(); s.playOnAwake = false; s.loop = loop; return s;
        }
        AudioClip Get(string key) { AudioClip c; return key != null && map.TryGetValue(key, out c) ? c : null; }

        // ---- 호출용 public API (UnityEvent에서 string 1개 인자로 호출 가능)
        public void PlaySfx(string key) { var c = Get(key); if (c && sfxSource) sfxSource.PlayOneShot(c); }
        public void PlayUi(string key) { var c = Get(key); if (c && uiSource) uiSource.PlayOneShot(c); }
        public void PlayBgm(string key)
        {
            var c = Get(key); if (!c || !bgmSource) return;
            if (bgmSource.clip == c && bgmSource.isPlaying) return;
            bgmSource.clip = c; bgmSource.loop = true; bgmSource.Play();
        }
        public void StopBgm() { if (bgmSource) bgmSource.Stop(); }
        public void PlayLoopSfx(string key)
        {
            var c = Get(key); if (!c || !loopSfxSource) return;
            if (loopSfxSource.clip == c && loopSfxSource.isPlaying) return;
            loopSfxSource.clip = c; loopSfxSource.loop = true; loopSfxSource.Play();
        }
        public void StopLoopSfx() { if (loopSfxSource) loopSfxSource.Stop(); }
    }
}
