using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace WandererMage.Presentation
{
    /// <summary>
    /// Esc 설정창 슬라이더 ↔ 볼륨 ↔ PlayerPrefs. AudioMixer(노출 파라미터) 또는 AudioBridge의 AudioSource 볼륨 중 있는 쪽을 사용.
    /// 슬라이더(0~1) 미할당 시 해당 항목만 스킵.
    /// </summary>
    public class AudioSettingsBinder : MonoBehaviour
    {
        public Slider masterSlider, bgmSlider, sfxSlider;
        public AudioBridge bridge;
        [Header("Optional AudioMixer (노출 파라미터명)")]
        public AudioMixer mixer;
        public string masterParam = "MasterVol", bgmParam = "BGMVol", sfxParam = "SFXVol";

        const string KM = "vol_master", KB = "vol_bgm", KS = "vol_sfx";
        float m = 1, b = 0.8f, s = 1;

        void Start()
        {
            m = PlayerPrefs.GetFloat(KM, 1f); b = PlayerPrefs.GetFloat(KB, 0.8f); s = PlayerPrefs.GetFloat(KS, 1f);
            Hook(masterSlider, m, v => { m = v; Apply(); Save(KM, v); });
            Hook(bgmSlider, b, v => { b = v; Apply(); Save(KB, v); });
            Hook(sfxSlider, s, v => { s = v; Apply(); Save(KS, v); });
            Apply();
        }
        void Hook(Slider sl, float val, UnityEngine.Events.UnityAction<float> cb)
        {
            if (!sl) return; sl.minValue = 0; sl.maxValue = 1; sl.SetValueWithoutNotify(val); sl.onValueChanged.AddListener(cb);
        }
        void Save(string k, float v) { PlayerPrefs.SetFloat(k, v); PlayerPrefs.Save(); }
        static float Db(float v) => Mathf.Log10(Mathf.Max(v, 0.0001f)) * 20f;

        void Apply()
        {
            if (mixer)
            {
                mixer.SetFloat(masterParam, Db(m)); mixer.SetFloat(bgmParam, Db(b)); mixer.SetFloat(sfxParam, Db(s));
            }
            if (bridge)
            {
                if (bridge.bgmSource) bridge.bgmSource.volume = m * b;
                float sv = m * s;
                if (bridge.sfxSource) bridge.sfxSource.volume = sv;
                if (bridge.uiSource) bridge.uiSource.volume = sv;
                if (bridge.loopSfxSource) bridge.loopSfxSource.volume = sv;
            }
        }
    }
}
