using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    [Header("근접 공격 (Z 키)")]
    public Transform attackPoint;
    public float attackRange = 1.2f;
    public LayerMask enemyLayer;
    public int meleeDamage = 10;
    public float meleeRate = 0.4f;
    private float nextMeleeTime = 0f;

    [Header("마법 영창 & 발사 (X 키)")]
    public GameObject magicBulletPrefab; // Project 창의 MagicBullet 프리팹 연결
    public Transform wandTip;            // Player 자식 WandTip 연결
    public float castTime = 0.5f;        // 영창 필요 시간
    public float mpCost = 15f;

    [Header("부채꼴 발사 설정")]
    public int bulletCount = 3;          // 한 번에 나갈 탄환 개수
    public float spreadAngle = 30f;      // 부채꼴 전체 각도

    private bool isCasting = false;
    private float currentCastTimer = 0f;
    private SpriteRenderer[] allSprites;
    private PlayerStats stats;

    void Awake()
    {
        allSprites = GetComponentsInChildren<SpriteRenderer>(true);
        stats = GetComponent<PlayerStats>();
    }

    void Update()
    {
        // 보호막 전개 중이거나 구르기 중에는 공격 및 영창 불가
        if (stats != null && (stats.isShieldActive || stats.isRolling))
        {
            if (isCasting) CancelCast();
            return;
        }

        // 1. Z키 근접 공격
        if (Input.GetKeyDown(KeyCode.Z) && Time.time >= nextMeleeTime && !isCasting)
        {
            MeleeAttack();
            nextMeleeTime = Time.time + meleeRate;
        }

        // 2. X키 누르기 시작 (영창 시작)
        if (Input.GetKeyDown(KeyCode.X))
        {
            if (stats != null && stats.currentMp < mpCost)
            {
                Debug.LogWarning("[경고] 마나가 부족하여 영창할 수 없습니다!");
                return;
            }

            isCasting = true;
            if (stats != null) stats.isCasting = true;
            currentCastTimer = 0f;
            Debug.Log("[시스템] 영창 시작!");
        }

        // 3. X키 누르고 있는 동안 (차징)
        if (Input.GetKey(KeyCode.X) && isCasting)
        {
            currentCastTimer += Time.deltaTime;
            float chargeRatio = Mathf.Clamp01(currentCastTimer / castTime);
            SetCastColor(Color.Lerp(Color.white, Color.cyan, chargeRatio));
        }

        // 4. X키 뗄 때 발사
        if (Input.GetKeyUp(KeyCode.X) && isCasting)
        {
            if (currentCastTimer >= castTime)
            {
                Vector2 facingDir = transform.localScale.x >= 0 ? Vector2.right : Vector2.left;
                ShootMagic(facingDir);
            }
            else
            {
                Debug.LogWarning("[경고] 영창 시간이 부족해서 마법이 취소되었습니다!");
            }

            CancelCast();
        }
    }

    // ★ 피격 시 PlayerStats에서도 호출하는 영창 강제 취소 함수
    public void CancelCast()
    {
        isCasting = false;
        if (stats != null) stats.isCasting = false;
        currentCastTimer = 0f;
        SetCastColor(Color.white);
    }

    private void SetCastColor(Color color)
    {
        if (allSprites == null) return;
        foreach (SpriteRenderer sr in allSprites)
        {
            if (sr == null) continue;
            if (stats != null && stats.shieldObject != null && sr.gameObject == stats.shieldObject) continue;
            sr.color = color;
        }
    }

    void MeleeAttack()
    {
        Debug.Log("몽둥이 휘두르기!");
        if (attackPoint == null) return;

        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(attackPoint.position, attackRange, enemyLayer);

        foreach (Collider2D enemy in hitEnemies)
        {
            EnemyBase enemyComponent = enemy.GetComponent<EnemyBase>();
            if (enemyComponent != null) enemyComponent.TakeDamage(meleeDamage);

            BossController bossComponent = enemy.GetComponent<BossController>();
            if (bossComponent != null) bossComponent.TakeDamage(meleeDamage);
        }
    }

    void ShootMagic(Vector2 direction)
    {
        if (stats != null && !stats.UseMp(mpCost))
        {
            Debug.LogWarning("[경고] 마나가 부족하여 발사할 수 없습니다!");
            return;
        }

        if (magicBulletPrefab == null || wandTip == null)
        {
            Debug.LogError("[에러] MagicBulletPrefab 또는 WandTip이 Inspector에 연결되지 않았습니다!");
            return;
        }

        if (bulletCount <= 1)
        {
            SpawnBullet(direction);
            return;
        }

        float baseAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float startAngle = baseAngle - (spreadAngle * 0.5f);
        float angleStep = spreadAngle / (bulletCount - 1);

        for (int i = 0; i < bulletCount; i++)
        {
            float currentAngle = startAngle + (angleStep * i);
            float rad = currentAngle * Mathf.Deg2Rad;
            Vector2 bulletDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

            SpawnBullet(bulletDir);
        }

        Debug.Log($"[성공] 부채꼴 총알 {bulletCount}발 발사 성공!");
    }

    void SpawnBullet(Vector2 dir)
    {
        GameObject bulletObj = Instantiate(magicBulletPrefab, wandTip.position, Quaternion.identity);
        MagicBullet bullet = bulletObj.GetComponent<MagicBullet>();

        if (bullet != null) bullet.Init(dir);
    }
}