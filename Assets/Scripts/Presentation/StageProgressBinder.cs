using UnityEngine;
using UnityEngine.UI;

namespace WandererMage.Presentation
{
    /// <summary>
    /// 플레이어의 스테이지 X 진행도(stageStartX ~ stageEndX)를 읽어
    /// 화면 왼쪽 하단 진행도 게이지바와 플레이어 아이콘 위치를 부드럽게 이동시킨다.
    /// </summary>
    public class StageProgressBinder : MonoBehaviour
    {
        [Header("추적 대상 및 스테이지 구간")]
        public Transform playerTransform;
        public float stageStartX = 0f;
        public float stageEndX = 128f;

        [Header("UI 연결")]
        public Image fillImage;
        public RectTransform playerIcon;
        public RectTransform trackRect;
        public float iconHorizontalPadding = 16f;
        public float smoothSpeed = 8f;

        private float displayedProgress = 0f;

        void Start()
        {
            if (playerTransform == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) playerTransform = p.transform;
            }
            UpdateVisual(0f);
        }

        void LateUpdate()
        {
            if (playerTransform == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) playerTransform = p.transform;
                if (playerTransform == null) return;
            }

            float span = Mathf.Max(1f, stageEndX - stageStartX);
            float targetProgress = Mathf.Clamp01((playerTransform.position.x - stageStartX) / span);

            displayedProgress = Mathf.Lerp(displayedProgress, targetProgress, 1f - Mathf.Exp(-smoothSpeed * Time.unscaledDeltaTime));
            if (Mathf.Abs(displayedProgress - targetProgress) < 0.0005f)
            {
                displayedProgress = targetProgress;
            }

            UpdateVisual(displayedProgress);
        }

        private void UpdateVisual(float progress)
        {
            if (fillImage != null)
            {
                fillImage.fillAmount = progress;
            }

            if (playerIcon != null && trackRect != null)
            {
                float usableWidth = Mathf.Max(10f, trackRect.rect.width - iconHorizontalPadding * 2f);
                float x = iconHorizontalPadding + (usableWidth * progress);
                playerIcon.anchoredPosition = new Vector2(x, playerIcon.anchoredPosition.y);
            }
        }
    }
}
