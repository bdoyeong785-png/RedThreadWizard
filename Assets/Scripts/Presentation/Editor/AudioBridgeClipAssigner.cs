#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using WandererMage.Presentation;

namespace WandererMage.PresentationEditor
{
    /// <summary>Tools/Audio/Assign Clips To AudioBridge : Assets/Audio 하위 클립을 파일명 key로 선택된 AudioBridge에 채움(기존 항목 유지, 중복 key 스킵).</summary>
    public static class AudioBridgeClipAssigner
    {
        [MenuItem("Tools/Audio/Assign Clips To AudioBridge")]
        static void Assign()
        {
            var bridge = Selection.activeGameObject ? Selection.activeGameObject.GetComponent<AudioBridge>() : null;
            if (!bridge) { Debug.LogWarning("[Audio] 씬에서 AudioBridge가 붙은 오브젝트를 선택 후 실행하세요."); return; }
            Undo.RecordObject(bridge, "Assign clips");
            var have = new System.Collections.Generic.HashSet<string>();
            foreach (var e in bridge.clips) have.Add(e.key);
            int added = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
                if (!clip || have.Contains(clip.name)) continue;
                bridge.clips.Add(new AudioBridge.Entry { key = clip.name, clip = clip }); have.Add(clip.name); added++;
            }
            EditorUtility.SetDirty(bridge);
            Debug.Log($"[Audio] {added}개 클립 추가 (총 {bridge.clips.Count}).");
        }
    }

    /// <summary>Assets/Audio/BGM 임포트 시 Streaming 로드(메모리 절약). SFX는 기본값 유지.</summary>
    public class AudioImportTweaks : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Audio/BGM/")) return;
            var imp = (AudioImporter)assetImporter; var s = imp.defaultSampleSettings;
            s.loadType = AudioClipLoadType.Streaming; imp.defaultSampleSettings = s;
        }
    }
}
#endif
