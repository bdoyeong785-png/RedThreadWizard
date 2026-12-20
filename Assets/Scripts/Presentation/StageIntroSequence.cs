using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace WandererMage.Presentation
{
    /// <summary>
    /// 스테이지 시작 시 1초 페이드인 후, 플레이어가 카메라 왼쪽 바깥에서 걸어 나와
    /// 카메라 시점 안에 진입하면 조작을 해금하는 인트로 연출 컴포넌트.
    /// 인트로 진행 중에는 IsIntroPlaying = true로 스폰 및 피격을 차단한다.
    /// </summary>
    public class StageIntroSequence : MonoBehaviour
    {
        public static bool IsIntroPlaying { get; private set; }
        public static bool IsWalkingIn { get; private set; }

        [Header("인트로 페이드인 & 입장 연출 설정")]
        public float fadeInDuration = 1.0f;
        public float walkInStartOffsetX = -9.5f;
        public float walkInTargetX = 0.0f;
        public float walkInSpeed = 5.8f;

        private PlayerController playerController;
        private PlayerCombat playerCombat;
        private Transform playerTransform;
        private Rigidbody2D playerRb;
        private CameraFollow cameraFollow;
        private GameObject cameraAnchor;
        private GameObject fadeOverlayObj;
        private bool introActive = false;

        void Awake()
        {
            IsIntroPlaying = true;
        }

        void Start()
        {
            playerController = FindObjectOfType<PlayerController>();
            playerCombat = FindObjectOfType<PlayerCombat>();
            cameraFollow = FindObjectOfType<CameraFollow>();

            if (playerController == null)
            {
                IsIntroPlaying = false;
                return;
            }

            playerTransform = playerController.transform;
            playerRb = playerController.GetComponent<Rigidbody2D>();

            StartCoroutine(RunIntroSequence());
        }

        private IEnumerator RunIntroSequence()
        {
            introActive = true;
            IsIntroPlaying = true;

            // 1. 조작 일시 잠금
            if (playerController != null) playerController.enabled = false;
            if (playerCombat != null) playerCombat.enabled = false;

            // 2. 카메라를 스테이지 진입 지점에 고정
            float startY = playerTransform.position.y;
            cameraAnchor = new GameObject("_IntroCameraAnchor");
            cameraAnchor.transform.position = new Vector3(walkInTargetX, startY, 0f);
            if (cameraFollow != null)
            {
                cameraFollow.target = cameraAnchor.transform;
                cameraFollow.transform.position = cameraAnchor.transform.position + cameraFollow.offset;
            }

            // 3. 플레이어를 카메라 왼쪽 바깥 뒤편에 배치 (오른쪽을 바라보게)
            playerTransform.position = new Vector3(walkInTargetX + walkInStartOffsetX, startY, playerTransform.position.z);
            Vector3 sc = playerTransform.localScale;
            playerTransform.localScale = new Vector3(Mathf.Abs(sc.x), sc.y, sc.z);
            if (playerRb != null) playerRb.velocity = Vector2.zero;

            // 4. 최상단 검은 페이드인 오버레이 생성 (raycastTarget = false)
            Image fadeImg = CreateFadeOverlay();

            // 5. 페이드인(1초) 진행
            float elapsed = 0f;
            float dur = Mathf.Max(0.1f, fadeInDuration);
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float alpha = 1f - Mathf.Clamp01(elapsed / dur);
                if (fadeImg != null) fadeImg.color = new Color(0f, 0f, 0f, alpha);
                yield return null;
            }
            if (fadeImg != null) fadeImg.color = new Color(0f, 0f, 0f, 0f);

            // 6. 플레이어가 뒤(카메라 밖 왼쪽)에서 걸어 나와 카메라 시점 안 목표 위치에 도달할 때까지 이동
            IsWalkingIn = true;
            float safetyTimer = 0f;
            while (playerTransform != null && playerTransform.position.x < walkInTargetX && safetyTimer < 5f)
            {
                safetyTimer += Time.deltaTime;
                float nextX = Mathf.MoveTowards(playerTransform.position.x, walkInTargetX, walkInSpeed * Time.deltaTime);
                playerTransform.position = new Vector3(nextX, playerTransform.position.y, playerTransform.position.z);
                if (playerRb != null)
                {
                    playerRb.velocity = new Vector2(0f, playerRb.velocity.y);
                }
                yield return null;
            }
            IsWalkingIn = false;

            RestoreControl();
        }

        private Image CreateFadeOverlay()
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return null;

            fadeOverlayObj = new GameObject("_StageIntroFade", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fadeOverlayObj.transform.SetParent(canvas.transform, false);
            fadeOverlayObj.transform.SetAsLastSibling();

            RectTransform rt = fadeOverlayObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = fadeOverlayObj.GetComponent<Image>();
            img.color = Color.black;
            img.raycastTarget = false;
            return img;
        }

        private void RestoreControl()
        {
            IsIntroPlaying = false;
            IsWalkingIn = false;
            if (!introActive) return;
            introActive = false;

            if (cameraFollow != null && playerTransform != null)
            {
                cameraFollow.target = playerTransform;
            }
            if (playerController != null) playerController.enabled = true;
            if (playerCombat != null) playerCombat.enabled = true;

            if (cameraAnchor != null) Destroy(cameraAnchor);
            if (fadeOverlayObj != null) Destroy(fadeOverlayObj);
        }

        private void OnDisable()
        {
            RestoreControl();
        }

        private void OnDestroy()
        {
            RestoreControl();
        }
    }
}
