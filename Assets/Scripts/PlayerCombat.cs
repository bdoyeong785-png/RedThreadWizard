using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    public enum ChantMagicMode
    {
        LaserAndBurst,
        BurstOnly,
        LaserOnly
    }

    [Header("근접 공격 (Z 키)")]
    public Transform attackPoint;
    public float attackRange = 2.4f;       // 근접 사거리 확장
    public LayerMask enemyLayer;
    public int meleeDamage = 12;
    public float meleeRate = 0.35f;
    private float nextMeleeTime = 0f;

    [Header("공중 공격 피사체 (W+Z 또는 E 키, MP 0)")]
    public float antiAirCooldown = 0.35f;
    public int antiAirDamage = 18;
    public float antiAirSpeed = 24f;
    public float antiAirSearchRange = 18f;
    private float nextAntiAirTime = 0f;

    [Header("마법 영창 & 발사 (X 키, W/↑로 대각선·상단 조준)")]
    public GameObject magicBulletPrefab;   // Project 창의 MagicBullet 프리팹 연결
    public Transform wandTip;              // Player 자식 WandTip 연결
    public float castTime = 0.5f;          // 영창 필요 시간
    public float mpCost = 15f;
    public float magicCooldown = 0.4f;     // 영창 마법 발사 후 쿨다운(초)
    public ChantMagicMode chantMagicMode = ChantMagicMode.LaserAndBurst;

    [Header("부채꼴 발사 설정 (기존 호환)")]
    public int bulletCount = 3;
    public float spreadAngle = 30f;

    [Header("영창 레이저 설정 (전방/상단 관통 빔)")]
    public float laserRange = 19f;         // 레이저 사거리 확장
    public float laserWidth = 0.72f;
    public int laserDamage = 28;
    public float laserDuration = 0.28f;
    public Color laserCoreColor = new Color(0.75f, 0.98f, 1f, 1f);
    public Color laserEdgeColor = new Color(0.58f, 0.24f, 0.98f, 0.92f);

    [Header("영창 연발 탄막 + 대공 유도탄 설정")]
    public int burstCount = 5;             // 전방 직선 연발 탄환 수
    public float burstInterval = 0.07f;    // 연발 간격(초)
    public float burstVerticalJitter = 0.16f; // 바닥으로 꽂히지 않게 수평선 기준 미세 높이 편차
    public int burstBulletDamage = 18;
    public int chantAntiAirCount = 2;      // 영창 발사 시 공중 적 자동 추격탄 추가 수

    private bool isCasting = false;
    private float currentCastTimer = 0f;
    private float nextMagicTime = 0f;
    private SpriteRenderer[] allSprites;
    private PlayerStats stats;

    private Coroutine laserCoroutine;
    private Coroutine burstCoroutine;

    // 다층 레이저 + 다채로운 마법진/파티클 연출
    private LineRenderer laserCoreLine;
    private LineRenderer laserAuraLine;
    private LineRenderer outerMagicRing;
    private LineRenderer innerMagicRing;
    private ParticleSystem chantParticles;
    private Material vfxLineMaterial;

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

        bool aimUpHeld = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);

        // 0. 전용 공중 공격 피사체 (E 키 또는 W/↑ + Z 키, MP 소모 없음)
        if ((Input.GetKeyDown(KeyCode.E) || (aimUpHeld && Input.GetKeyDown(KeyCode.Z)))
            && Time.time >= nextAntiAirTime && !isCasting)
        {
            FireAntiAirShot();
            nextAntiAirTime = Time.time + antiAirCooldown;
        }
        // 1. Z키 근접 공격
        else if (Input.GetKeyDown(KeyCode.Z) && Time.time >= nextMeleeTime && !isCasting)
        {
            MeleeAttack();
            nextMeleeTime = Time.time + meleeRate;
        }

        // 2. X키 누르기 시작 (영창 시작)
        if (Input.GetKeyDown(KeyCode.X))
        {
            if (Time.time < nextMagicTime)
                return;

            if (stats != null && stats.currentMp < mpCost)
            {
                Debug.LogWarning("[경고] 마나가 부족하여 영창할 수 없습니다!");
                return;
            }

            isCasting = true;
            if (stats != null) stats.isCasting = true;
            currentCastTimer = 0f;
            StartChantRings();
            Debug.Log("[시스템] 영창 시작!");
        }

        // 3. X키 누르고 있는 동안 (차징 + 다채로운 마법진 회전/파티클)
        if (Input.GetKey(KeyCode.X) && isCasting)
        {
            if (stats != null && stats.currentMp < mpCost)
            {
                Debug.LogWarning("[경고] 마나가 부족하여 영창이 취소되었습니다!");
                CancelCast();
                return;
            }

            currentCastTimer += Time.deltaTime;
            float safeCastTime = Mathf.Max(0.05f, castTime);
            float chargeRatio = Mathf.Clamp01(currentCastTimer / safeCastTime);
            SetCastColor(Color.Lerp(Color.white, Color.cyan, chargeRatio));
            UpdateChantRings(chargeRatio);
        }

        // 4. X키 뗄 때 발사
        if (Input.GetKeyUp(KeyCode.X) && isCasting)
        {
            float safeCastTime = Mathf.Max(0.05f, castTime);
            if (currentCastTimer >= safeCastTime)
            {
                Vector2 aimDir = GetAimDirection(aimUpHeld);
                ShootMagic(aimDir);
            }
            else
            {
                Debug.LogWarning("[경고] 영창 시간이 부족해서 마법이 취소되었습니다!");
            }

            CancelCast();
        }
    }

    private Vector2 GetAimDirection(bool aimUpHeld)
    {
        float facingSign = transform.localScale.x >= 0f ? 1f : -1f;
        if (!aimUpHeld) return new Vector2(facingSign, 0f);

        float horiz = Input.GetAxisRaw("Horizontal");
        if (Mathf.Abs(horiz) > 0.1f)
            return new Vector2(Mathf.Sign(horiz), 0.85f).normalized;

        return new Vector2(facingSign * 0.45f, 1f).normalized;
    }

    // ★ 피격 시 PlayerStats에서도 호출하는 영창 강제 취소 함수
    public void CancelCast()
    {
        isCasting = false;
        if (stats != null) stats.isCasting = false;
        currentCastTimer = 0f;
        SetCastColor(Color.white);
        HideChantRings();
    }

    private void OnDisable()
    {
        CancelCast();
        StopActiveMagicRoutines();
    }

    private void OnDestroy()
    {
        StopActiveMagicRoutines();
        if (vfxLineMaterial != null)
        {
            Destroy(vfxLineMaterial);
            vfxLineMaterial = null;
        }
    }

    private void StopActiveMagicRoutines()
    {
        if (laserCoroutine != null)
        {
            StopCoroutine(laserCoroutine);
            laserCoroutine = null;
        }
        if (burstCoroutine != null)
        {
            StopCoroutine(burstCoroutine);
            burstCoroutine = null;
        }
        if (laserCoreLine != null) laserCoreLine.enabled = false;
        if (laserAuraLine != null) laserAuraLine.enabled = false;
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
            if (enemy == null) continue;

            EnemyBase enemyComponent = enemy.GetComponent<EnemyBase>();
            if (enemyComponent != null) enemyComponent.TakeDamage(meleeDamage);

            BossController bossComponent = enemy.GetComponent<BossController>();
            if (bossComponent != null) bossComponent.TakeDamage(meleeDamage);
        }
    }

    void FireAntiAirShot()
    {
        if (magicBulletPrefab == null || wandTip == null) return;

        Transform aerialTarget = FindNearestAerialEnemy();
        float facingSign = transform.localScale.x >= 0f ? 1f : -1f;
        Vector2 dir = aerialTarget != null
            ? ((Vector2)aerialTarget.position - (Vector2)wandTip.position).normalized
            : new Vector2(facingSign * 0.5f, 0.866f).normalized;

        SpawnBullet(wandTip.position, dir, antiAirDamage, antiAirSpeed, aerialTarget, 0.48f);
        if (chantParticles != null) chantParticles.Emit(8);
    }

    Transform FindNearestAerialEnemy()
    {
        FlyingEnemy[] flyers = FindObjectsOfType<FlyingEnemy>();
        Transform best = null;
        float bestDist = antiAirSearchRange;

        foreach (FlyingEnemy f in flyers)
        {
            if (f == null) continue;
            float d = Vector2.Distance(transform.position, f.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = f.transform;
            }
        }
        return best;
    }

    void ShootMagic(Vector2 direction)
    {
        if (Time.time < nextMagicTime)
            return;

        if (stats != null && !stats.UseMp(mpCost))
        {
            Debug.LogWarning("[경고] 마나가 부족하여 발사할 수 없습니다!");
            return;
        }

        if (wandTip == null)
        {
            Debug.LogError("[에러] WandTip이 Inspector에 연결되지 않았습니다!");
            return;
        }

        nextMagicTime = Time.time + Mathf.Max(0.05f, magicCooldown);
        Vector2 safeDir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;

        // 발사 순간 마법진 파티클 폭발
        if (chantParticles != null) chantParticles.Emit(24);

        // 1. 전방/조준 방향 관통 레이저 발사
        if (chantMagicMode == ChantMagicMode.LaserAndBurst || chantMagicMode == ChantMagicMode.LaserOnly)
        {
            if (laserCoroutine != null) StopCoroutine(laserCoroutine);
            laserCoroutine = StartCoroutine(FireLaserRoutine(safeDir));
        }

        // 2. 연발 탄막 + 공중 자동 추격탄 발사
        if (chantMagicMode == ChantMagicMode.LaserAndBurst || chantMagicMode == ChantMagicMode.BurstOnly)
        {
            if (magicBulletPrefab == null)
            {
                Debug.LogError("[에러] MagicBulletPrefab이 Inspector에 연결되지 않았습니다!");
                return;
            }

            if (burstCoroutine != null) StopCoroutine(burstCoroutine);
            burstCoroutine = StartCoroutine(FireBurstRoutine(safeDir));
        }
    }

    private IEnumerator FireLaserRoutine(Vector2 dir)
    {
        if (wandTip == null)
        {
            laserCoroutine = null;
            yield break;
        }

        EnsureVfxObjects();

        Vector2 origin = wandTip.position;
        float beamLen = Mathf.Max(2f, laserRange);
        float beamW = Mathf.Clamp(laserWidth, 0.15f, 3f);

        int hitMask = enemyLayer.value != 0 ? enemyLayer.value : ~0;
        RaycastHit2D[] hits = Physics2D.BoxCastAll(origin, new Vector2(0.3f, beamW), 0f, dir, beamLen, hitMask);
        HashSet<int> damagedIds = new HashSet<int>();

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.CompareTag("Player")) continue;

            EnemyBase enemy = hit.collider.GetComponent<EnemyBase>();
            if (enemy != null && damagedIds.Add(enemy.GetInstanceID()))
            {
                enemy.TakeDamage(laserDamage);
                continue;
            }

            BossController boss = hit.collider.GetComponent<BossController>();
            if (boss != null && damagedIds.Add(boss.GetInstanceID()))
            {
                boss.TakeDamage(laserDamage);
            }
        }

        float dur = Mathf.Clamp(laserDuration, 0.06f, 1.5f);
        float elapsed = 0f;
        if (laserCoreLine != null && laserAuraLine != null)
        {
            laserCoreLine.enabled = true;
            laserAuraLine.enabled = true;

            while (elapsed < dur)
            {
                if (wandTip == null || laserCoreLine == null || laserAuraLine == null) break;

                Vector3 startPos = wandTip.position;
                Vector3 endPos = startPos + (Vector3)(dir * beamLen);
                startPos.z = -0.15f;
                endPos.z = -0.15f;

                float t = elapsed / dur;
                float pulse = 1f + Mathf.Sin(elapsed * 55f) * 0.12f;
                float auraW = Mathf.Lerp(beamW * 0.9f, 0.05f, t) * pulse;
                float coreW = Mathf.Lerp(beamW * 0.38f, 0.02f, t) * pulse;

                laserAuraLine.SetPosition(0, startPos);
                laserAuraLine.SetPosition(1, endPos);
                laserAuraLine.startWidth = auraW;
                laserAuraLine.endWidth = auraW * 0.75f;

                laserCoreLine.SetPosition(0, startPos);
                laserCoreLine.SetPosition(1, endPos);
                laserCoreLine.startWidth = coreW;
                laserCoreLine.endWidth = coreW * 0.7f;

                elapsed += Time.deltaTime;
                yield return null;
            }

            if (laserCoreLine != null) laserCoreLine.enabled = false;
            if (laserAuraLine != null) laserAuraLine.enabled = false;
        }

        laserCoroutine = null;
    }

    private IEnumerator FireBurstRoutine(Vector2 baseDir)
    {
        int count = Mathf.Clamp(burstCount, 1, 15);
        float interval = Mathf.Clamp(burstInterval, 0.02f, 0.5f);

        // 1) 전방 직선 안정 연발 (바닥으로 꽂히지 않도록 수평선 위주로 정돈)
        for (int i = 0; i < count; i++)
        {
            if (magicBulletPrefab == null || wandTip == null) break;

            float yOffset = ((i % 3) - 1) * burstVerticalJitter;
            Vector3 spawnPos = wandTip.position + new Vector3(0f, yOffset, 0f);
            SpawnBullet(spawnPos, baseDir, burstBulletDamage, 24f, null, 0.52f);

            if (i < count - 1)
            {
                yield return new WaitForSeconds(interval);
            }
        }

        // 2) 공중 적 대응 자동 대공 유도탄 추가 발사
        int antiAirShots = Mathf.Clamp(chantAntiAirCount, 0, 4);
        if (antiAirShots > 0 && wandTip != null && magicBulletPrefab != null)
        {
            Transform aerialTarget = FindNearestAerialEnemy();
            float facingSign = transform.localScale.x >= 0f ? 1f : -1f;
            for (int a = 0; a < antiAirShots; a++)
            {
                float angleDeg = (a == 0) ? 38f : 58f;
                float rad = angleDeg * Mathf.Deg2Rad;
                Vector2 upDir = new Vector2(Mathf.Cos(rad) * facingSign, Mathf.Sin(rad));
                SpawnBullet(wandTip.position + Vector3.up * 0.2f, upDir, antiAirDamage, antiAirSpeed, aerialTarget, 0.45f);
            }
        }

        Debug.Log($"[성공] 영창 마법 발사 완료 (모드: {chantMagicMode}, 연발: {count}발 + 대공: {antiAirShots}발)");
        burstCoroutine = null;
    }

    void SpawnBullet(Vector3 pos, Vector2 dir, int overrideDamage, float overrideSpeed, Transform homingTarget, float uniformScale)
    {
        if (magicBulletPrefab == null) return;

        GameObject bulletObj = Instantiate(magicBulletPrefab, pos, Quaternion.identity);
        if (uniformScale > 0.05f)
        {
            bulletObj.transform.localScale = new Vector3(uniformScale, uniformScale, 1f);
        }

        MagicBullet bullet = bulletObj.GetComponent<MagicBullet>();
        if (bullet != null)
        {
            bullet.Init(dir, overrideDamage, overrideSpeed);
            if (homingTarget != null)
            {
                bullet.SetHomingTarget(homingTarget, 480f);
            }
        }
    }

    // =========================================================================
    // 다채로운 마법진(이중 역회전 룬 링 + 파티클) 및 이중 레이저 생성/구동
    // =========================================================================
    private void EnsureVfxObjects()
    {
        if (wandTip == null) return;

        if (vfxLineMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null) vfxLineMaterial = new Material(shader);
        }

        if (laserAuraLine == null)
            laserAuraLine = CreateOrGetLine("ArcaneLaserAura", 14, 2, true,
                new Color(0.55f, 0.22f, 0.98f, 0.85f), new Color(0.25f, 0.78f, 1f, 0.1f));

        if (laserCoreLine == null)
            laserCoreLine = CreateOrGetLine("ArcaneLaserCore", 15, 2, true,
                Color.white, laserCoreColor);

        if (outerMagicRing == null)
        {
            outerMagicRing = CreateOrGetLine("ArcaneRing_Outer", 12, 33, false,
                new Color(0.95f, 0.80f, 0.42f, 0.9f), new Color(0.62f, 0.30f, 1f, 0.9f));
            outerMagicRing.loop = true;
            outerMagicRing.startWidth = 0.07f;
            outerMagicRing.endWidth = 0.07f;
        }

        if (innerMagicRing == null)
        {
            innerMagicRing = CreateOrGetLine("ArcaneRing_Inner", 13, 7, false,
                new Color(0.45f, 0.96f, 1f, 0.95f), new Color(0.85f, 0.98f, 1f, 0.95f));
            innerMagicRing.loop = true;
            innerMagicRing.startWidth = 0.055f;
            innerMagicRing.endWidth = 0.055f;
        }

        if (chantParticles == null)
        {
            Transform pt = wandTip.Find("ArcaneChantSparks");
            GameObject pObj = pt != null ? pt.gameObject : new GameObject("ArcaneChantSparks");
            if (pt == null) pObj.transform.SetParent(wandTip, false);

            chantParticles = pObj.GetComponent<ParticleSystem>();
            if (chantParticles == null) chantParticles = pObj.AddComponent<ParticleSystem>();

            var main = chantParticles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 0.45f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.45f, 0.96f, 1f, 1f),
                new Color(0.76f, 0.42f, 1f, 1f));
            main.maxParticles = 60;

            var emission = chantParticles.emission;
            emission.rateOverTime = 28f;

            var shape = chantParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.65f;

            var psr = pObj.GetComponent<ParticleSystemRenderer>();
            if (psr != null && vfxLineMaterial != null)
            {
                psr.material = vfxLineMaterial;
                psr.sortingOrder = 16;
            }
            chantParticles.Stop();
        }
    }

    private LineRenderer CreateOrGetLine(string childName, int sortOrder, int posCount, bool worldSpace, Color c0, Color c1)
    {
        Transform t = wandTip.Find(childName);
        GameObject obj = t != null ? t.gameObject : new GameObject(childName);
        if (t == null) obj.transform.SetParent(wandTip, false);

        LineRenderer lr = obj.GetComponent<LineRenderer>();
        if (lr == null) lr = obj.AddComponent<LineRenderer>();

        lr.positionCount = posCount;
        lr.useWorldSpace = worldSpace;
        lr.sortingOrder = sortOrder;
        lr.numCapVertices = 4;
        if (vfxLineMaterial != null) lr.material = vfxLineMaterial;

        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] { new GradientColorKey(c0, 0f), new GradientColorKey(c1, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(c0.a, 0f), new GradientAlphaKey(c1.a, 1f) }
        );
        lr.colorGradient = g;
        lr.enabled = false;
        return lr;
    }

    private void StartChantRings()
    {
        EnsureVfxObjects();
        if (outerMagicRing != null) outerMagicRing.enabled = true;
        if (innerMagicRing != null) innerMagicRing.enabled = true;
        if (chantParticles != null && !chantParticles.isPlaying) chantParticles.Play();
    }

    private void UpdateChantRings(float progress)
    {
        if (outerMagicRing == null || innerMagicRing == null) return;

        float outerR = Mathf.Lerp(0.35f, 1.15f, progress);
        float innerR = Mathf.Lerp(0.22f, 0.78f, progress);
        float t = Time.time;

        // 외곽 32각 원형 마법진 (시계 방향 회전)
        for (int i = 0; i < 33; i++)
        {
            float a = (i / 32f) * Mathf.PI * 2f + t * 2.8f;
            outerMagicRing.SetPosition(i, new Vector3(Mathf.Cos(a) * outerR, Mathf.Sin(a) * outerR, -0.05f));
        }

        // 내부 6각 룬 스타 (반시계 방향 빠른 회전)
        for (int i = 0; i < 7; i++)
        {
            float a = (i / 6f) * Mathf.PI * 2f - t * 4.5f;
            innerMagicRing.SetPosition(i, new Vector3(Mathf.Cos(a) * innerR, Mathf.Sin(a) * innerR, -0.08f));
        }
    }

    private void HideChantRings()
    {
        if (outerMagicRing != null) outerMagicRing.enabled = false;
        if (innerMagicRing != null) innerMagicRing.enabled = false;
        if (chantParticles != null && chantParticles.isPlaying) chantParticles.Stop();
    }
}
