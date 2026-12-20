using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace WandererMage.Presentation
{
    /// <summary>
    /// 씬 시작 시 최상단 검은 오버레이로 부드러운 페이드인(기본 1초)을 재생한다.
    /// raycastTarget = false로 버튼 클릭을 방해하지 않으며, 완료 후 오버레이를 자동 삭제한다.
    /// </summary>
    public class SceneFadeIn : MonoBehaviour
    {
        public float fadeInDuration = 1.0f;
        private GameObject fadeObj;

        void Start()
        {
            StartCoroutine(FadeInRoutine());
        }

        private IEnumerator FadeInRoutine()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindObjectOfType<Canvas>();
            if (canvas == null) yield break;

            fadeObj = new GameObject("_SceneFadeInOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fadeObj.transform.SetParent(canvas.transform, false);
            fadeObj.transform.SetAsLastSibling();

            RectTransform rt = fadeObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = fadeObj.GetComponent<Image>();
            img.color = Color.black;
            img.raycastTarget = false;

            float elapsed = 0f;
            float dur = Mathf.Max(0.1f, fadeInDuration);
            while (elapsed < dur && img != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float alpha = 1f - Mathf.Clamp01(elapsed / dur);
                img.color = new Color(0f, 0f, 0f, alpha);
                yield return null;
            }

            if (fadeObj != null) Destroy(fadeObj);
        }

        private void OnDestroy()
        {
            if (fadeObj != null) Destroy(fadeObj);
        }
    }
}
