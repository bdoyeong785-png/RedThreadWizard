using System.Collections.Generic;
using UnityEngine;

public class MagicBullet : MonoBehaviour
{
    [Header("탄환 속성")]
    public float speed = 22f;
    public int damage = 35; // 영창 마법은 근접(10)보다 강력하게 설정!
    public float lifetime = 3.5f;

    [Header("연발/관통/유도 확장 (선택)")]
    public bool pierceEnemies = false;
    public int maxHits = 1;

    private Vector3 moveVector;
    private bool isFired = false;
    private int hitCount = 0;
    private HashSet<int> hitTargetIds;
    private Transform homingTarget;
    private float homingTurnRate = 0f;

    public void Init(Vector2 direction)
    {
        moveVector = direction.sqrMagnitude > 0.0001f ? (Vector3)direction.normalized : Vector3.right;

        float angle = Mathf.Atan2(moveVector.y, moveVector.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        hitCount = 0;
        if (pierceEnemies && hitTargetIds == null)
        {
            hitTargetIds = new HashSet<int>();
        }

        isFired = true;
        Destroy(gameObject, Mathf.Max(0.1f, lifetime));
    }

    public void Init(Vector2 direction, int overrideDamage, float overrideSpeed)
    {
        if (overrideDamage > 0) damage = overrideDamage;
        if (overrideSpeed > 0f) speed = overrideSpeed;
        Init(direction);
    }

    public void SetHomingTarget(Transform target, float turnDegreesPerSec = 420f)
    {
        homingTarget = target;
        homingTurnRate = Mathf.Max(0f, turnDegreesPerSec);
    }

    void Update()
    {
        if (!isFired) return;

        if (homingTarget != null && homingTurnRate > 0f)
        {
            Vector2 desired = ((Vector2)homingTarget.position - (Vector2)transform.position).normalized;
            if (desired.sqrMagnitude > 0.0001f)
            {
                float currentAngle = Mathf.Atan2(moveVector.y, moveVector.x) * Mathf.Rad2Deg;
                float targetAngle = Mathf.Atan2(desired.y, desired.x) * Mathf.Rad2Deg;
                float nextAngle = Mathf.MoveTowardsAngle(currentAngle, targetAngle, homingTurnRate * Time.deltaTime);
                float rad = nextAngle * Mathf.Deg2Rad;
                moveVector = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f);
                transform.rotation = Quaternion.Euler(0f, 0f, nextAngle);
            }
        }

        transform.position += moveVector * speed * Time.deltaTime;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision == null) return;

        int playerBulletLayer = LayerMask.NameToLayer("PlayerBullet");
        if (collision.CompareTag("Player") || (playerBulletLayer >= 0 && collision.gameObject.layer == playerBulletLayer))
            return;

        // 1. 일반 몬스터 타격
        EnemyBase enemy = collision.GetComponent<EnemyBase>();
        if (enemy != null)
        {
            int id = enemy.GetInstanceID();
            if (hitTargetIds != null && !hitTargetIds.Add(id)) return;

            enemy.TakeDamage(damage);
            hitCount++;
            if (!pierceEnemies || hitCount >= Mathf.Max(1, maxHits))
            {
                Destroy(gameObject);
            }
            return;
        }

        // 2. 보스 타격 (보스는 스턴 면역이므로 데미지만 적용)
        BossController boss = collision.GetComponent<BossController>();
        if (boss != null)
        {
            int id = boss.GetInstanceID();
            if (hitTargetIds != null && !hitTargetIds.Add(id)) return;

            boss.TakeDamage(damage);
            hitCount++;
            if (!pierceEnemies || hitCount >= Mathf.Max(1, maxHits))
            {
                Destroy(gameObject);
            }
            return;
        }

        // 3. 바닥/벽 충돌 (Layer 우선 + Tag 안전 체크)
        int groundLayer = LayerMask.NameToLayer("Ground");
        if ((groundLayer >= 0 && collision.gameObject.layer == groundLayer) || collision.CompareTag("Ground"))
        {
            Destroy(gameObject);
        }
    }
}
