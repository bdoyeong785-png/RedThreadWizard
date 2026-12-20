using System.Collections.Generic;
using UnityEngine;

public class FlyingEnemy : EnemyBase
{
    [Header("공중 이동 설정")]
    public float moveSpeed = 2.8f;

    [Header("원거리 공격 설정")]
    public GameObject enemyBulletPrefab;
    public Transform firePoint;
    public float attackRange = 13f;
    public float fireCooldown = 2.4f;

    private float nextFireTime = 0f;
    private float fixedY;
    private EnemyOrganicMotion2D organicMotion;

    private static List<FlyingEnemy> activeAttackers = new List<FlyingEnemy>();
    private const int maxActiveAttackers = 4;

    void Start()
    {
        fixedY = transform.position.y;
        organicMotion = GetComponent<EnemyOrganicMotion2D>();
        if (organicMotion == null) organicMotion = gameObject.AddComponent<EnemyOrganicMotion2D>();

        if (playerTransform == null)
        {
            PlayerStats player = FindObjectOfType<PlayerStats>();
            if (player != null) playerTransform = player.transform;
        }
    }

    void Update()
    {
        if (playerTransform == null) return;

        activeAttackers.RemoveAll(e => e == null);

        // 인식 범위 제한 없이 활성 슬롯에 즉시 등록해 추격
        if (!activeAttackers.Contains(this) && activeAttackers.Count < maxActiveAttackers)
        {
            activeAttackers.Add(this);
        }

        if (activeAttackers.Contains(this))
        {
            Vector2 desiredPos = new Vector2(playerTransform.position.x, fixedY);
            if (organicMotion != null)
            {
                Vector2 vel = organicMotion.ComputeOrganicMove(desiredPos, moveSpeed, true);
                transform.position += new Vector3(vel.x, vel.y * 0.45f, 0f) * Time.deltaTime;
            }
            else
            {
                Vector3 targetPos = new Vector3(playerTransform.position.x, fixedY, transform.position.z);
                transform.position = Vector3.MoveTowards(transform.position, targetPos, moveSpeed * Time.deltaTime);
            }

            float horizontalDist = Mathf.Abs(playerTransform.position.x - transform.position.x);
            if (horizontalDist <= attackRange && Time.time >= nextFireTime)
            {
                ShootAtPlayer();
                nextFireTime = Time.time + fireCooldown;
            }
        }
    }

    void OnDestroy()
    {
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
        Vector2 targetPos = organicMotion != null
            ? organicMotion.GetPredictedTargetPosition(playerTransform)
            : (Vector2)playerTransform.position;
        Vector2 shootDir = (targetPos - (Vector2)spawnPos).normalized;

        GameObject bulletObj = Instantiate(enemyBulletPrefab, spawnPos, Quaternion.identity);
        EnemyBullet bullet = bulletObj.GetComponent<EnemyBullet>();
        if (bullet != null)
        {
            bullet.Init(shootDir);
        }
    }
}
