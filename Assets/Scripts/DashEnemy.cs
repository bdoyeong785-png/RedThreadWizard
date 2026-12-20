using System.Collections;
using UnityEngine;

public class DashEnemy : EnemyBase
{
    public float normalSpeed = 2.6f;
    public float dashSpeed = 9.5f;
    public float dashRange = 7.5f;
    public float dashCooldown = 2.6f;

    private bool isDashing = false;
    private bool isPreparingDash = false;
    private float lastDashTime = -999f;
    private Vector3 dashDirection;
    private SpriteRenderer spriteRenderer;
    private EnemyOrganicMotion2D organicMotion;

    protected override void Awake()
    {
        base.Awake();
        spriteRenderer = GetComponent<SpriteRenderer>();
        organicMotion = GetComponent<EnemyOrganicMotion2D>();
        if (organicMotion == null) organicMotion = gameObject.AddComponent<EnemyOrganicMotion2D>();
    }

    void Update()
    {
        if (playerTransform == null) return;

        if (isDashing)
        {
            float spd = dashSpeed * (organicMotion != null ? organicMotion.SpeedVariance : 1f);
            transform.position += dashDirection * spd * Time.deltaTime;
            if (organicMotion != null) organicMotion.SetFacing(dashDirection.x);
            return;
        }
        if (isPreparingDash) return;

        // 항상 플레이어 쪽을 바라보도록 선행 정렬 (뒤로 돌진하는 버그 방지)
        float toPlayerX = playerTransform.position.x - transform.position.x;
        float facingDir = toPlayerX >= 0f ? 1f : -1f;
        if (organicMotion != null) organicMotion.SetFacing(facingDir);

        float distance = Vector2.Distance(transform.position, playerTransform.position);
        if (distance <= dashRange && Time.time >= lastDashTime + dashCooldown)
        {
            StartCoroutine(DashAnticipationRoutine(facingDir));
            return;
        }

        if (organicMotion != null)
        {
            Vector2 vel = organicMotion.ComputeOrganicMove(playerTransform.position, normalSpeed, false);
            transform.position += new Vector3(vel.x, 0f, 0f) * Time.deltaTime;
            if (Mathf.Abs(toPlayerX) > 0.1f) organicMotion.SetFacing(facingDir);
        }
        else
        {
            Vector3 dir = (playerTransform.position - transform.position).normalized;
            transform.position += new Vector3(dir.x, 0f, 0f) * normalSpeed * Time.deltaTime;
        }
    }

    private IEnumerator DashAnticipationRoutine(float initialDir)
    {
        isPreparingDash = true;
        lastDashTime = Time.time;

        // 예비 동작 시작 전 플레이어 방향으로 시선 고정
        float dirSign = playerTransform != null
            ? (playerTransform.position.x >= transform.position.x ? 1f : -1f)
            : initialDir;

        if (organicMotion != null)
        {
            organicMotion.SetFacing(dirSign);
            organicMotion.TriggerJumpSquashStretch(0.15f);
        }
        if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.78f, 0.40f, 1f);

        yield return new WaitForSeconds(0.16f);

        // 실제 플레이어 방향 기준으로 돌진 방향 확정 (절대 반대 방향으로 뒤돌아 돌진하지 않음)
        if (playerTransform != null)
        {
            dirSign = playerTransform.position.x >= transform.position.x ? 1f : -1f;
        }
        dashDirection = new Vector3(dirSign, 0f, 0f);
        if (organicMotion != null) organicMotion.SetFacing(dirSign);

        isPreparingDash = false;
        isDashing = true;

        yield return new WaitForSeconds(0.58f);

        isDashing = false;
        if (spriteRenderer != null) spriteRenderer.color = Color.white;
    }
}
