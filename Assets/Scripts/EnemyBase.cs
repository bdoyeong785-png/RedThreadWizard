using System.Collections;
using UnityEngine;

public class EnemyBase : MonoBehaviour
{
    [Header("몬스터 기본 스탯")]
    public int maxHP = 30;
    public int currentHP;
    public int contactDamage = 10; // 플레이어와 부딪혔을 때 주는 충격 데미지

    [Header("피격/충돌 강렬한 빨간색 깜빡임 연출")]
    public Color hitFlashColor = new Color(1f, 0.05f, 0.05f, 1f); // 쨍한 원색 빨강
    public float flashDuration = 0.1f; // 한 번 번쩍이는 시간(초)
    public int flashCount = 2;         // 깜빡이는 횟수

    [Header("처치 시 드랍 아이템 (MP 구슬)")]
    public GameObject manaOrbPrefab;

    protected Transform playerTransform;
    private SpriteRenderer[] spriteRenderers;
    private Material[] originalMaterials;
    private Color[] originalColors;
    private Material flashMaterial;
    private Coroutine flashCoroutine;

    protected virtual void Awake()
    {
        currentHP = maxHP;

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

    public virtual void TakeDamage(int damage)
    {
        currentHP -= damage;
        TriggerHitFlash();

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
            // 1. 머티리얼을 단색 플래시 셰이더로 교체해 쨍한 빨간색으로 덮어씌움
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

            // 2. 원래 머티리얼과 원래 색상으로 복구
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
        if (manaOrbPrefab != null)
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