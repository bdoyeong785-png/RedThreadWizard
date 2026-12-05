using UnityEngine;

public class FlyingEnemy : EnemyBase
{
    [Header("공중 이동 설정")]
    public float moveSpeed = 2.5f;
    public float detectRange = 14f;

    [Header("원거리 공격 설정")]
    public GameObject enemyBulletPrefab; // ★ 적 총알 프리팹 연결
    public Transform firePoint;          // ★ 총알이 나갈 위치 (비워두면 몸 중심에서 발사)
    public float attackRange = 10f;      // 수평 사거리 (X축 기준)
    public float fireCooldown = 2.5f;    // 발사 간격(초)

    private float nextFireTime = 0f;
    private float fixedY;

    void Start()
    {
        fixedY = transform.position.y;

        // 부모(EnemyBase)에서 플레이어를 못 찾았을 경우를 대비한 안전장치
        if (playerTransform == null)
        {
            PlayerStats player = FindObjectOfType<PlayerStats>();
            if (player != null)
            {
                playerTransform = player.transform;
            }
        }
    }

    void Update()
    {
        if (playerTransform == null) return;

        // 높이(Y) 차이 때문에 사거리가 안 닿는 문제를 막기 위해 수평 거리(X축) 기준으로 판정
        float horizontalDist = Mathf.Abs(playerTransform.position.x - transform.position.x);

        if (horizontalDist <= detectRange)
        {
            // Y축(높이)은 fixedY로 고정하고, X축(좌우)만 플레이어를 따라 이동
            Vector3 targetPos = new Vector3(playerTransform.position.x, fixedY, transform.position.z);
            transform.position = Vector3.MoveTowards(transform.position, targetPos, moveSpeed * Time.deltaTime);

            // 플레이어 방향 바라보기 (좌우 반전)
            float dirX = playerTransform.position.x - transform.position.x;
            if (Mathf.Abs(dirX) > 0.05f)
            {
                float sign = Mathf.Sign(dirX);
                transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x) * sign, transform.localScale.y, transform.localScale.z);
            }

            // 수평 사거리 안이고 쿨타임이 찼으면 총알 발사
            if (horizontalDist <= attackRange && Time.time >= nextFireTime)
            {
                ShootAtPlayer();
                nextFireTime = Time.time + fireCooldown;
            }
        }
    }

    void ShootAtPlayer()
    {
        if (enemyBulletPrefab == null)
        {
            Debug.LogWarning("[FlyingEnemy] 인스펙터에서 Enemy Bullet Prefab을 연결해주세요!");
            return;
        }

        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
        Vector2 shootDir = ((Vector2)playerTransform.position - (Vector2)spawnPos).normalized;

        GameObject bulletObj = Instantiate(enemyBulletPrefab, spawnPos, Quaternion.identity);
        EnemyBullet bullet = bulletObj.GetComponent<EnemyBullet>();
        if (bullet != null)
        {
            bullet.Init(shootDir);
        }
    }
}