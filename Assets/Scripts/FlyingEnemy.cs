using System.Collections.Generic;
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

    // ★ 현재 플레이어를 추적/공격 중인 공중형 몬스터들을 공유해서 관리
    private static List<FlyingEnemy> activeAttackers = new List<FlyingEnemy>();
    private const int maxActiveAttackers = 2; // 한 번에 최대 2마리만 활성화

    void Start()
    {
        fixedY = transform.position.y;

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

        // 죽어서 삭제된 항목이 리스트에 남아있지 않도록 정리
        activeAttackers.RemoveAll(e => e == null);

        float horizontalDist = Mathf.Abs(playerTransform.position.x - transform.position.x);

        if (horizontalDist <= detectRange)
        {
            // 아직 2마리가 안 찼으면 나를 활성 목록에 등록
            if (!activeAttackers.Contains(this) && activeAttackers.Count < maxActiveAttackers)
            {
                activeAttackers.Add(this);
            }
        }
        else
        {
            // 사거리 밖으로 멀어지면 목록에서 빠짐
            activeAttackers.Remove(this);
        }

        // ★ 내 이름이 활성 목록(최대 2마리)에 있을 때만 이동 및 발사!
        if (activeAttackers.Contains(this))
        {
            Vector3 targetPos = new Vector3(playerTransform.position.x, fixedY, transform.position.z);
            transform.position = Vector3.MoveTowards(transform.position, targetPos, moveSpeed * Time.deltaTime);

            float dirX = playerTransform.position.x - transform.position.x;
            if (Mathf.Abs(dirX) > 0.05f)
            {
                float sign = Mathf.Sign(dirX);
                transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x) * sign, transform.localScale.y, transform.localScale.z);
            }

            if (horizontalDist <= attackRange && Time.time >= nextFireTime)
            {
                ShootAtPlayer();
                nextFireTime = Time.time + fireCooldown;
            }
        }
    }

    void OnDestroy()
    {
        // 죽을 때 목록에서 빼서 대기 중인 다른 공중형 몬스터가 올 수 있게 함
        activeAttackers.Remove(this);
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