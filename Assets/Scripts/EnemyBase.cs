using System.Collections;
using UnityEngine;

public class EnemyBase : MonoBehaviour
{
    // ★ 전체 적 생성 수 제한 (게임 전체 공유 변수)
    public static int totalSpawnedCount = 0;
    public const int MAX_ENEMY_LIMIT = 60;

    [Header("몬스터 기본 스탯")]
    public int maxHP = 65;
    public int currentHP;
    public int contactDamage = 10; // 플레이어와 부딪혔을 때 주는 충격 데미지

    [Header("피격/충돌 강렬한 빨간색 깜빡임 연출")]
    public Color hitFlashColor = new Color(1f, 0.05f, 0.05f, 1f); // 쨍한 원색 빨강
    public float flashDuration = 0.1f; // 한 번 번쩍이는 시간(초)
    public int flashCount = 2;         // 깜빡이는 횟수

    [Header("처치 시 드랍 아이템 (50% 확률 드랍, 마나/체력 50:50)")]
    public GameObject manaOrbPrefab;
    [Range(0f, 1f)] public float orbDropChance = 0.5f;

    protected Transform playerTransform;
    private SpriteRenderer[] spriteRenderers;
    private Material[] originalMaterials;
    private Color[] originalColors;
    private Material flashMaterial;
    private Coroutine flashCoroutine;

    protected virtual void Awake()
    {
        // ★ 20마리 제한 체크: 이미 20마리가 다 생성되었으면 새로 생긴 적은 즉시 삭제!
        if (totalSpawnedCount >= MAX_ENEMY_LIMIT)
        {
            Destroy(gameObject);
            return;
        }
        totalSpawnedCount++;
        Debug.Log($"[적 생성] 현재까지 생성된 총 적 수: {totalSpawnedCount} / {MAX_ENEMY_LIMIT}");

        currentHP = maxHP;

        // 충돌 시 몬스터가 기울어지는(회전) 현상 방지
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.constraints |= RigidbodyConstraints2D.FreezeRotation;
            rb.angularVelocity = 0f;
        }
        transform.rotation = Quaternion.identity;

        // 본체 및 자식 스프라이트 렌더러와 원래 머티리얼/색상 저장
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
        originalMaterials = new Material[spriteRenderers.Length];
        originalColors = new Color[spriteRenderers.Length];

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            originalMaterials[i] = spriteRenderers[i].sharedMaterial;
            originalColors[i] = spriteRenderers[i].color;
        }

        // 스프라이트 전체를 단색으로 덮어씌우는 강렬한 플래시용 머티리얼 생성
        Shader flashShader = Shader.Find("GUI/Text Shader");
        if (flashShader != null)
        {
            flashMaterial = new Material(flashShader);
        }

        // 플레이어 자동 탐색
        PlayerStats player = FindObjectOfType<PlayerStats>();
        if (player != null)
        {
            playerTransform = player.transform;
        }
    }

    // ★ 리플레이(게임 다시 시작)할 때 카운트를 0으로 초기화하는 함수
    public static void ResetSpawnCount()
    {
        totalSpawnedCount = 0;
    }

    public virtual void TakeDamage(int damage)
    {
        currentHP -= damage;
        TriggerHitFlash();
        WandererMage.Presentation.CombatJuiceVfx.SpawnHitImpact(transform.position, false);
        WandererMage.Presentation.CombatJuiceVfx.TriggerHitStop(0.03f, 0.18f);

        // 피격 시 미세 넉백으로 타격감 강화
        if (playerTransform != null)
        {
            float pushDir = Mathf.Sign(transform.position.x - playerTransform.position.x);
            if (pushDir == 0f) pushDir = 1f;
            transform.position += new Vector3(pushDir * 0.28f, 0f, 0f);
        }

        if (currentHP <= 0)
        {
            Die();
        }
    }

    public void TriggerHitFlash()
    {
        if (spriteRenderers == null || spriteRenderers.Length == 0) return;

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }
        flashCoroutine = StartCoroutine(HitFlashRoutine());
    }

    private IEnumerator HitFlashRoutine()
    {
        for (int c = 0; c < flashCount; c++)
        {
            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                if (spriteRenderers[i] != null)
                {
                    if (flashMaterial != null)
                        spriteRenderers[i].material = flashMaterial;
                    spriteRenderers[i].color = hitFlashColor;
                }
            }

            yield return new WaitForSeconds(flashDuration);

            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                if (spriteRenderers[i] != null)
                {
                    if (originalMaterials[i] != null)
                        spriteRenderers[i].material = originalMaterials[i];
                    spriteRenderers[i].color = originalColors[i];
                }
            }

            if (c < flashCount - 1)
                yield return new WaitForSeconds(flashDuration * 0.5f);
        }

        flashCoroutine = null;
    }

    protected virtual void OnTriggerEnter2D(Collider2D other)
    {
        CheckPlayerContact(other.gameObject);
    }

    protected virtual void OnCollisionEnter2D(Collision2D collision)
    {
        CheckPlayerContact(collision.gameObject);
    }

    private void CheckPlayerContact(GameObject target)
    {
        PlayerStats player = target.GetComponent<PlayerStats>();
        if (player != null)
        {
            player.TakeDamage(contactDamage);
            TriggerHitFlash();
        }
    }

    protected virtual void Die()
    {
        WandererMage.Presentation.CombatJuiceVfx.SpawnDeathBurst(transform.position, false);
        WandererMage.Presentation.CombatJuiceVfx.TriggerHitStop(0.05f, 0.12f);

        if (manaOrbPrefab != null && Random.value < orbDropChance)
        {
            Instantiate(manaOrbPrefab, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (flashMaterial != null)
        {
            Destroy(flashMaterial);
        }
    }
}