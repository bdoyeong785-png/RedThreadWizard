using System.Collections;
using UnityEngine;

public class BossController : MonoBehaviour
{
    [Header("보스 기본 스탯 (일반 몬스터의 2~3배 체급)")]
    public string bossName = "붉은 실의 수호자";
    public float maxHp = 500f;
    public float currentHp;
    public float contactDamage = 20f;
    public bool isImmuneToStun = true; // 보스는 스턴 면역

    [Header("플레이어 자동 감지 (거리 안으로 오면 바로 전투 시작!)")]
    public float detectRange = 14f;

    [Header("전투 패턴 설정")]
    public float patternInterval = 2.0f;   // 패턴 사이 휴식 시간 (영창 타이밍)
    public float dashSpeed = 16f;          // 강습 돌진 속도
    public GameObject bossBulletPrefab;    // 보스가 쏘는 탄막 프리팹
    public Transform firePoint;            // 탄막 발사 위치 (비워두면 보스 몸에서 발사)
    public float bulletSpeed = 10f;

    [Header("내려찍기 화면 흔들림 설정")]
    public float slamShakeDuration = 0.35f; // 내려찍을 때 흔들리는 시간
    public float slamShakeIntensity = 0.45f; // 내려찍을 때 흔들리는 강도

    [Header("클리어 시 열릴 벽 & 최종 보스 여부")]
    public GameObject exitBlockerWall;
    public bool triggersGameClear = true;
    public Color bossBaseColor = Color.white;

    private Transform player;
    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Material originalMaterial;
    private Material flashMaterial;
    private CameraFollow cameraFollow;
    private EnemyOrganicMotion2D organicMotion;
    private bool isBattleStarted = false;
    private bool isActing = false;
    private bool isDead = false;

    void Awake()
    {
        currentHp = maxHp;
        rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.constraints |= RigidbodyConstraints2D.FreezeRotation;
            rb.angularVelocity = 0f;
        }
        transform.rotation = Quaternion.identity;
        organicMotion = GetComponent<EnemyOrganicMotion2D>();
        if (organicMotion == null) organicMotion = gameObject.AddComponent<EnemyOrganicMotion2D>();
        sr = GetComponent<SpriteRenderer>();

        if (sr != null)
        {
            originalMaterial = sr.sharedMaterial;
            sr.color = bossBaseColor;
        }

        Shader flashShader = Shader.Find("GUI/Text Shader");
        if (flashShader != null)
        {
            flashMaterial = new Material(flashShader);
        }
    }

    void Start()
    {
        FindPlayer();
        cameraFollow = FindObjectOfType<CameraFollow>();
    }

    void FindPlayer()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }
        else
        {
            PlayerCombat combat = FindObjectOfType<PlayerCombat>();
            if (combat != null) player = combat.transform;
        }
    }

    void Update()
    {
        if (player == null)
        {
            FindPlayer();
            return;
        }

        if (!isBattleStarted)
        {
            float dist = Vector2.Distance(transform.position, player.position);
            if (dist <= detectRange)
            {
                StartBossBattle();
            }
        }
    }

    public void StartBossBattle()
    {
        if (isBattleStarted) return;
        isBattleStarted = true;
        Debug.Log($"★ [{bossName}] 전투 시작! 패턴 루프를 가동합니다.");
        StartCoroutine(BossPatternLoop());
    }

    private IEnumerator BossPatternLoop()
    {
        yield return new WaitForSeconds(0.8f);

        while (currentHp > 0 && player != null)
        {
            if (!isActing)
            {
                int randomPattern = Random.Range(0, 3);
                switch (randomPattern)
                {
                    case 0:
                        Debug.Log("[보스 패턴 1] 부채꼴 탄막 발사!");
                        yield return StartCoroutine(Pattern_SpreadShot());
                        break;
                    case 1:
                        Debug.Log("[보스 패턴 2] 고속 돌진!");
                        yield return StartCoroutine(Pattern_ChargeDash());
                        break;
                    case 2:
                        Debug.Log("[보스 패턴 3] 점프 내려찍기!");
                        yield return StartCoroutine(Pattern_JumpSlam());
                        break;
                }
            }

            yield return new WaitForSeconds(patternInterval);
        }
    }

    // [패턴 1] 원거리 부채꼴 탄막 3발
    private IEnumerator Pattern_SpreadShot()
    {
        isActing = true;
        LookAtPlayer();

        if (sr != null) sr.color = new Color(1f, 0.4f, 0.4f);
        yield return new WaitForSeconds(0.5f);
        if (sr != null) sr.color = Color.white;

        if (bossBulletPrefab == null)
        {
            Debug.LogWarning("[보스 경고] Boss Bullet Prefab 칸이 비어 있어서 탄막이 안 나갑니다!");
            isActing = false;
            yield break;
        }

        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
        Vector2 baseDir = (player.position - spawnPos).normalized;

        float[] angles = { -15f, 0f, 15f };
        foreach (float angle in angles)
        {
            Vector2 dir = Quaternion.Euler(0, 0, angle) * baseDir;
            GameObject bullet = Instantiate(bossBulletPrefab, spawnPos, Quaternion.identity);
            Rigidbody2D bRb = bullet.GetComponent<Rigidbody2D>();
            if (bRb != null) bRb.velocity = dir * bulletSpeed;
        }

        isActing = false;
    }

    // [패턴 2] 강습형 고속 돌진
    private IEnumerator Pattern_ChargeDash()
    {
        isActing = true;
        LookAtPlayer();

        float dirX = Mathf.Sign(player.position.x - transform.position.x);
        if (rb != null) rb.velocity = new Vector2(-dirX * 3f, 0f);
        yield return new WaitForSeconds(0.5f);

        float timer = 0f;
        while (timer < 0.65f)
        {
            if (rb != null) rb.velocity = new Vector2(dirX * dashSpeed, rb.velocity.y);
            timer += Time.deltaTime;
            yield return null;
        }

        if (rb != null) rb.velocity = new Vector2(0f, rb.velocity.y);
        isActing = false;
    }

    // [패턴 3] 도약 후 내려찍기 (0.15초 웅크리기 탄성 + 0.2초 선행 예측 + 일정 확률 헛발질 오차)
    private IEnumerator Pattern_JumpSlam()
    {
        isActing = true;
        LookAtPlayer();

        // 점프 전 0.15초 웅크리기(Squash) 예비 동작
        if (organicMotion != null)
        {
            organicMotion.TriggerJumpSquashStretch(0.15f);
            organicMotion.ShowIndicator("!", new Color(1f, 0.55f, 0.25f, 1f), 0.35f);
        }
        yield return new WaitForSeconds(0.15f);

        // 0.2초 뒤 예상 위치 계산 + 30% 확률 짧거나 긴 헛발질 오차
        Vector2 targetPos = organicMotion != null
            ? organicMotion.GetPredictedTargetPosition(player)
            : (Vector2)player.position;
        float deltaX = targetPos.x - transform.position.x;
        float launchVx = Mathf.Clamp(deltaX / 0.75f, -12f, 12f);

        if (rb != null) rb.velocity = new Vector2(launchVx, 14f);
        yield return new WaitForSeconds(0.75f);

        if (rb != null) rb.velocity = new Vector2(0f, -22f);

        float fallTimer = 0f;
        while (fallTimer < 0.45f)
        {
            fallTimer += Time.deltaTime;
            if (fallTimer > 0.1f && rb != null && Mathf.Abs(rb.velocity.y) < 0.1f)
            {
                break;
            }
            yield return null;
        }

        TriggerSlamShake();

        yield return new WaitForSeconds(0.25f);
        isActing = false;
    }

    void TriggerSlamShake()
    {
        if (cameraFollow == null)
        {
            cameraFollow = FindObjectOfType<CameraFollow>();
        }

        if (cameraFollow != null)
        {
            cameraFollow.Shake(slamShakeDuration, slamShakeIntensity);
        }

        StartCoroutine(FallbackCameraShake(slamShakeDuration, slamShakeIntensity));
    }

    private IEnumerator FallbackCameraShake(float duration, float intensity)
    {
        Camera cam = Camera.main;
        if (cam == null) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            float damper = 1f - (elapsed / duration);
            Vector3 offset = (Vector3)Random.insideUnitCircle * (intensity * damper);
            cam.transform.position += offset;

            elapsed += Time.deltaTime;
            yield return null;
            cam.transform.position -= offset;
        }
    }

    void LookAtPlayer()
    {
        if (player == null) return;
        float dirX = Mathf.Sign(player.position.x - transform.position.x);
        transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x) * dirX, transform.localScale.y, transform.localScale.z);
    }

    public void TakeDamage(float damage)
    {
        currentHp -= damage;
        Debug.Log($"[보스 피격] {bossName} 남은 HP: {currentHp} / {maxHp}");
        WandererMage.Presentation.CombatJuiceVfx.SpawnHitImpact(transform.position, true);
        WandererMage.Presentation.CombatJuiceVfx.TriggerHitStop(0.035f, 0.18f);
        StartCoroutine(DamageFlash());

        if (currentHp <= 0) Die();
    }

    private IEnumerator DamageFlash()
    {
        if (sr != null)
        {
            if (flashMaterial != null) sr.material = flashMaterial;
            sr.color = new Color(1f, 0.05f, 0.05f, 1f);
            yield return new WaitForSeconds(0.1f);
            if (originalMaterial != null) sr.material = originalMaterial;
            sr.color = bossBaseColor;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            PlayerStats stats = collision.gameObject.GetComponent<PlayerStats>();
            if (stats != null) stats.TakeDamage(contactDamage);
        }
    }

    private void OnDestroy()
    {
        if (flashMaterial != null) Destroy(flashMaterial);
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;

        Debug.Log($"★ [{bossName}] 처치 완료!");
        WandererMage.Presentation.CombatJuiceVfx.SpawnDeathBurst(transform.position, true);
        WandererMage.Presentation.CombatJuiceVfx.TriggerHitStop(0.085f, 0.08f);

        if (exitBlockerWall != null) exitBlockerWall.SetActive(false);

        // 남은 다른 보스가 더 있는지 확인 (최종 보스이거나, 씬에 남은 마지막 보스를 처치하면 승리!)
        int otherAliveBosses = 0;
        BossController[] allBosses = FindObjectsOfType<BossController>();
        foreach (BossController b in allBosses)
        {
            if (b != null && b != this && !b.isDead && b.currentHp > 0f)
            {
                otherAliveBosses++;
            }
        }

        if (triggersGameClear || otherAliveBosses == 0)
        {
            GameManager gm = GameManager.instance != null ? GameManager.instance : FindObjectOfType<GameManager>();
            if (gm != null)
            {
                gm.TriggerGameClear();
            }
        }
        else
        {
            if (cameraFollow != null && cameraFollow.isBossFight)
            {
                cameraFollow.isBossFight = false;
            }
            Debug.Log($"★ 중간 보스 [{bossName}] 격파! 남은 보스: {otherAliveBosses}마리 — 오른쪽으로 전진하세요!");
        }

        Destroy(gameObject);
    }
}