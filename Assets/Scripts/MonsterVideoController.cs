using UnityEngine;
using UnityEngine.Video;

public class MonsterVideoController : MonoBehaviour
{
    [Header("상태별 영상 오브젝트 3개 연결")]
    public GameObject idleObj;
    public GameObject runObj;
    public GameObject attackObj;
    private Coroutine flashCoroutine;
    private MaterialPropertyBlock propBlock;

    [Header("플레이어 연결 (비워두면 자동 탐색)")]
    public Transform playerTransform;

    [Header("거리 및 속도 설정")]
    public float attackRange = 1.8f;
    public float detectRange = 8.0f;

    private MeshRenderer idleRen, runRen, attackRen;
    private int currentState = -1; // 0: Idle, 1: Run, 2: Attack

    void Start()
    {
        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        // 3개 오브젝트를 절대 끄지 않고, 모두 켜둔 상태에서 MeshRenderer만 제어
        idleRen = SetupVideoObj(idleObj);
        runRen = SetupVideoObj(runObj);
        attackRen = SetupVideoObj(attackObj);

        SetState(0);
        propBlock = new MaterialPropertyBlock();
    }

    MeshRenderer SetupVideoObj(GameObject obj)
    {
        if (obj == null) return null;
        obj.SetActive(true); // 항상 켜둠 -> 백그라운드 디코딩 유지

        VideoPlayer vp = obj.GetComponent<VideoPlayer>();
        if (vp != null)
        {
            vp.isLooping = true;
            vp.Prepare();
            vp.Play();
        }
        return obj.GetComponent<MeshRenderer>();
    }

    void Update()
    {
        if (playerTransform == null) return;

        float dist = Vector2.Distance(transform.position, playerTransform.position);

        // 플레이어 방향 바라보기
        float dirX = playerTransform.position.x - transform.position.x;
        if (Mathf.Abs(dirX) > 0.05f)
        {
            Vector3 s = transform.localScale;
            s.x = Mathf.Abs(s.x) * (dirX > 0 ? -1 : 1);
            transform.localScale = s;
        }

        if (dist <= attackRange)
            SetState(2); // Attack
        else if (dist <= detectRange)
            SetState(1); // Run
        else
            SetState(0); // Idle
    }

    void SetState(int newState)
    {
        if (currentState == newState) return;
        currentState = newState;

        if (idleRen != null) idleRen.enabled = (newState == 0);
        if (runRen != null) runRen.enabled = (newState == 1);
        if (attackRen != null) attackRen.enabled = (newState == 2);
    }

    // 외부(MeleeEnemy.cs 등)에서 피격 시 이 함수를 호출하면 빨간색으로 깜빡임
    public void TriggerHitFlash(float duration = 0.12f, int flashCount = 2)
    {
        if (flashCoroutine != null) StopCoroutine(flashCoroutine);
        flashCoroutine = StartCoroutine(HitFlashRoutine(duration, flashCount));
    }

    System.Collections.IEnumerator HitFlashRoutine(float duration, int flashCount)
    {
        for (int i = 0; i < flashCount; i++)
        {
            SetTintColor(new Color(1f, 0.25f, 0.25f, 1f)); // 강렬한 빨간색
            yield return new WaitForSeconds(duration);
            SetTintColor(Color.white); // 원래 색으로 복귀
            yield return new WaitForSeconds(duration * 0.5f);
        }
        SetTintColor(Color.white);
        flashCoroutine = null;
    }

    void SetTintColor(Color color)
    {
        if (propBlock == null) propBlock = new MaterialPropertyBlock();

        ApplyColorToRenderer(idleRen, color);
        ApplyColorToRenderer(runRen, color);
        ApplyColorToRenderer(attackRen, color);
    }

    void ApplyColorToRenderer(MeshRenderer ren, Color color)
    {
        if (ren == null) return;
        ren.GetPropertyBlock(propBlock);
        propBlock.SetColor("_Color", color);
        ren.SetPropertyBlock(propBlock);
    }
}