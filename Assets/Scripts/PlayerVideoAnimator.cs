using UnityEngine;
using UnityEngine.Video;

public class PlayerVideoAnimator : MonoBehaviour
{
    [Header("주인공 영상 오브젝트 7개 연결")]
    public GameObject idleObj;
    public GameObject runObj;
    public GameObject jump1Obj;
    public GameObject jump2Obj;
    public GameObject jump3Obj;
    public GameObject hitObj;
    public GameObject dieObj;

    private Coroutine flashCoroutine;
    private MeshRenderer idleRen, runRen, jump1Ren, jump2Ren, jump3Ren, hitRen, dieRen;
    private VideoPlayer jump1Vp, jump2Vp, jump3Vp, hitVp, dieVp;
    private string currentState = "";
    private float hitLockTimer = 0f;

    void Start()
    {
        idleRen = SetupObj(idleObj, true, out _);
        runRen = SetupObj(runObj, true, out _);
        jump1Ren = SetupObj(jump1Obj, false, out jump1Vp);
        jump2Ren = SetupObj(jump2Obj, false, out jump2Vp);
        jump3Ren = SetupObj(jump3Obj, false, out jump3Vp);
        hitRen = SetupObj(hitObj, false, out hitVp);
        dieRen = SetupObj(dieObj, false, out dieVp);

        PlayState("Idle");
    }

    void Update()
    {
        if (hitLockTimer > 0f)
        {
            hitLockTimer -= Time.deltaTime;
        }
    }

    MeshRenderer SetupObj(GameObject obj, bool loop, out VideoPlayer vp)
    {
        vp = null;
        if (obj == null) return null;
        obj.SetActive(true); // 항상 켜둠 -> 깜빡임 방지

        vp = obj.GetComponent<VideoPlayer>();
        if (vp != null)
        {
            vp.isLooping = loop;
            vp.Prepare();
            if (loop) vp.Play();
        }
        return obj.GetComponent<MeshRenderer>();
    }

    public void PlayState(string state)
    {
        // Hit은 맞을 때마다 중복 체크 무시하고 무조건 처음부터 다시 재생!
        if (state != "Hit")
        {
            if (hitLockTimer > 0f && state != "Die") return;
            if (currentState == state) return;
        }

        currentState = state;

        if (state == "Hit")
        {
            hitLockTimer = 0.4f; // 피격 모션 유지 시간
        }

        SetRen(idleRen, false);
        SetRen(runRen, false);
        SetRen(jump1Ren, false);
        SetRen(jump2Ren, false);
        SetRen(jump3Ren, false);
        SetRen(hitRen, false);
        SetRen(dieRen, false);

        switch (state)
        {
            case "Idle": SetRen(idleRen, true); break;
            case "Run": SetRen(runRen, true); break;
            case "Jump1": RestartAndShow(jump1Ren, jump1Vp); break;
            case "Jump2": RestartAndShow(jump2Ren, jump2Vp); break;
            case "Jump3": RestartAndShow(jump3Ren, jump3Vp); break;
            case "Hit": RestartAndShow(hitRen, hitVp); break;
            case "Die": RestartAndShow(dieRen, dieVp); break;
        }
    }

    void SetRen(MeshRenderer ren, bool on)
    {
        if (ren != null) ren.enabled = on;
    }

    void RestartAndShow(MeshRenderer ren, VideoPlayer vp)
    {
        if (vp != null)
        {
            vp.Stop();
            vp.frame = 0; // 맨 처음 프레임으로 되감기
            vp.Play();
        }
        SetRen(ren, true);
    }

    // 플레이어 피격 시 캐릭터 실루엣만 빨간색으로 깜빡임
    public void TriggerHitFlash(float duration = 0.1f, int flashCount = 2)
    {
        Debug.Log("★ 피격 깜빡임 실행됨!");
        if (flashCoroutine != null) StopCoroutine(flashCoroutine);
        flashCoroutine = StartCoroutine(HitFlashRoutine(duration, flashCount));
    }

    System.Collections.IEnumerator HitFlashRoutine(float duration, int flashCount)
    {
        for (int i = 0; i < flashCount; i++)
        {
            // 수정 전: SetTintColor(new Color(2f, 0.1f, 0.1f, 1f));
            SetTintColor(new Color(1f, 0.25f, 0.25f, 1f)); // 캐릭터 실루엣만 깔끔하게 붉어짐
            yield return new WaitForSeconds(duration);
            SetTintColor(Color.white); // 원래 색
            yield return new WaitForSeconds(duration * 0.5f);
        }
        SetTintColor(Color.white);
        flashCoroutine = null;
    }

    void SetTintColor(Color color)
    {
        ApplyColor(idleRen, color);
        ApplyColor(runRen, color);
        ApplyColor(jump1Ren, color);
        ApplyColor(jump2Ren, color);
        ApplyColor(jump3Ren, color);
        ApplyColor(hitRen, color);
        ApplyColor(dieRen, color);
    }

    void ApplyColor(MeshRenderer ren, Color color)
    {
        if (ren == null) return;
        ren.material.SetColor("_Color", color);
    }
}