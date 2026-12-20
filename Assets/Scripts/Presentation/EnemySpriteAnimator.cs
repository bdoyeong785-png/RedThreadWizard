using UnityEngine;

namespace WandererMage.Presentation
{
    /// <summary>
    /// 4프레임 스프라이트 시트를 SpriteRenderer에 부드럽게 재생하는 경량 몬스터/보스 애니메이터.
    /// </summary>
    public class EnemySpriteAnimator : MonoBehaviour
    {
        public SpriteRenderer targetRenderer;
        public Sprite[] frames;
        public float fps = 8f;
        public bool pingPong = false;

        private float timer;
        private int currentIndex;
        private int direction = 1;

        void Awake()
        {
            if (targetRenderer == null) targetRenderer = GetComponent<SpriteRenderer>();
            timer = Random.Range(0f, 0.25f); // 개체별 프레임 위상 약간 분산
            if (targetRenderer != null && frames != null && frames.Length > 0 && frames[0] != null)
            {
                targetRenderer.sprite = frames[0];
            }
        }

        void Update()
        {
            if (targetRenderer == null || frames == null || frames.Length <= 1) return;

            float step = fps > 0.1f ? 1f / fps : 0.125f;
            timer += Time.deltaTime;
            if (timer < step) return;
            timer -= step;

            if (pingPong)
            {
                currentIndex += direction;
                if (currentIndex >= frames.Length - 1)
                {
                    currentIndex = frames.Length - 1;
                    direction = -1;
                }
                else if (currentIndex <= 0)
                {
                    currentIndex = 0;
                    direction = 1;
                }
            }
            else
            {
                currentIndex = (currentIndex + 1) % frames.Length;
            }

            if (frames[currentIndex] != null)
            {
                targetRenderer.sprite = frames[currentIndex];
            }
        }
    }
}
