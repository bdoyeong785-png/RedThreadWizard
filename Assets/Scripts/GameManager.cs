using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("결과 UI 패널 (비워두어도 기본 작동함)")]
    public GameObject gameClearPanel; // 보스 처치 시 켤 패널
    public GameObject gameOverPanel;  // 플레이어 사망 시 켤 패널

    private bool isGameEnded = false;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

        // 씬이 다시 시작될 때 멈춰있던 시간을 반드시 정상(1)으로 복구!
        Time.timeScale = 1f;
    }

    void Start()
    {
        if (gameClearPanel != null) gameClearPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
    }

    // ★ 보스 처치 시 호출 -> 게임 클리어!
    public void TriggerGameClear()
    {
        if (isGameEnded) return;
        isGameEnded = true;

        Debug.Log("★ 게임 클리어! 보스를 처치했습니다.");
        if (gameClearPanel != null) gameClearPanel.SetActive(true);
        Time.timeScale = 0f; // 게임 일시정지
    }

    // ★ 플레이어 사망 시 호출 -> 게임 오버!
    public void TriggerGameOver()
    {
        if (isGameEnded) return;
        isGameEnded = true;

        Debug.Log("★ 게임 오버! 플레이어가 쓰러졌습니다.");
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        Time.timeScale = 0f; // 게임 일시정지
    }

    // ★ 리플레이 (다시 시작) 버튼에 연결할 함수!
    public void RestartGame()
    {
        Time.timeScale = 1f; // 멈춘 시간 먼저 되돌리기
        EnemyBase.ResetSpawnCount();
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);
    }

    // ★ 게임 종료 버튼용 (빌드 및 에디터 Play Mode 모두 정상 종료)
    public void QuitGame()
    {
        Time.timeScale = 1f;
        Debug.Log("★ 게임을 종료합니다.");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}