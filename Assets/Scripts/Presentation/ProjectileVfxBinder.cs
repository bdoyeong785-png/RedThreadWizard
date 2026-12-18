using UnityEngine;

namespace WandererMage.Presentation
{
    /// <summary>
    /// 탄환(MagicBullet / EnemyBullet / BossProjectile) 하위의 VFX_Visual SpriteRenderer를 구동하는 얇은 프레젠테이션 바인더.
    /// 기존 Collider2D / Rigidbody2D / 파괴·판정 로직은 건드리지 않으며, OnDisable 시 프레임·타이머를 초기화해 풀링/재사용 시 잔상을 방지한다.
    /// </summary>
    public class ProjectileVfxBinder : MonoBehaviour
    {
        [Header("Renderers (비파괴 자식 VFX_Visual 연결)")]
        public SpriteRenderer targetRenderer;
        [Tooltip("선택: 기존 본체의 기본 원형 플레이스홀더 SpriteRenderer가 겹쳐 보일 경우 활성화 시에만 숨김")]
        public SpriteRenderer placeholderRendererToHide;

        [Header("Animation Frames")]
        public Sprite[] loopFrames;
        public Sprite[] impactFrames;
        public float fps = 14f;

        [Header("Direction & Spin")]
        [Tooltip("루트가 이미 회전(Init)되지 않는 탄환(예: BossProjectile)일 때만 속도/이동 방향으로 회전 정렬")]
        public bool rotateVisualToVelocity = false;
        [Tooltip("rotateVisualToVelocity가 false일 때 좌측 이동 시 flipX 적용 여부")]
        public bool flipXByVelocity = false;
        [Tooltip("초당 Z축 자체 회전(예: 적 포자/탄막 회전)")]
        public float spinSpeed = 0f;

        [Header("Optional AudioBridge (null 또는 미등록 키면 안전 스킵)")]
        public AudioBridge audioBridge;
        public string spawnSfxKey;
        public string destroySfxKey;

        Rigidbody2D rb;
        Vector3 prevPos;
        float frameTimer;
        int frameIndex;
        bool hasLastPos;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
        }

        void OnEnable()
        {
            frameTimer = 0f;
            frameIndex = 0;
            hasLastPos = false;
            prevPos = transform.position;

            if (placeholderRendererToHide != null)
            {
                placeholderRendererToHide.enabled = false;
            }
            if (targetRenderer != null)
            {
                targetRenderer.enabled = true;
                targetRenderer.flipX = false;
                if (loopFrames != null && loopFrames.Length > 0 && loopFrames[0] != null)
                {
                    targetRenderer.sprite = loopFrames[0];
                }
            }

            if (audioBridge != null && !string.IsNullOrEmpty(spawnSfxKey))
            {
                audioBridge.PlaySfx(spawnSfxKey);
            }
        }

        void LateUpdate()
        {
            if (targetRenderer == null) return;

            if (loopFrames != null && loopFrames.Length > 0)
            {
                float step = fps > 0.01f ? 1f / fps : 0.1f;
                frameTimer += Time.deltaTime;
                if (frameTimer >= step)
                {
                    int advance = Mathf.FloorToInt(frameTimer / step);
                    frameTimer -= advance * step;
                    frameIndex = (frameIndex + advance) % loopFrames.Length;
                }
                Sprite sp = loopFrames[frameIndex];
                if (sp != null) targetRenderer.sprite = sp;
            }

            Vector2 moveDir = GetVelocityOrDelta();
            if (rotateVisualToVelocity && moveDir.sqrMagnitude > 0.0001f)
            {
                float ang = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg;
                targetRenderer.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            }
            else if (flipXByVelocity && Mathf.Abs(moveDir.x) > 0.01f)
            {
                targetRenderer.flipX = moveDir.x < 0f;
            }

            if (Mathf.Abs(spinSpeed) > 0.01f)
            {
                targetRenderer.transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
            }
        }

        Vector2 GetVelocityOrDelta()
        {
            if (rb != null && rb.velocity.sqrMagnitude > 0.0001f)
            {
                return rb.velocity;
            }

            Vector3 cur = transform.position;
            Vector2 delta = hasLastPos ? (Vector2)(cur - prevPos) : Vector2.zero;
            prevPos = cur;
            hasLastPos = true;
            return delta;
        }

        void OnDisable()
        {
            frameTimer = 0f;
            frameIndex = 0;
            hasLastPos = false;
            if (targetRenderer != null)
            {
                targetRenderer.flipX = false;
                if (loopFrames != null && loopFrames.Length > 0 && loopFrames[0] != null)
                {
                    targetRenderer.sprite = loopFrames[0];
                }
                targetRenderer.transform.localRotation = Quaternion.identity;
            }
        }

        void OnDestroy()
        {
            if (audioBridge != null && !string.IsNullOrEmpty(destroySfxKey))
            {
                audioBridge.PlaySfx(destroySfxKey);
            }
        }
    }
}
