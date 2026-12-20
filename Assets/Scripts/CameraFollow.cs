using System.Collections;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public static CameraFollow Instance;

    [Header("추적 대상 (Player)")]
    public Transform target;

    [Header("시야 구도 (진행 방향인 우측이 넓게 보이도록 X: +3)")]
    public Vector3 offset = new Vector3(3.0f, 1.2f, -10f);
    public float smoothSpeed = 6f;

    [Header("카메라 이동 한계선 (맵 끝에서 카메라가 허공 비추는 것 방지)")]
    public bool useBounds = false;
    public float minX = -5f;
    public float maxX = 100f;
    public float minY = -2f;
    public float maxY = 15f;

    [Header("보스전 고정 모드")]
    public bool isBossFight = false;
    public Vector3 bossRoomCenter;

    // 화면 흔들림(Camera Shake)용 오프셋
    private Vector3 shakeOffset = Vector3.zero;
    private Coroutine shakeCoroutine;

    void Awake()
    {
        if (Instance == null) Instance = this;
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPosition;

        if (isBossFight)
        {
            // 보스전: 보스방 중앙에 카메라 고정
            desiredPosition = new Vector3(bossRoomCenter.x, bossRoomCenter.y, -10f);
        }
        else
        {
            // 일반 진행: 플레이어 추적 + 우측 시야 확보
            desiredPosition = target.position + offset;

            if (useBounds)
            {
                desiredPosition.x = Mathf.Clamp(desiredPosition.x, minX, maxX);
                desiredPosition.y = Mathf.Clamp(desiredPosition.y, minY, maxY);
            }
        }

        // 부드러운 카메라 이동 후 흔들림 오프셋 합산
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        transform.position = smoothedPosition + shakeOffset;
    }

    public void EnterBossRoom(Vector3 centerPos)
    {
        bossRoomCenter = centerPos;
        isBossFight = true;
    }

    // 외부에서 호출하는 화면 흔들림 함수 (duration: 지속시간, magnitude: 흔들림 강도)
    public void Shake(float duration = 0.2f, float magnitude = 0.25f)
    {
        if (shakeCoroutine != null)
        {
            StopCoroutine(shakeCoroutine);
        }
        shakeCoroutine = StartCoroutine(ShakeRoutine(duration, magnitude));
    }

    private IEnumerator ShakeRoutine(float duration, float magnitude)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            // 시간이 지날수록 흔들림이 자연스럽게 잦아들도록 감쇠(damper) 적용
            float damper = 1f - (elapsed / duration);
            float x = Random.Range(-1f, 1f) * magnitude * damper;
            float y = Random.Range(-1f, 1f) * magnitude * damper;

            shakeOffset = new Vector3(x, y, 0f);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        shakeOffset = Vector3.zero;
        shakeCoroutine = null;
    }
}
