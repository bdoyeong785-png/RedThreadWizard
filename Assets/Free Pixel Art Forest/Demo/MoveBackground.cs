using UnityEngine;

namespace MoveBackground_asset_test
{
    public class MoveBackground : MonoBehaviour
    {
        [Header("입체 스크롤 비율 (0 = 완전 고정, 0.2~0.8 = 카메라 따라 입체 이동, 1 = 카메라와 함께 이동)")]
        [Range(0f, 1f)]
        public float parallaxFactor = 0.5f;

        [Header("카메라 연결 (비워두면 씬의 카메라를 자동으로 찾습니다)")]
        public Transform targetCamera;

        private float spriteWidth;
        private float startPosX;
        private bool isClone = false;

        void Start()
        {
            // 1. 카메라가 비어있으면 MainCamera 또는 활성화된 첫 번째 카메라 자동 연결
            if (targetCamera == null)
            {
                if (Camera.main != null)
                {
                    targetCamera = Camera.main.transform;
                }
                else
                {
                    Camera foundCam = FindObjectOfType<Camera>();
                    if (foundCam != null) targetCamera = foundCam.transform;
                }
            }

            startPosX = transform.position.x;

            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                spriteWidth = sr.bounds.size.x;
            }

            // 2. 배경이 끊기지 않도록 좌/우 무한 스크롤용 복제본 자동 생성 (원본만 1회 실행)
            if (!isClone && spriteWidth > 0f)
            {
                CreateLoopClone(-spriteWidth);
                CreateLoopClone(spriteWidth);
            }
        }

        void CreateLoopClone(float offsetX)
        {
            GameObject clone = Instantiate(gameObject, transform.parent);
            clone.name = gameObject.name + "_Loop";
            clone.transform.position = new Vector3(
                transform.position.x + offsetX,
                transform.position.y,
                transform.position.z
            );

            MoveBackground cloneScript = clone.GetComponent<MoveBackground>();
            if (cloneScript != null)
            {
                cloneScript.isClone = true;
                cloneScript.targetCamera = targetCamera;
            }
        }

        void LateUpdate()
        {
            if (targetCamera == null || spriteWidth <= 0f) return;

            // 카메라 이동량에 비례하여 배경 이동 (패럴랙스 스크롤)
            float temp = targetCamera.position.x * (1f - parallaxFactor);
            float dist = targetCamera.position.x * parallaxFactor;

            transform.position = new Vector3(startPosX + dist, transform.position.y, transform.position.z);

            // 카메라가 배경 한 장 너비를 벗어나면 반대편으로 재배치하여 무한 스크롤
            if (temp > startPosX + spriteWidth)
            {
                startPosX += spriteWidth;
            }
            else if (temp < startPosX - spriteWidth)
            {
                startPosX -= spriteWidth;
            }
        }
    }
}