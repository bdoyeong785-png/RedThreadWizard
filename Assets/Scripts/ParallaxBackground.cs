using UnityEngine;

public class ParallaxBackground : MonoBehaviour
{
    [Header("배경 전체 스크롤 속도 (양수: 왼쪽으로 흐름)")]
    public float scrollSpeed = 2f;

    [Header("이음새 겹침 보정 (지금 딱 붙은 숫자 그대로 두세요!)")]
    public float overlapOffset = 4.5f;

    private float stepWidth;
    private bool isClone = false;
    private Transform cam;

    void Start()
    {
        if (Camera.main != null) cam = Camera.main.transform;
        else
        {
            Camera found = FindObjectOfType<Camera>();
            if (found != null) cam = found.transform;
        }

        // 1. 자식 스프라이트 중 가장 넓은 가로 길이 계산
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
        float maxWorldWidth = 0f;

        foreach (SpriteRenderer sr in renderers)
        {
            if (sr.bounds.size.x > maxWorldWidth)
            {
                maxWorldWidth = sr.bounds.size.x;
            }
        }

        stepWidth = Mathf.Max(0.1f, maxWorldWidth - overlapOffset);

        // 2. 좌/우 복제본 자동 생성 (원본만 1회 실행)
        if (!isClone && stepWidth > 0f)
        {
            CreateLoopClone(-stepWidth);
            CreateLoopClone(stepWidth);
        }
    }

    void CreateLoopClone(float worldOffsetX)
    {
        Vector3 spawnPos = new Vector3(
            transform.position.x + worldOffsetX,
            transform.position.y,
            transform.position.z
        );

        GameObject clone = Instantiate(gameObject, spawnPos, transform.rotation);
        clone.transform.SetParent(transform.parent, true);
        clone.name = gameObject.name + "_Loop";

        ParallaxBackground cloneScript = clone.GetComponent<ParallaxBackground>();
        if (cloneScript != null)
        {
            cloneScript.isClone = true;
            cloneScript.scrollSpeed = scrollSpeed;
            cloneScript.overlapOffset = overlapOffset;
        }
    }

    void Update()
    {
        if (stepWidth <= 0f) return;

        // 1. 배경 그룹 전체가 왼쪽으로 계속 스크롤
        transform.position += Vector3.left * (scrollSpeed * Time.deltaTime);

        // 2. 원점(0)이 아니라 "현재 카메라 위치"를 기준으로 한 장 반 이상 뒤로 지나가면 맨 앞(오른쪽)으로 재배치!
        float camX = cam != null ? cam.position.x : 0f;
        float diffX = transform.position.x - camX;

        if (diffX <= -stepWidth * 1.5f)
        {
            transform.position += Vector3.right * (stepWidth * 3f);
        }
        else if (diffX >= stepWidth * 1.5f)
        {
            transform.position -= Vector3.right * (stepWidth * 3f);
        }
    }
}