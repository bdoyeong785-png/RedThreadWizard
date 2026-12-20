using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 2D 적/보스용 유기적 이동·예비동작·절차적 애니메이션·인간적 시야/예측 오차 모듈.
/// - 웨이포인트 랜덤 오프셋(0.5~1.5m), 코너 감속 & 뱅킹, 그룹 간격(Separation) + 개체별 속도 편차(±10~15%)
/// - 발견 리액션 딜레이(0.2~0.4초 펄쩍 + '!' 마커), 점프 전 웅크리기(Squash & Stretch)
/// - 이동 리듬(Bobbing & Sway), 발판 끝 아슬아슬 허우적 연출(0.5초)
/// - 시야각 제한 & 마지막 목격 지점 탐색 두리번거림('?' 마커), 0.2초 선행 예측 + 헛발질 오차
/// </summary>
public class EnemyOrganicMotion2D : MonoBehaviour
{
    public enum PerceptionState { Idle, Alert, Chase, Search }

    private static readonly List<EnemyOrganicMotion2D> ActiveUnits = new List<EnemyOrganicMotion2D>();

    [Header("1. 유기적 경로 & 그룹 간격")]
    public float waypointOffsetMin = 0.5f;
    public float waypointOffsetMax = 1.5f;
    public float waypointRefreshInterval = 1.15f;
    public float separationRadius = 1.6f;
    public float separationStrength = 0.55f;
    public float maxBankAngle = 10f;

    [Header("2. 발견 리액션 & 탄성 (Squash & Stretch)")]
    public float alertDelayMin = 0.22f;
    public float alertDelayMax = 0.38f;
    public float alertHopHeight = 0.45f;

    [Header("3. 절차적 애니메이션 (Bobbing & Sway & Ledge Teeter)")]
    public float bobFrequency = 9.5f;
    public float bobAmplitude = 0.08f;
    public float swayAngle = 5.0f;
    public float ledgeCheckAhead = 0.9f;
    public float ledgeTeeterDuration = 0.5f;

    [Header("4. 인간적 시야 & 탐색(Search) & 예측 오차")]
    public float visionHalfAngleDeg = 75f;
    public float closeHearingRange = 2.8f;
    public float searchDuration = 1.35f;
    public float predictLeadTime = 0.2f;
    [Range(0f, 1f)] public float missErrorChance = 0.30f;

    public PerceptionState CurrentState { get; private set; } = PerceptionState.Idle;
    public Vector2 LastSeenPosition { get; private set; }
    public float SpeedVariance { get; private set; } = 1f;
    public bool IsBusyWithAnticipation => CurrentState == PerceptionState.Alert || isTeetering;
    public bool IsTeetering => isTeetering;

    private Vector3 baseLocalScale;
    private Vector2 waypointOffset;
    private float nextWaypointTime;
    private Vector2 smoothedDir = Vector2.right;
    private float currentBankZ;
    private float bobPhase;
    private float facingSign = 1f;

    // Alert / Search / Teeter / Squash-Stretch timers
    private float alertTimer;
    private float alertDuration;
    private float alertBaseY;
    private float searchTimer;
    private bool isTeetering;
    private float teeterTimer;
    private Coroutine squashRoutine;
    private Vector3 scaleMultiplier = Vector3.one;

    // Overhead '!' / '?' indicator
    private TextMesh indicatorText;
    private float indicatorHideTime;

    void Awake()
    {
        baseLocalScale = new Vector3(
            Mathf.Abs(transform.localScale.x),
            Mathf.Abs(transform.localScale.y),
            Mathf.Abs(transform.localScale.z)
        );
        if (baseLocalScale.x < 0.01f) baseLocalScale = Vector3.one;

        // 개체별 이동 속도 ±10~15% 편차
        SpeedVariance = Random.Range(0.86f, 1.15f);
        bobPhase = Random.Range(0f, Mathf.PI * 2f);
        RefreshWaypointOffset();
    }

    void OnEnable()
    {
        if (!ActiveUnits.Contains(this)) ActiveUnits.Add(this);
    }

    void OnDisable()
    {
        ActiveUnits.Remove(this);
        if (squashRoutine != null)
        {
            StopCoroutine(squashRoutine);
            squashRoutine = null;
        }
        scaleMultiplier = Vector3.one;
    }

    private void RefreshWaypointOffset()
    {
        float r = Random.Range(waypointOffsetMin, waypointOffsetMax);
        float a = Random.Range(0f, Mathf.PI * 2f);
        waypointOffset = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.55f);
        nextWaypointTime = Time.time + Random.Range(waypointRefreshInterval * 0.75f, waypointRefreshInterval * 1.3f);
    }

    /// <summary>
    /// 시야각 제한 + 발견 리액션('!' + 0.2~0.4초 펄쩍) + 마지막 목격 지점 탐색('?' 두리번거림)을 갱신.
    /// </summary>
    public PerceptionState UpdatePerception(Transform player, float detectRange, bool isFlying)
    {
        UpdateIndicatorVisibility();

        if (player == null)
        {
            CurrentState = PerceptionState.Idle;
            return CurrentState;
        }

        Vector2 toPlayer = (Vector2)player.position - (Vector2)transform.position;
        float dist = toPlayer.magnitude;
        bool inVision = false;

        if (dist <= detectRange)
        {
            if (dist <= closeHearingRange)
            {
                inVision = true;
            }
            else
            {
                Vector2 forward = new Vector2(facingSign, 0f);
                float angle = Vector2.Angle(forward, toPlayer.normalized);
                if (angle <= visionHalfAngleDeg)
                {
                    inVision = true;
                }
            }
        }

        switch (CurrentState)
        {
            case PerceptionState.Idle:
                if (inVision)
                {
                    LastSeenPosition = player.position;
                    CurrentState = PerceptionState.Alert;
                    alertDuration = Random.Range(alertDelayMin, alertDelayMax);
                    alertTimer = 0f;
                    alertBaseY = transform.position.y;
                    facingSign = Mathf.Sign(toPlayer.x == 0f ? 1f : toPlayer.x);
                    ShowIndicator("!", new Color(1f, 0.86f, 0.25f, 1f), alertDuration + 0.35f);
                }
                break;

            case PerceptionState.Alert:
                alertTimer += Time.deltaTime;
                if (inVision) LastSeenPosition = player.position;

                // 펄쩍 뛰는 발견 리액션 아크
                float hopT = Mathf.Clamp01(alertTimer / Mathf.Max(0.05f, alertDuration));
                float hopY = Mathf.Sin(hopT * Mathf.PI) * alertHopHeight;
                if (!isFlying)
                {
                    transform.position = new Vector3(transform.position.x, alertBaseY + hopY, transform.position.z);
                }

                if (alertTimer >= alertDuration)
                {
                    if (!isFlying)
                    {
                        transform.position = new Vector3(transform.position.x, alertBaseY, transform.position.z);
                    }
                    CurrentState = PerceptionState.Chase;
                }
                break;

            case PerceptionState.Chase:
                if (inVision)
                {
                    LastSeenPosition = player.position;
                }
                else
                {
                    // 시야를 벗어나면 즉시 멈추지 않고 마지막 목격 지점으로 이동 후 탐색
                    CurrentState = PerceptionState.Search;
                    searchTimer = 0f;
                }
                break;

            case PerceptionState.Search:
                if (inVision)
                {
                    LastSeenPosition = player.position;
                    CurrentState = PerceptionState.Chase;
                    ShowIndicator("!", new Color(1f, 0.86f, 0.25f, 1f), 0.35f);
                    break;
                }

                float distToLast = Mathf.Abs(LastSeenPosition.x - transform.position.x);
                if (distToLast <= 0.8f)
                {
                    searchTimer += Time.deltaTime;
                    if (searchTimer < 0.05f)
                    {
                        ShowIndicator("?", new Color(0.62f, 0.92f, 1f, 1f), searchDuration);
                    }
                    // 좌우로 고개를 두리번거리는 탐색 동작
                    float lookFlip = Mathf.Sin(searchTimer * 6.5f) >= 0f ? 1f : -1f;
                    facingSign = lookFlip;
                    ApplyScaleAndRotation(0f, 0f);

                    if (searchTimer >= searchDuration)
                    {
                        CurrentState = PerceptionState.Idle;
                    }
                }
                break;
        }

        return CurrentState;
    }

    /// <summary>
    /// 웨이포인트 랜덤 오프셋 + 코너 회전 감속 + 그룹 척력(Separation) + 개체별 속도 편차 적용 이동 벡터 계산.
    /// </summary>
    public Vector2 ComputeOrganicMove(Vector2 rawTargetPos, float baseSpeed, bool isFlying)
    {
        if (isTeetering)
        {
            teeterTimer += Time.deltaTime;
            float wobble = Mathf.Sin(teeterTimer * 28f) * 14f;
            ApplyScaleAndRotation(wobble, 0f);
            if (teeterTimer >= ledgeTeeterDuration)
            {
                isTeetering = false;
                facingSign = -facingSign;
            }
            return Vector2.zero;
        }

        if (Time.time >= nextWaypointTime || Vector2.Distance(transform.position, rawTargetPos + waypointOffset) < 0.6f)
        {
            RefreshWaypointOffset();
        }

        // 수평 추격은 항상 플레이어(목표) 방향을 유지하고, 공중형만 Y축 미세 곡선 오프셋 적용 (근접 시 뒤로 도망가는 버그 방지)
        Vector2 curvedTarget = isFlying
            ? new Vector2(rawTargetPos.x, rawTargetPos.y + waypointOffset.y)
            : new Vector2(rawTargetPos.x, transform.position.y);
        Vector2 desiredDir = curvedTarget - (Vector2)transform.position;
        if (!isFlying) desiredDir.y = 0f;

        if (desiredDir.sqrMagnitude < 0.04f)
        {
            ApplyScaleAndRotation(0f, 0f);
            return Vector2.zero;
        }
        desiredDir.Normalize();

        // 코너 회전 감속: 방향 전환 각도가 클수록 일시 감속
        float turnAngle = Vector2.Angle(smoothedDir, desiredDir);
        float cornerSlowdown = Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(turnAngle / 140f));
        smoothedDir = Vector2.Lerp(smoothedDir, desiredDir, 1f - Mathf.Exp(-10f * Time.deltaTime)).normalized;

        // 그룹 간격(Separation) 척력은 부드럽게 제한하고 절대 플레이어 반대 방향(후퇴)으로 뒤집지 않음
        Vector2 sepForce = Vector2.ClampMagnitude(ComputeSeparation(isFlying), 0.55f);
        Vector2 combined = smoothedDir + sepForce;
        if (Mathf.Abs(desiredDir.x) > 0.1f && Mathf.Sign(combined.x) != Mathf.Sign(desiredDir.x))
        {
            combined.x = desiredDir.x * 0.65f;
        }
        Vector2 finalDir = combined.sqrMagnitude > 0.001f ? combined.normalized : desiredDir;
        if (!isFlying) finalDir.y = 0f;

        // 지상형 적 발판 끝 아슬아슬 감지 (낭떠러지 끝 0.5초 허우적 연출)
        if (!isFlying && Mathf.Abs(finalDir.x) > 0.1f && IsLedgeAhead(Mathf.Sign(finalDir.x)))
        {
            isTeetering = true;
            teeterTimer = 0f;
            ShowIndicator("!", new Color(1f, 0.45f, 0.45f, 1f), ledgeTeeterDuration);
            return Vector2.zero;
        }

        float finalSpeed = baseSpeed * SpeedVariance * cornerSlowdown;
        Vector2 velocity = finalDir * finalSpeed;

        if (Mathf.Abs(velocity.x) > 0.05f)
        {
            facingSign = Mathf.Sign(velocity.x);
        }

        // 코너 뱅킹 + 통통 튀는 Bobbing & Sway 절차적 모션 적용
        float targetBank = -Mathf.Clamp(velocity.x * 1.8f, -maxBankAngle, maxBankAngle) * (turnAngle > 25f ? 1.2f : 0.55f);
        currentBankZ = Mathf.Lerp(currentBankZ, targetBank, 1f - Mathf.Exp(-8f * Time.deltaTime));

        float speedRatio = Mathf.Clamp01(velocity.magnitude / Mathf.Max(0.1f, baseSpeed));
        bobPhase += Time.deltaTime * bobFrequency * (0.4f + speedRatio * 0.8f);
        float swayZ = Mathf.Sin(bobPhase) * swayAngle * speedRatio;
        float bobStretch = Mathf.Abs(Mathf.Sin(bobPhase)) * bobAmplitude * speedRatio;

        ApplyScaleAndRotation(currentBankZ + swayZ, bobStretch);
        return velocity;
    }

    private Vector2 ComputeSeparation(bool isFlying)
    {
        Vector2 push = Vector2.zero;
        int count = 0;
        for (int i = 0; i < ActiveUnits.Count; i++)
        {
            EnemyOrganicMotion2D other = ActiveUnits[i];
            if (other == null || other == this) continue;

            Vector2 diff = (Vector2)transform.position - (Vector2)other.transform.position;
            if (!isFlying) diff.y = 0f;
            float d = diff.magnitude;
            if (d > 0.001f && d < separationRadius)
            {
                float weight = (1f - d / separationRadius) * separationStrength;
                push += (diff / d) * weight;
                count++;
            }
        }
        return count > 0 ? push / count : Vector2.zero;
    }

    private bool IsLedgeAhead(float dirX)
    {
        int groundMask = LayerMask.GetMask("Ground");
        if (groundMask == 0) return false;

        Vector2 probeOrigin = (Vector2)transform.position + new Vector2(dirX * ledgeCheckAhead, 0.2f);
        RaycastHit2D hit = Physics2D.Raycast(probeOrigin, Vector2.down, 4.2f, groundMask);
        return hit.collider == null;
    }

    /// <summary>
    /// 점프/돌진 전 0.15초 웅크리기(Squash) -> 도약 시 늘어나기(Stretch) 탄성 연출.
    /// </summary>
    public void TriggerJumpSquashStretch(float squashDuration = 0.15f)
    {
        if (squashRoutine != null) StopCoroutine(squashRoutine);
        squashRoutine = StartCoroutine(SquashStretchRoutine(squashDuration));
    }

    private IEnumerator SquashStretchRoutine(float squashDur)
    {
        // 1. 웅크리기 (Squash)
        float t = 0f;
        while (t < squashDur)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / Mathf.Max(0.02f, squashDur));
            scaleMultiplier = new Vector3(Mathf.Lerp(1f, 1.22f, p), Mathf.Lerp(1f, 0.72f, p), 1f);
            ApplyScaleAndRotation(currentBankZ, 0f);
            yield return null;
        }

        // 2. 도약 늘어나기 (Stretch)
        t = 0f;
        float stretchDur = 0.14f;
        while (t < stretchDur)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / stretchDur);
            scaleMultiplier = new Vector3(Mathf.Lerp(1.22f, 0.84f, p), Mathf.Lerp(0.72f, 1.26f, p), 1f);
            ApplyScaleAndRotation(currentBankZ, 0f);
            yield return null;
        }

        // 3. 원상 복귀
        t = 0f;
        float recoverDur = 0.16f;
        while (t < recoverDur)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / recoverDur);
            scaleMultiplier = Vector3.Lerp(new Vector3(0.84f, 1.26f, 1f), Vector3.one, p);
            ApplyScaleAndRotation(currentBankZ, 0f);
            yield return null;
        }

        scaleMultiplier = Vector3.one;
        squashRoutine = null;
    }

    /// <summary>
    /// 플레이어의 0.2초 뒤 예상 위치를 노리되, 일정 확률로 짧거나 길게 뛰는 헛발질 오차를 섞는다.
    /// </summary>
    public Vector2 GetPredictedTargetPosition(Transform player)
    {
        if (player == null) return transform.position;

        Vector2 pos = player.position;
        Rigidbody2D pRb = player.GetComponent<Rigidbody2D>();
        if (pRb != null)
        {
            pos += pRb.velocity * predictLeadTime;
        }

        if (Random.value < missErrorChance)
        {
            // 일정 확률로 너무 짧거나 길게 뛰는 인간적 오차
            float errSign = Random.value < 0.5f ? -1f : 1f;
            float errMag = Random.Range(1.8f, 3.2f);
            pos.x += errSign * errMag;
        }

        return pos;
    }

    public void SetFacing(float dirX)
    {
        if (Mathf.Abs(dirX) > 0.001f)
        {
            facingSign = Mathf.Sign(dirX);
            ApplyScaleAndRotation(currentBankZ, 0f);
        }
    }

    public void ApplyScaleAndRotation(float zAngle, float bobStretch)
    {
        float sx = baseLocalScale.x * scaleMultiplier.x * (1f - bobStretch * 0.45f) * facingSign;
        float sy = baseLocalScale.y * scaleMultiplier.y * (1f + bobStretch);
        transform.localScale = new Vector3(sx, sy, baseLocalScale.z);
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(zAngle, -16f, 16f));
    }

    public void ShowIndicator(string symbol, Color color, float duration)
    {
        if (indicatorText == null)
        {
            GameObject go = new GameObject("_AlertIndicator");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.85f, -0.2f);
            indicatorText = go.AddComponent<TextMesh>();
            indicatorText.alignment = TextAlignment.Center;
            indicatorText.anchor = TextAnchor.MiddleCenter;
            indicatorText.fontSize = 48;
            indicatorText.characterSize = 0.14f;
            indicatorText.fontStyle = FontStyle.Bold;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 25;
        }

        indicatorText.text = symbol;
        indicatorText.color = color;
        indicatorText.gameObject.SetActive(true);
        // 부모 반전(localScale.x < 0) 시 기호가 뒤집히지 않도록 보정
        Vector3 ls = indicatorText.transform.localScale;
        indicatorText.transform.localScale = new Vector3(Mathf.Abs(ls.x) * (transform.localScale.x < 0f ? -1f : 1f), Mathf.Abs(ls.y), 1f);
        indicatorHideTime = Time.time + duration;
    }

    private void UpdateIndicatorVisibility()
    {
        if (indicatorText != null && indicatorText.gameObject.activeSelf)
        {
            Vector3 ls = indicatorText.transform.localScale;
            indicatorText.transform.localScale = new Vector3(Mathf.Abs(ls.x) * (transform.localScale.x < 0f ? -1f : 1f), Mathf.Abs(ls.y), 1f);
            if (Time.time >= indicatorHideTime)
            {
                indicatorText.gameObject.SetActive(false);
            }
        }
    }
}
