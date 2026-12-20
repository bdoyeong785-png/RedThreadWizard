using UnityEngine;

public class MeleeEnemy : EnemyBase
{
    public float moveSpeed = 3.2f;

    private MonsterVideoController videoController;
    private EnemyOrganicMotion2D organicMotion;

    protected virtual void Start()
    {
        videoController = GetComponent<MonsterVideoController>();
        organicMotion = GetComponent<EnemyOrganicMotion2D>();
        if (organicMotion == null) organicMotion = gameObject.AddComponent<EnemyOrganicMotion2D>();
    }

    void Update()
    {
        if (playerTransform == null) return;

        // 인식 범위/시야 제한 없이 항상 플레이어를 향해 유기적으로 추격
        if (organicMotion != null)
        {
            Vector2 vel = organicMotion.ComputeOrganicMove(playerTransform.position, moveSpeed, false);
            transform.position += new Vector3(vel.x, 0f, 0f) * Time.deltaTime;
            return;
        }

        Vector3 direction = (playerTransform.position - transform.position).normalized;
        transform.position += new Vector3(direction.x, 0f, 0f) * moveSpeed * Time.deltaTime;
    }

    public override void TakeDamage(int damage)
    {
        base.TakeDamage(damage);

        if (videoController != null)
        {
            videoController.TriggerHitFlash();
        }
    }
}
