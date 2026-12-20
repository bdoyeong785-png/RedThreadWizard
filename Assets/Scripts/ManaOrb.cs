using UnityEngine;

public class ManaOrb : MonoBehaviour
{
    public enum OrbType
    {
        Mana,
        Health
    }

    [Header("회복 타입 & 확률 드랍 설정")]
    public OrbType orbType = OrbType.Mana;
    public bool randomizeOrbTypeOnStart = true;
    [Range(0f, 1f)] public float healthOrbChance = 0.5f; // 50% 빨간 체력 회복 구슬 / 50% 마나 구슬
    public float restoreMpAmount = 25f;
    public float restoreHpAmount = 20f;

    [Header("색상 구분 (파랑=마나 / 빨강=체력)")]
    public Color manaOrbColor = new Color(0.25f, 0.85f, 1f, 1f);
    public Color healthOrbColor = new Color(1f, 0.20f, 0.26f, 1f);

    [Header("공중 드랍 시 바닥으로 서서히 낙하 & 부유 설정")]
    public float gentleFallSpeed = 1.6f;     // 공중에서 바닥으로 천천히 떨어지는 속도
    public float swayAmplitude = 0.35f;      // 낙하 중 좌우로 살랑거리는 폭
    public float hoverHeightOffset = 0.55f;  // 바닥 위 부유 높이
    public float floatSpeed = 1.5f;

    private float baseX;
    private float baseY;
    private float targetGroundY;
    private float swayPhase;
    private bool collected = false;
    private SpriteRenderer sr;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        baseX = transform.position.x;
        baseY = transform.position.y;
        swayPhase = Random.Range(0f, Mathf.PI * 2f);

        // 확정 드랍 시 확률적으로 마나/체력 회복 구슬 결정
        if (randomizeOrbTypeOnStart)
        {
            orbType = (Random.value < healthOrbChance) ? OrbType.Health : OrbType.Mana;
        }
        ApplyOrbVisual();

        // 아래쪽 Ground 레이어를 탐색해 목표 바닥 높이 계산 (고정 스냅 대신 서서히 하강)
        targetGroundY = -2.5f + hoverHeightOffset;
        int groundMask = LayerMask.GetMask("Ground");
        if (groundMask != 0)
        {
            RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.down, 25f, groundMask);
            if (hit.collider != null)
            {
                targetGroundY = hit.point.y + hoverHeightOffset;
            }
        }
    }

    private void ApplyOrbVisual()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.color = (orbType == OrbType.Health) ? healthOrbColor : manaOrbColor;
        }
    }

    void Update()
    {
        float xPos = baseX;

        if (baseY > targetGroundY + 0.02f)
        {
            // 공중에 떠있는 경우 바닥까지 서서히 떨어지며 살짝 좌우로 흔들림
            baseY = Mathf.MoveTowards(baseY, targetGroundY, gentleFallSpeed * Time.deltaTime);
            xPos = baseX + Mathf.Sin(Time.time * 2.6f + swayPhase) * swayAmplitude;
        }

        float hoverY = baseY + Mathf.Sin(Time.time * floatSpeed * 3f + swayPhase) * 0.14f;
        transform.position = new Vector3(xPos, hoverY, transform.position.z);
    }

    public void Collect(PlayerStats stats)
    {
        if (collected) return;
        collected = true;

        if (stats != null)
        {
            if (orbType == OrbType.Health)
            {
                stats.RestoreHp(restoreHpAmount);
                Debug.Log($"[체력 구슬] HP +{restoreHpAmount} 회복 완료!");
            }
            else
            {
                stats.RestoreMp(restoreMpAmount);
                Debug.Log($"[마나 구슬] MP +{restoreMpAmount} 회복 완료!");
            }
        }

        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision == null || collected) return;

        if (collision.CompareTag("Player"))
        {
            PlayerStats stats = collision.GetComponent<PlayerStats>();
            Collect(stats);
        }
    }
}
