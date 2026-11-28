using System.Collections;
using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    [Header("HP / MP 설정")]
    public float maxHp = 100f;
    public float currentHp;
    public float maxMp = 100f;
    public float currentMp;

    [Header("보호막 (Ctrl 키 - 전개 중 이동 불가)")]
    public GameObject shieldObject;
    public float shieldMaxHp = 50f;
    public float currentShieldHp;
    public float shieldMpCostPerSec = 15f;
    public float shieldBreakCooldown = 3f;

    [Header("보호막 내구도 색상 (파랑 -> 노랑 -> 빨강)")]
    public Color shieldFullColor = new Color(0.2f, 0.6f, 1f, 0.55f);
    public Color shieldMidColor = new Color(1f, 0.9f, 0.2f, 0.55f);
    public Color shieldLowColor = new Color(1f, 0.2f, 0.2f, 0.65f);

    [Header("구르기 (C 키 - 적 통과 무적 & 후딜 슬로우)")]
    public float rollSpeed = 16f;
    public float rollDuration = 0.25f;
    public float rollCooldown = 1.2f;
    public float slowDuration = 0.7f;
    public float slowMultiplier = 0.5f;

    [Header("피격 및 빨간색 실루엣 깜빡임 설정")]
    public GameObject hitFlashOverlay;      // PlayerHitMat이 적용된 HitFlashOverlay 연결
    public float hitSpeedMultiplier = 1.4f;
    public float hitSpeedDuration = 1.5f;
    public float invincibleDuration = 1.0f;
    public float blinkInterval = 0.1f;

    // 외부 스크립트 참조 상태
    public bool isCasting { get; set; }
    public bool isShieldActive { get; private set; }
    public bool isRolling { get; private set; }
    public bool isSlowed { get; private set; }
    public bool isHitSpeedBoosted { get; private set; }

    private bool isShieldBroken = false;
    private bool canRoll = true;
    private bool isInvincible = false;

    private Rigidbody2D rb;
    private SpriteRenderer shieldSpriteRenderer;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        currentHp = maxHp;
        currentMp = maxMp;
        currentShieldHp = shieldMaxHp;

        if (shieldObject != null)
        {
            shieldSpriteRenderer = shieldObject.GetComponent<SpriteRenderer>();
            shieldObject.SetActive(false);
        }

        if (hitFlashOverlay != null)
        {
            hitFlashOverlay.SetActive(false);
        }
    }

    void Update()
    {
        HandleShield();
        HandleRollInput();
    }

    void HandleShield()
    {
        if (isCasting || isRolling || isShieldBroken)
        {
            ActivateShield(false);
            return;
        }

        // Shift는 달리기 전용이므로 Ctrl 키만 보호막으로 사용
        bool shieldKeyHeld = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);

        if (shieldKeyHeld && currentMp > 0f)
        {
            ActivateShield(true);
            UseMp(shieldMpCostPerSec * Time.deltaTime);

            if (currentMp <= 0f)
            {
                ActivateShield(false);
            }
        }
        else
        {
            ActivateShield(false);
        }
    }

    void ActivateShield(bool active)
    {
        isShieldActive = active;
        if (shieldObject != null && shieldObject.activeSelf != active)
        {
            shieldObject.SetActive(active);
            if (active) UpdateShieldColor();
        }
    }

    void UpdateShieldColor()
    {
        if (shieldSpriteRenderer == null || shieldMaxHp <= 0f) return;

        float ratio = Mathf.Clamp01(currentShieldHp / shieldMaxHp);

        if (ratio > 0.5f)
        {
            float t = (ratio - 0.5f) * 2f;
            shieldSpriteRenderer.color = Color.Lerp(shieldMidColor, shieldFullColor, t);
        }
        else
        {
            float t = ratio * 2f;
            shieldSpriteRenderer.color = Color.Lerp(shieldLowColor, shieldMidColor, t);
        }
    }

    void HandleRollInput()
    {
        if (Input.GetKeyDown(KeyCode.C) && canRoll && !isCasting && !isShieldActive)
        {
            StartCoroutine(RollRoutine());
        }
    }

    private IEnumerator RollRoutine()
    {
        isRolling = true;
        canRoll = false;

        float inputX = Input.GetAxisRaw("Horizontal");
        float rollDir = inputX != 0f ? Mathf.Sign(inputX) : Mathf.Sign(transform.localScale.x);

        int playerLayer = LayerMask.NameToLayer("Player");
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (playerLayer != -1 && enemyLayer != -1)
            Physics2D.IgnoreLayerCollision(playerLayer, enemyLayer, true);

        float elapsed = 0f;
        while (elapsed < rollDuration)
        {
            if (rb != null) rb.velocity = new Vector2(rollDir * rollSpeed, 0f);
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (playerLayer != -1 && enemyLayer != -1)
            Physics2D.IgnoreLayerCollision(playerLayer, enemyLayer, false);

        isRolling = false;

        isSlowed = true;
        yield return new WaitForSeconds(slowDuration);
        isSlowed = false;

        yield return new WaitForSeconds(Mathf.Max(0f, rollCooldown - slowDuration));
        canRoll = true;
    }

    public bool UseMp(float amount)
    {
        if (currentMp >= amount)
        {
            currentMp -= amount;
            return true;
        }
        return false;
    }

    public void RestoreMp(float amount)
    {
        currentMp = Mathf.Min(currentMp + amount, maxMp);
        Debug.Log($"[마나 회복] 현재 MP: {currentMp} / {maxMp}");
    }

    public void TakeDamage(float damage)
    {
        if (isRolling || isInvincible) return;

        if (isShieldActive)
        {
            currentShieldHp -= damage;
            UpdateShieldColor();
            Debug.Log($"[보호막 방어] 남은 보호막 내구도: {currentShieldHp}");

            if (currentShieldHp <= 0f)
            {
                currentShieldHp = 0f;
                StartCoroutine(BreakShieldRoutine());
            }
            return;
        }

        currentHp -= damage;
        GetComponent<PlayerCombat>()?.CancelCast();
        Debug.Log($"[플레이어 피격!] 남은 HP: {currentHp}");

        if (currentHp <= 0f)
        {
            currentHp = 0f;
            Debug.Log("플레이어 사망!");
            gameObject.SetActive(false);
        }
        else
        {
            StartCoroutine(HitFlashAndSpeedRoutine());
        }
    }

    private IEnumerator BreakShieldRoutine()
    {
        Debug.LogWarning("★ [경고] 보호막이 깨졌습니다! 3초간 보호막을 사용할 수 없습니다.");
        isShieldBroken = true;
        ActivateShield(false);

        yield return new WaitForSeconds(shieldBreakCooldown);

        currentShieldHp = shieldMaxHp;
        isShieldBroken = false;
        UpdateShieldColor();
        Debug.Log("★ [복구] 보호막 내구도가 회복되었습니다.");
    }

    private IEnumerator HitFlashAndSpeedRoutine()
    {
        isInvincible = true;
        isHitSpeedBoosted = true;

        float elapsed = 0f;
        bool isOverlayOn = false;

        while (elapsed < invincibleDuration)
        {
            isOverlayOn = !isOverlayOn;
            if (hitFlashOverlay != null)
            {
                hitFlashOverlay.SetActive(isOverlayOn);
            }

            yield return new WaitForSeconds(blinkInterval);
            elapsed += blinkInterval;
        }

        if (hitFlashOverlay != null)
        {
            hitFlashOverlay.SetActive(false);
        }
        isInvincible = false;

        float remainingBoost = Mathf.Max(0f, hitSpeedDuration - invincibleDuration);
        if (remainingBoost > 0f)
        {
            yield return new WaitForSeconds(remainingBoost);
        }

        isHitSpeedBoosted = false;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        ManaOrb orb = collision.GetComponent<ManaOrb>();
        if (orb != null || collision.name.Contains("ManaOrb") || collision.CompareTag("ManaOrb"))
        {
            float restoreAmount = orb != null ? orb.restoreMpAmount : 25f;
            RestoreMp(restoreAmount);
            Destroy(collision.gameObject);
            Debug.Log("★ 마나 구슬 획득 완료!");
        }
    }
}