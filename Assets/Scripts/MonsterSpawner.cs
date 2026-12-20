using System.Collections.Generic;
using UnityEngine;

public class MonsterSpawner : MonoBehaviour
{
    [Header("생성할 몬스터 프리팹 (여기에 몬스터 넣기)")]
    public GameObject[] monsterPrefabs;

    [Header("생성 주기 및 마릿수 설정")]
    public float spawnInterval = 1.8f;       // 몇 초마다 생성할지
    public int maxMonsterCount = 12;         // 동시에 맵에 살아있을 최대 마릿수
    public int initialWaveCount = 4;         // 인트로 종료 후 카메라 밖 오른쪽 초기 웨이브 수
    public int totalSpawnLimit = 0;          // 0이면 계속 생성, 숫자를 쓰면 총 그만큼만 생성

    [Header("카메라 밖 오른쪽(진행 방향) 전용 생성 설정")]
    public bool spawnOutsideCamera = true;
    public bool spawnRightSideOnly = true;   // 등 뒤(왼쪽) 기습 방지를 위해 오른쪽 전방에서만 생성
    public float cameraSpawnMargin = 2.5f;   // 카메라 시야 바깥 여유 거리
    public float groundSpawnY = -1.6f;       // 지상형 몬스터 생성 Y
    public float airSpawnYMin = 1.2f;        // 공중형 몬스터 최소 생성 Y
    public float airSpawnYMax = 3.4f;        // 공중형 몬스터 최대 생성 Y
    public float maxSpawnX = 118f;           // 최종 보스 구역 직전까지만 생성

    [Header("플레이어 감지 거리")]
    public float activationDistance = 135f;

    private Transform player;
    private float spawnTimer = 0f;
    private int spawnedTotal = 0;
    private bool initialWaveSpawned = false;
    private List<GameObject> activeMonsters = new List<GameObject>();

    void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }
    }

    void Update()
    {
        // 인트로 페이드인 & 입장 연출 중에는 적 스폰 완전 차단
        if (WandererMage.Presentation.StageIntroSequence.IsIntroPlaying)
            return;

        // 이미 죽어서 삭제된 몬스터는 목록에서 자동 정리
        activeMonsters.RemoveAll(m => m == null);

        // 보스전 중에는 추가 소환 중단
        if (CameraFollow.Instance != null && CameraFollow.Instance.isBossFight)
            return;

        // 총 생성 제한에 도달했으면 멈춤
        if (totalSpawnLimit > 0 && spawnedTotal >= totalSpawnLimit)
            return;

        // 인트로 완료 후 카메라 오른쪽 바깥 초기 웨이브 배치
        if (!initialWaveSpawned && player != null)
        {
            initialWaveSpawned = true;
            int wave = Mathf.Clamp(initialWaveCount, 0, maxMonsterCount);
            for (int i = 0; i < wave; i++)
            {
                SpawnMonster(i * 2.2f);
            }
        }

        if (activeMonsters.Count >= maxMonsterCount)
            return;

        if (player != null && Vector2.Distance(transform.position, player.position) > activationDistance)
            return;

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval)
        {
            SpawnMonster(0f);
            spawnTimer = 0f;
        }
    }

    void SpawnMonster(float extraHorizontalOffset)
    {
        if (monsterPrefabs == null || monsterPrefabs.Length == 0)
        {
            Debug.LogWarning("[스포너] 생성할 몬스터 프리팹이 연결되지 않았습니다!");
            return;
        }

        int randomIndex = Random.Range(0, monsterPrefabs.Length);
        GameObject selectedPrefab = monsterPrefabs[randomIndex];
        if (selectedPrefab == null) return;

        bool isFlying = selectedPrefab.GetComponent<FlyingEnemy>() != null;
        if (!TryComputeSpawnPosition(isFlying, extraHorizontalOffset, out Vector3 spawnPos))
            return;

        GameObject newMonster = Instantiate(selectedPrefab, spawnPos, Quaternion.identity);
        activeMonsters.Add(newMonster);
        spawnedTotal++;
    }

    bool TryComputeSpawnPosition(bool isFlying, float extraOffset, out Vector3 result)
    {
        float spawnX = transform.position.x;
        float spawnY = isFlying ? Random.Range(airSpawnYMin, airSpawnYMax) : groundSpawnY;

        if (spawnOutsideCamera && Camera.main != null)
        {
            Camera cam = Camera.main;
            float zDist = Mathf.Abs(cam.transform.position.z);
            Vector3 rightEdge = cam.ViewportToWorldPoint(new Vector3(1f, 0.5f, zDist));

            // 항상 진행 방향(카메라 오른쪽 바깥)에서만 스폰하여 영창 중 등 뒤 기습 차단
            spawnX = rightEdge.x + cameraSpawnMargin + Random.Range(0.8f, 3.5f) + extraOffset;

            if (spawnX > maxSpawnX)
            {
                result = Vector3.zero;
                return false;
            }
        }

        result = new Vector3(spawnX, spawnY, 0f);
        return true;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, activationDistance);
    }
}
