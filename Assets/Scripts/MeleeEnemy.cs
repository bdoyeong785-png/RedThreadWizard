using UnityEngine;

public class MeleeEnemy : EnemyBase
{
    public float moveSpeed = 3f;
    public float detectRange = 8f;

    private MonsterVideoController videoController;

    protected virtual void Start()
    {
        videoController = GetComponent<MonsterVideoController>();
    }

    void Update()
    {
        if (playerTransform == null) return;

        float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);

        // 감지 범위 내에 들어오면 플레이어를 향해 이동
        if (distanceToPlayer <= detectRange)
        {
            Vector3 direction = (playerTransform.position - transform.position).normalized;
            transform.position += new Vector3(direction.x, 0f, 0f) * moveSpeed * Time.deltaTime;
        }
    }

    // 맞았을 때 주인공처럼 빨간색으로 깜빡이도록 호출
    public override void TakeDamage(int damage) // EnemyBase의 매개변수 타입(int/float)에 맞추세요
    {
        base.TakeDamage(damage); // 기존 체력 감소, 사망 처리 실행

        if (videoController != null)
        {
            videoController.TriggerHitFlash();
        }
    }
}